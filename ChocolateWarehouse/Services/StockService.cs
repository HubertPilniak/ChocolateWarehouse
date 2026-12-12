using ChocolateWarehouse.Data;
using ChocolateWarehouse.Models;
using Microsoft.EntityFrameworkCore;

namespace ChocolateWarehouse.Services
{
    public class StockService
    {
        private readonly ApplicationDbContext _db;

        public StockService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task ReceiveFromProductionAsync(
            int productId,
            int quantity,
            string performedBy)
        {
            if (productId <= 0)
                throw new ArgumentException(
                    "Nieprawidłowy identyfikator produktu.");

            if (quantity <= 0)
                throw new ArgumentException(
                    "Ilość musi być większa od zera.");

            await using var transaction =
                await _db.Database.BeginTransactionAsync();

            var product = await _db.Products
                .SingleOrDefaultAsync(p => p.Id == productId);

            if (product == null)
                throw new InvalidOperationException(
                    "Nie znaleziono produktu.");

            if (!product.IsActive)
                throw new InvalidOperationException(
                    "Nie można przyjąć nieaktywnego produktu.");

            product.Quantity = checked(
                product.Quantity + quantity);

            var movement = new StockMovement
            {
                ProductId = productId,
                QuantityChange = quantity,
                MovementType =
                    StockMovementType.ProductionReceipt,
                CreatedAtUtc = DateTime.UtcNow,
                PerformedBy = string.IsNullOrWhiteSpace(performedBy)
                    ? "system"
                    : performedBy.Trim()
            };

            _db.StockMovements.Add(movement);

            await _db.SaveChangesAsync();

            await transaction.CommitAsync();
        }

        public async Task<List<StockMovement>> GetHistoryAsync()
        {
            return await _db.StockMovements
                .AsNoTracking()
                .Include(m => m.Product)
                .OrderByDescending(m => m.CreatedAtUtc)
                .ToListAsync();
        }
    }
}