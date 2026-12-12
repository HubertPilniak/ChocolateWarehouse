using ChocolateWarehouse.Data;
using ChocolateWarehouse.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

namespace ChocolateWarehouse.Services
{
    public class OrderService
    {
        private readonly ApplicationDbContext _db;

        public OrderService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<List<Order>> GetAllAsync()
        {
            return await _db.Orders
                .AsNoTracking()
                .Include(o => o.Store)
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                .OrderByDescending(o => o.CreatedAtUtc)
                .ToListAsync();
        }

        private async Task<int> PlaceOrderCoreAsync(
            int storeId,
            IReadOnlyCollection<OrderLineRequest> items,
            string performedBy)
        {
            if (storeId <= 0)
                throw new ArgumentException(
                    "Nieprawidłowy identyfikator sklepu.");

            ArgumentNullException.ThrowIfNull(items);

            if (items.Count == 0)
                throw new ArgumentException(
                    "Zamówienie musi zawierać przynajmniej jeden produkt.");

            if (items.Any(i => i.ProductId <= 0 || i.Quantity <= 0))
                throw new ArgumentException(
                    "Nieprawidłowe dane pozycji zamówienia.");

            var requestedItems = items
                .GroupBy(i => i.ProductId)
                .Select(g => new OrderLineRequest(
                    g.Key,
                    g.Sum(i => i.Quantity)))
                .ToList();

            await using var transaction =
                await _db.Database.BeginTransactionAsync();

            var store = await _db.Stores
                .SingleOrDefaultAsync(s => s.Id == storeId);

            if (store == null || !store.IsActive)
                throw new InvalidOperationException(
                    "Sklep nie istnieje lub jest nieaktywny.");

            var productIds = requestedItems
                .Select(i => i.ProductId)
                .ToList();

            var products = await _db.Products
                .AsNoTracking()
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            if (products.Count != requestedItems.Count)
                throw new InvalidOperationException(
                    "Co najmniej jeden produkt nie istnieje.");

            foreach (var item in requestedItems)
            {
                var product = products[item.ProductId];

                if (!product.IsActive)
                    throw new InvalidOperationException(
                        $"Produkt {product.Name} jest nieaktywny.");

                if (product.Quantity < item.Quantity)
                    throw new InvalidOperationException(
                        $"Brak wystarczającej ilości produktu: {product.Name}. " +
                        $"Dostępna ilość: {product.Quantity}.");
            }

            var now = DateTime.UtcNow;

            var order = new Order
            {
                StoreId = storeId,
                CreatedAtUtc = now,
                Status = OrderStatus.Placed
            };

            foreach (var item in requestedItems)
            {
                var product = products[item.ProductId];

                int affectedRows = await _db.Products
                    .Where(p =>
                        p.Id == item.ProductId &&
                        p.IsActive &&
                        p.Quantity >= item.Quantity)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(
                            p => p.Quantity,
                            p => p.Quantity - item.Quantity));

                if (affectedRows != 1)
                    throw new InvalidOperationException(
                        $"Brak wystarczającej ilości produktu: {product.Name}.");

                var inventory = await _db.StoreInventories
                    .SingleOrDefaultAsync(i =>
                        i.StoreId == storeId &&
                        i.ProductId == product.Id);

                if (inventory == null)
                {
                    inventory = new StoreInventory
                    {
                        StoreId = storeId,
                        ProductId = product.Id,
                        Quantity = 0,
                        MinimumQuantity = 0
                    };

                    _db.StoreInventories.Add(inventory);
                }

                inventory.Quantity = checked(
                    inventory.Quantity + item.Quantity);

                order.Items.Add(new OrderItem
                {
                    ProductId = product.Id,
                    Quantity = item.Quantity
                });

                order.StockMovements.Add(new StockMovement
                {
                    ProductId = product.Id,
                    QuantityChange = -item.Quantity,
                    MovementType = StockMovementType.OrderPlacement,
                    CreatedAtUtc = now,
                    PerformedBy = NormalizePerformedBy(performedBy)
                });
            }

            _db.Orders.Add(order);

            await _db.SaveChangesAsync();

            await transaction.CommitAsync();

            return order.Id;
        }

