using ChocolateWarehouse.Models;
using ChocolateWarehouse.Services;
using ChocolateWarehouse.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ChocolateWarehouse.Tests.Services
{
    public class StoreInventoryServiceTests
    {
        [Fact]
        public async Task UpdateMinimumQuantity_ShouldUpdateCorrectStoreOnly()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var db = database.Db;

            var storeA = new Store
            {
                Name = "Warszawa",
                IsActive = true
            };

            var storeB = new Store
            {
                Name = "Kraków",
                IsActive = true
            };

            var product = new Product
            {
                Name = "Czekolada mleczna",
                SKU = "MILK-001",
                Quantity = 100,
                Unit = "szt.",
                IsActive = true
            };

            db.AddRange(storeA, storeB, product);

            await db.SaveChangesAsync();

            var inventoryA = new StoreInventory
            {
                StoreId = storeA.Id,
                ProductId = product.Id,
                Quantity = 30,
                MinimumQuantity = 10
            };

            var inventoryB = new StoreInventory
            {
                StoreId = storeB.Id,
                ProductId = product.Id,
                Quantity = 20,
                MinimumQuantity = 5
            };

            db.StoreInventories.AddRange(inventoryA, inventoryB);

            await db.SaveChangesAsync();

            var service = new StoreInventoryService(db);

            await service.UpdateMinimumQuantityAsync(
                storeA.Id,
                product.Id,
                25);

            var updatedA = await db.StoreInventories
                .AsNoTracking()
                .SingleAsync(i =>
                    i.StoreId == storeA.Id);

            Assert.Equal(25, updatedA.MinimumQuantity);

            var unchangedB = await db.StoreInventories
                .AsNoTracking()
                .SingleAsync(i =>
                    i.StoreId == storeB.Id);

            Assert.Equal(5, unchangedB.MinimumQuantity);
        }

        [Fact]
        public async Task UpdateMinimumQuantity_ForAnotherStoresProduct_ShouldThrow()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var db = database.Db;

            var store = new Store
            {
                Name = "Warszawa",
                IsActive = true
            };

            var product = new Product
            {
                Name = "Czekolada",
                SKU = "CHOC-001",
                Quantity = 100,
                Unit = "szt."
            };

            db.AddRange(store, product);

            await db.SaveChangesAsync();

            var service = new StoreInventoryService(db);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.UpdateMinimumQuantityAsync(
                    store.Id,
                    product.Id,
                    50));

            Assert.Empty(
                await db.StoreInventories.ToListAsync());
        }

        [Theory]
        [InlineData(-1)]
        public async Task UpdateMinimumQuantity_WithNegativeValue_ShouldThrow(
            int minimumQuantity)
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var service = new StoreInventoryService(database.Db);

            await Assert.ThrowsAsync<ArgumentException>(
                () => service.UpdateMinimumQuantityAsync(
                    1,
                    1,
                    minimumQuantity));
        }
    }
}