using ChocolateWarehouse.Data;
using ChocolateWarehouse.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ChocolateWarehouse.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _db;

        public IndexModel(ApplicationDbContext db)
        {
            _db = db;
        }

        public bool IsWarehouse { get; private set; }

        public int ProductCount { get; set; }

        public int ActiveStoresCount { get; set; }

        public int ActiveOrdersCount { get; set; }

        public List<StoreInventory> LowStockProducts { get; set; }
            = new();

        public List<Order> RecentOrders { get; set; }
            = new();

        public List<StockMovement> RecentMovements { get; set; }
            = new();

        [TempData]
        public string? StatusMessage { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            IsWarehouse = User.IsInRole("Warehouse");

            if (IsWarehouse)
            {
                var activeProducts = _db.Products
                    .AsNoTracking()
                    .Where(p => p.IsActive);

                ProductCount = await activeProducts.CountAsync();

                ActiveStoresCount = await _db.Stores
                    .CountAsync(s => s.IsActive);

                ActiveOrdersCount = await _db.Orders
                    .CountAsync(o => o.Status == OrderStatus.Placed);

                RecentMovements = await _db.StockMovements
                    .AsNoTracking()
                    .Include(m => m.Product)
                    .OrderByDescending(m => m.CreatedAtUtc)
                    .Take(8)
                    .ToListAsync();

                return Page();
            }

            if (User.IsInRole("Store"))
            {
                string? storeIdValue =
                    User.FindFirst("StoreId")?.Value;

                if (!int.TryParse(storeIdValue, out int storeId))
                    return Forbid();

                var inventory = _db.StoreInventories
                    .AsNoTracking()
                    .Where(i => i.StoreId == storeId);

                ActiveOrdersCount = await _db.Orders
                    .CountAsync(o =>
                        o.StoreId == storeId &&
                        o.Status == OrderStatus.Placed);

                LowStockProducts = await inventory
                    .Where(i =>
                        i.MinimumQuantity > 0 &&
                        i.Quantity <= i.MinimumQuantity)
                    .Include(i => i.Product)
                    .OrderBy(i => i.Quantity)
                    .ToListAsync();

                RecentOrders = await _db.Orders
                    .AsNoTracking()
                    .Where(o => o.StoreId == storeId)
                    .Include(o => o.Items)
                        .ThenInclude(i => i.Product)
                    .OrderByDescending(o => o.CreatedAtUtc)
                    .Take(5)
                    .ToListAsync();

                return Page();
            }

            return Forbid();
        }

        public static string MovementLabel(StockMovementType type)
        {
            return type switch
            {
                StockMovementType.ProductionReceipt =>
                    "Przyjęcie z produkcji",

                StockMovementType.OrderPlacement =>
                    "Zamówienie",

                StockMovementType.OrderCancellation =>
                    "Anulowanie zamówienia",

                StockMovementType.ManualAdjustment =>
                    "Korekta magazynowa",

                _ => "Nieznana operacja"
            };
        }
    }
}