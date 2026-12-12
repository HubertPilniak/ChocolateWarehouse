using ChocolateWarehouse.Data;
using ChocolateWarehouse.Models;
using ChocolateWarehouse.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Xunit;

namespace ChocolateWarehouse.Tests.Services;

public class OrderServiceConcurrencyTests
{
    [Fact]
    public async Task TwoStoresOrderingMoreThanAvailableTogether_MustNotOversell()
    {
        string databasePath = Path.Combine(
            Path.GetTempPath(),
            $"ChocolateWarehouse-concurrency-{Guid.NewGuid():N}.db");

        string connectionString =
            $"Data Source={databasePath};Pooling=False;Default Timeout=10";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connectionString)
            .Options;

        try
        {
            int storeAId;
            int storeBId;
            int productId;

            await using (var seedDb = new ApplicationDbContext(options))
            {
                await seedDb.Database.EnsureCreatedAsync();

                var storeA = new Store { Name = "Sklep równoległy A", IsActive = true };
                var storeB = new Store { Name = "Sklep równoległy B", IsActive = true };
                var product = new Product
                {
                    Name = "Produkt limitowany",
                    SKU = "CONC-001",
                    Quantity = 100,
                    Unit = "szt.",
                    IsActive = true
                };

                seedDb.AddRange(storeA, storeB, product);
                await seedDb.SaveChangesAsync();

                storeAId = storeA.Id;
                storeBId = storeB.Id;
                productId = product.Id;
            }

            var startGate = new TaskCompletionSource(
                TaskCreationOptions.RunContinuationsAsynchronously);

            async Task<bool> TryPlaceOrderAsync(int storeId, string username)
            {
                await using var requestDb = new ApplicationDbContext(options);
                await startGate.Task;

                try
                {
                    var service = new OrderService(requestDb);
                    await service.PlaceOrderAsync(
                        storeId,
                        new List<OrderLineRequest> { new(productId, 60) },
                        username);
                    return true;
                }
                catch (InvalidOperationException)
                {
                    return false;
                }
            }

            var taskA = TryPlaceOrderAsync(storeAId, "store-a");
            var taskB = TryPlaceOrderAsync(storeBId, "store-b");
            startGate.SetResult();

            bool[] results = await Task.WhenAll(taskA, taskB);

            Assert.Equal(1, results.Count(result => result));

            await using var verifyDb = new ApplicationDbContext(options);

            var finalProduct = await verifyDb.Products.AsNoTracking()
                .SingleAsync(p => p.Id == productId);

            var orders = await verifyDb.Orders.AsNoTracking().ToListAsync();
            var inventories = await verifyDb.StoreInventories.AsNoTracking().ToListAsync();
            var movements = await verifyDb.StockMovements.AsNoTracking().ToListAsync();

            Assert.Equal(40, finalProduct.Quantity);
            Assert.True(finalProduct.Quantity >= 0);
            Assert.Single(orders);
            Assert.Single(inventories);
            Assert.Equal(60, inventories.Single().Quantity);
            Assert.Single(movements);
            Assert.Equal(-60, movements.Single().QuantityChange);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(databasePath))
                File.Delete(databasePath);
        }
    }
}
