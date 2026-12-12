using ChocolateWarehouse.Data;
using ChocolateWarehouse.Models;
using ChocolateWarehouse.Services;
using ChocolateWarehouse.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ChocolateWarehouse.Tests.Services
{
    public class OrderServiceTests
    {
        private static async Task<(Store Store, Product Product)>
            SeedStoreAndProductAsync(
                ApplicationDbContext db,
                int initialQuantity = 100)
        {
            var store = new Store
            {
                Name = "Sklep testowy",
                IsActive = true
            };

            var product = new Product
            {
                Name = "Czekolada testowa",
                SKU = "TEST-001",
                Quantity = initialQuantity,
                Unit = "szt.",
                IsActive = true
            };

            db.Stores.Add(store);
            db.Products.Add(product);

            await db.SaveChangesAsync();

            return (store, product);
        }

        [Fact]
        public async Task PlaceOrder_ShouldUpdateBothInventoriesAndCreateHistory()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var db = database.Db;

            var (store, product) =
                await SeedStoreAndProductAsync(db, 100);

            var service = new OrderService(db);

            int orderId = await service.PlaceOrderAsync(
                store.Id,
                new List<OrderLineRequest>
                {
                    new(product.Id, 30)
                },
                "warszawa");

            var centralStock = await db.Products
                .AsNoTracking()
                .SingleAsync(p => p.Id == product.Id);

            Assert.Equal(70, centralStock.Quantity);

            var storeStock = await db.StoreInventories
                .AsNoTracking()
                .SingleAsync(i =>
                    i.StoreId == store.Id &&
                    i.ProductId == product.Id);

            Assert.Equal(30, storeStock.Quantity);

            var order = await db.Orders
                .AsNoTracking()
                .Include(o => o.Items)
                .SingleAsync(o => o.Id == orderId);

            Assert.Equal(OrderStatus.Placed, order.Status);
            Assert.Single(order.Items);
            Assert.Equal(30, order.Items.First().Quantity);

            var movement = await db.StockMovements
                .AsNoTracking()
                .SingleAsync(m => m.OrderId == orderId);

            Assert.Equal(-30, movement.QuantityChange);

            Assert.Equal(
                StockMovementType.OrderPlacement,
                movement.MovementType);

            Assert.Equal("warszawa", movement.PerformedBy);
        }

        [Fact]
        public async Task PlaceOrder_WithInsufficientStock_ShouldNotChangeDatabase()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var db = database.Db;

            var (store, product) =
                await SeedStoreAndProductAsync(db, 10);

            var service = new OrderService(db);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.PlaceOrderAsync(
                    store.Id,
                    new List<OrderLineRequest>
                    {
                        new(product.Id, 20)
                    },
                    "warszawa"));

            var updatedProduct = await db.Products
                .AsNoTracking()
                .SingleAsync(p => p.Id == product.Id);

            Assert.Equal(10, updatedProduct.Quantity);

            Assert.Empty(await db.Orders.ToListAsync());

            Assert.Empty(await db.StoreInventories.ToListAsync());

            Assert.Empty(await db.StockMovements.ToListAsync());
        }

        [Fact]
        public async Task PlaceOrder_WithDuplicateProducts_ShouldCombineQuantities()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var db = database.Db;

            var (store, product) =
                await SeedStoreAndProductAsync(db, 100);

            var service = new OrderService(db);

            int orderId = await service.PlaceOrderAsync(
                store.Id,
                new List<OrderLineRequest>
                {
                    new(product.Id, 10),
                    new(product.Id, 15)
                },
                "warszawa");

            var order = await db.Orders
                .AsNoTracking()
                .Include(o => o.Items)
                .SingleAsync(o => o.Id == orderId);

            Assert.Single(order.Items);
            Assert.Equal(25, order.Items.First().Quantity);

            var centralStock = await db.Products
                .AsNoTracking()
                .SingleAsync(p => p.Id == product.Id);

            var storeStock = await db.StoreInventories
                .AsNoTracking()
                .SingleAsync(i =>
                    i.StoreId == store.Id &&
                    i.ProductId == product.Id);

            Assert.Equal(75, centralStock.Quantity);
            Assert.Equal(25, storeStock.Quantity);

            var movement = await db.StockMovements
                .SingleAsync(m => m.OrderId == orderId);

            Assert.Equal(-25, movement.QuantityChange);
        }

        [Fact]
        public async Task CancelOrder_ShouldRestoreCentralStockAndRemoveStoreStock()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var db = database.Db;

            var (store, product) =
                await SeedStoreAndProductAsync(db, 100);

            var service = new OrderService(db);

            int orderId = await service.PlaceOrderAsync(
                store.Id,
                new List<OrderLineRequest>
                {
                    new(product.Id, 30)
                },
                "warszawa");

            await service.CancelOrderAsync(
                orderId,
                "Pracownik magazynu");

            var centralStock = await db.Products
                .AsNoTracking()
                .SingleAsync(p => p.Id == product.Id);

            Assert.Equal(100, centralStock.Quantity);

            var storeStock = await db.StoreInventories
                .AsNoTracking()
                .SingleAsync(i =>
                    i.StoreId == store.Id &&
                    i.ProductId == product.Id);

            Assert.Equal(0, storeStock.Quantity);

            var order = await db.Orders
                .AsNoTracking()
                .SingleAsync(o => o.Id == orderId);

            Assert.Equal(OrderStatus.Cancelled, order.Status);

            var movements = await db.StockMovements
                .AsNoTracking()
                .Where(m => m.OrderId == orderId)
                .OrderBy(m => m.Id)
                .ToListAsync();

            Assert.Equal(2, movements.Count);

            Assert.Equal(-30, movements[0].QuantityChange);
            Assert.Equal(30, movements[1].QuantityChange);

            Assert.Equal(
                StockMovementType.OrderCancellation,
                movements[1].MovementType);

            Assert.Equal(
                "Pracownik magazynu",
                movements[1].PerformedBy);
        }

        [Fact]
        public async Task CancelOrderForStore_ShouldRejectAnotherStoresOrder()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var db = database.Db;

            var (storeA, product) =
                await SeedStoreAndProductAsync(db, 100);

            var storeB = new Store
            {
                Name = "Drugi sklep",
                IsActive = true
            };

            db.Stores.Add(storeB);

            await db.SaveChangesAsync();

            var service = new OrderService(db);

            int orderId = await service.PlaceOrderAsync(
                storeA.Id,
                new List<OrderLineRequest>
                {
                    new(product.Id, 30)
                },
                "sklepA");

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CancelOrderForStoreAsync(
                    orderId,
                    storeB.Id,
                    "sklepB"));

            var centralStock = await db.Products
                .AsNoTracking()
                .SingleAsync(p => p.Id == product.Id);

            Assert.Equal(70, centralStock.Quantity);

            var order = await db.Orders
                .AsNoTracking()
                .SingleAsync(o => o.Id == orderId);

            Assert.Equal(OrderStatus.Placed, order.Status);

            Assert.Empty(await db.StoreInventories
                .Where(i => i.StoreId == storeB.Id)
                .ToListAsync());

            Assert.Single(await db.StockMovements.ToListAsync());
        }

        [Fact]
        public async Task CancelOrder_Twice_ShouldNotRestoreStockTwice()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var db = database.Db;

            var (store, product) =
                await SeedStoreAndProductAsync(db, 100);

            var service = new OrderService(db);

            int orderId = await service.PlaceOrderAsync(
                store.Id,
                new List<OrderLineRequest>
                {
                    new(product.Id, 30)
                },
                "warszawa");

            await service.CancelOrderAsync(
                orderId,
                "Pracownik magazynu");

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CancelOrderAsync(
                    orderId,
                    "Pracownik magazynu"));

            var centralStock = await db.Products
                .AsNoTracking()
                .SingleAsync(p => p.Id == product.Id);

            var storeStock = await db.StoreInventories
                .AsNoTracking()
                .SingleAsync(i =>
                    i.StoreId == store.Id &&
                    i.ProductId == product.Id);

            Assert.Equal(100, centralStock.Quantity);
            Assert.Equal(0, storeStock.Quantity);

            Assert.Equal(2, await db.StockMovements.CountAsync());
        }

        [Fact]
        public async Task GetForStore_ShouldReturnOnlyRequestedStoresOrders()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var db = database.Db;

            var (storeA, product) =
                await SeedStoreAndProductAsync(db, 100);

            var storeB = new Store
            {
                Name = "Drugi sklep",
                IsActive = true
            };

            db.Stores.Add(storeB);

            await db.SaveChangesAsync();

            var service = new OrderService(db);

            await service.PlaceOrderAsync(
                storeA.Id,
                new List<OrderLineRequest>
                {
                    new(product.Id, 10)
                },
                "sklepA");

            await service.PlaceOrderAsync(
                storeB.Id,
                new List<OrderLineRequest>
                {
                    new(product.Id, 20)
                },
                "sklepB");

            var ordersA = await service.GetForStoreAsync(storeA.Id);
            var ordersB = await service.GetForStoreAsync(storeB.Id);

            Assert.Single(ordersA);
            Assert.Single(ordersB);

            Assert.All(
                ordersA,
                order => Assert.Equal(storeA.Id, order.StoreId));

            Assert.All(
                ordersB,
                order => Assert.Equal(storeB.Id, order.StoreId));
        }
    }
}