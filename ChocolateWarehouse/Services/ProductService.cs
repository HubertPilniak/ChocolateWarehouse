using ChocolateWarehouse.Data;
using ChocolateWarehouse.Models;
using Microsoft.EntityFrameworkCore;

namespace ChocolateWarehouse.Services
{
    public class ProductService
    {
        private readonly ApplicationDbContext _db;

        public ProductService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<List<Product>> GetAllAsync()
        {
            return await _db.Products
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .ToListAsync();
        }

        public async Task<List<Product>> GetActiveAsync()
        {
            return await _db.Products
                .AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.Name)
                .ToListAsync();
        }

        public async Task<Product> CreateAsync(
            string name,
            string sku,
            string unit = "szt.",
            string? description = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException(
                    "Nazwa produktu jest wymagana.");

            if (string.IsNullOrWhiteSpace(sku))
                throw new ArgumentException(
                    "Kod SKU jest wymagany.");

            if (string.IsNullOrWhiteSpace(unit))
                throw new ArgumentException(
                    "Jednostka miary jest wymagana.");

            string normalizedSku = sku.Trim().ToUpperInvariant();

            bool exists = await _db.Products
                .AnyAsync(p => p.SKU == normalizedSku);

            if (exists)
                throw new InvalidOperationException(
                    "Produkt o podanym kodzie SKU już istnieje.");

            var product = new Product
            {
                Name = name.Trim(),
                SKU = normalizedSku,
                Description = description?.Trim(),
                Quantity = 0,
                Unit = unit.Trim(),
                IsActive = true
            };

            _db.Products.Add(product);

            await _db.SaveChangesAsync();

            return product;
        }
    }
}