        public async Task<int> PlaceOrderAsync(
            int storeId,
            IReadOnlyCollection<OrderLineRequest> items,
            string performedBy)
        {
            try
            {
                return await PlaceOrderCoreAsync(
                    storeId,
                    items,
                    performedBy);
            }
            catch (Exception ex) when (IsSqliteBusy(ex))
            {
                throw new InvalidOperationException(
                    "Magazyn jest obecnie aktualizowany przez inną operację. " +
                    "Odśwież dane i spróbuj ponownie.",
                    ex);
            }
        }

        public Task CancelOrderAsync(
            int orderId,
            string performedBy)
        {
            return CancelOrderInternalAsync(
                orderId,
                null,
                performedBy);
        }

        public Task CancelOrderForStoreAsync(
            int orderId,
            int storeId,
            string performedBy)
        {
            if (storeId <= 0)
                throw new ArgumentException(
                    "Nieprawidłowy identyfikator sklepu.");

            return CancelOrderInternalAsync(
                orderId,
                storeId,
                performedBy);
        }

        private async Task CancelOrderInternalAsync(
            int orderId,
            int? requiredStoreId,
            string performedBy)
        {
            if (orderId <= 0)
                throw new ArgumentException(
                    "Nieprawidłowy identyfikator zamówienia.");

            await using var transaction =
                await _db.Database.BeginTransactionAsync();

            IQueryable<Order> orderQuery = _db.Orders
                .Include(o => o.Items);

            if (requiredStoreId.HasValue)
            {
                orderQuery = orderQuery.Where(
                    o => o.StoreId == requiredStoreId.Value);
            }

            var order = await orderQuery
                .SingleOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                throw new InvalidOperationException(
                    "Nie znaleziono zamówienia lub nie należy ono do tego sklepu.");

            if (order.Status == OrderStatus.Cancelled)
                throw new InvalidOperationException(
                    "Zamówienie zostało już anulowane.");

            if (order.Status != OrderStatus.Placed)
                throw new InvalidOperationException(
                    "Nie można anulować zamówienia o tym statusie.");

            if (!order.Items.Any())
                throw new InvalidOperationException(
                    "Zamówienie nie zawiera produktów.");

            var now = DateTime.UtcNow;

            foreach (var item in order.Items)
            {
                int storeUpdated = await _db.StoreInventories
                    .Where(i =>
                        i.StoreId == order.StoreId &&
                        i.ProductId == item.ProductId &&
                        i.Quantity >= item.Quantity)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(
                            i => i.Quantity,
                            i => i.Quantity - item.Quantity));

                if (storeUpdated != 1)
                    throw new InvalidOperationException(
                        "Nie można anulować zamówienia. " +
                        "Sklep nie posiada wystarczającej ilości produktu.");

                int warehouseUpdated = await _db.Products
                    .Where(p => p.Id == item.ProductId)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(
                            p => p.Quantity,
                            p => p.Quantity + item.Quantity));

                if (warehouseUpdated != 1)
                    throw new InvalidOperationException(
                        "Nie udało się przywrócić produktu do magazynu centralnego.");

                _db.StockMovements.Add(new StockMovement
                {
                    ProductId = item.ProductId,
                    OrderId = order.Id,
                    QuantityChange = item.Quantity,
                    MovementType = StockMovementType.OrderCancellation,
                    CreatedAtUtc = now,
                    PerformedBy = NormalizePerformedBy(performedBy)
                });
            }

            order.Status = OrderStatus.Cancelled;

            await _db.SaveChangesAsync();

            await transaction.CommitAsync();
        }

        private static string NormalizePerformedBy(string? performedBy)
        {
            if (string.IsNullOrWhiteSpace(performedBy))
                return "system";

            string result = performedBy.Trim();

            if (result.Length > 100)
                throw new ArgumentException(
                    "Nazwa wykonującego operację jest zbyt długa.");

            return result;
        }

        public async Task<List<Order>> GetForStoreAsync(int storeId)
        {
            return await _db.Orders
                .AsNoTracking()
                .Where(o => o.StoreId == storeId)
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                .OrderByDescending(o => o.CreatedAtUtc)
                .ToListAsync();
        }
        private static bool IsSqliteBusy(Exception exception)
        {
            for (
                Exception? current = exception;
                current != null;
                current = current.InnerException)
            {
                if (current is SqliteException sqlite &&
                    sqlite.SqliteErrorCode is 5 or 6)
                {
                    return true;
                }
            }

            return false;
        }
    }
}