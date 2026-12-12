using ChocolateWarehouse.Models;
using ChocolateWarehouse.Services;
using ChocolateWarehouse.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ChocolateWarehouse.Tests.Services
{
    public class StockServiceTests
    {
        [Fact]
        public async Task ReceiveFromProduction_ShouldIncreaseStockAndCreateHistory()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var db = database.Db;

            var product = new Product
            {
                Name = "Czekolada mleczna",
                SKU = "MILK-001",
                Quantity = 100,
                Unit = "szt.",
                IsActive = true
            };

            db.Products.Add(product);

            await db.SaveChangesAsync();

            var service = new StockService(db);

            await service.ReceiveFromProductionAsync(
                product.Id,
                50,
                "Pracownik magazynu");

            var updatedProduct = await db.Products
                .AsNoTracking()
                .SingleAsync(p => p.Id == product.Id);

            Assert.Equal(150, updatedProduct.Quantity);

            var movement = await db.StockMovements
                .AsNoTracking()
                .SingleAsync();

            Assert.Equal(50, movement.QuantityChange);

            Assert.Equal(
                StockMovementType.ProductionReceipt,
                movement.MovementType);

            Assert.Equal(
                "Pracownik magazynu",
                movement.PerformedBy);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public async Task ReceiveFromProduction_WithInvalidQuantity_ShouldThrow(
            int quantity)
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var service = new StockService(database.Db);

            await Assert.ThrowsAsync<ArgumentException>(
                () => service.ReceiveFromProductionAsync(
                    1,
                    quantity,
                    "Tester"));

            Assert.Empty(
                await database.Db.StockMovements.ToListAsync());
        }

        [Fact]
        public async Task ReceiveFromProduction_WithInactiveProduct_ShouldThrow()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var db = database.Db;

            var product = new Product
            {
                Name = "Nieaktywny produkt",
                SKU = "INACTIVE-001",
                Quantity = 20,
                Unit = "szt.",
                IsActive = false
            };

            db.Products.Add(product);

            await db.SaveChangesAsync();

            var service = new StockService(db);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ReceiveFromProductionAsync(
                    product.Id,
                    10,
                    "Tester"));

            var updatedProduct = await db.Products
                .AsNoTracking()
                .SingleAsync();

            Assert.Equal(20, updatedProduct.Quantity);

            Assert.Empty(await db.StockMovements.ToListAsync());
        }
    }
}