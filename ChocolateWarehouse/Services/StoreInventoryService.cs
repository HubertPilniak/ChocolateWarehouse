using ChocolateWarehouse.Data;
using ChocolateWarehouse.Models;
using Microsoft.EntityFrameworkCore;

namespace ChocolateWarehouse.Services
{
    public class StoreInventoryService
    {
        private readonly ApplicationDbContext _db;

        public StoreInventoryService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<List<StoreInventory>> GetForStoreAsync(
            int storeId)
        {
            if (storeId <= 0)
                throw new ArgumentException(
                    "Nieprawidłowy identyfikator sklepu.");

            return await _db.StoreInventories
                .AsNoTracking()
                .Where(i => i.StoreId == storeId)
                .Include(i => i.Product)
                .OrderBy(i => i.Product.Name)
                .ToListAsync();
        }

        public async Task UpdateMinimumQuantityAsync(
            int storeId,
            int productId,
            int minimumQuantity)
        {
            if (storeId <= 0)
                throw new ArgumentException(
                    "Nieprawidłowy identyfikator sklepu.");

            if (productId <= 0)
                throw new ArgumentException(
                    "Nieprawidłowy identyfikator produktu.");

            if (minimumQuantity < 0)
                throw new ArgumentException(
                    "Minimalny stan nie może być ujemny.");

            var inventory = await _db.StoreInventories
                .SingleOrDefaultAsync(i =>
                    i.StoreId == storeId &&
                    i.ProductId == productId);

            if (inventory == null)
                throw new InvalidOperationException(
                    "Produkt nie znajduje się w magazynie sklepu.");

            inventory.MinimumQuantity = minimumQuantity;

            await _db.SaveChangesAsync();
        }
    }
}