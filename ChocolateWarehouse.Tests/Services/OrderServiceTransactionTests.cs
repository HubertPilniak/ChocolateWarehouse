using ChocolateWarehouse.Data;
using ChocolateWarehouse.Models;
using ChocolateWarehouse.Services;
using ChocolateWarehouse.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ChocolateWarehouse.Tests.Services;

public class OrderServiceTransactionTests
{
    [Fact]
    public async Task PlaceOrder_WhenSecondOrderItemInsertFails_RollsBackAllChanges()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Db;

        var store = new Store { Name = "Sklep rollback", IsActive = true };
        var productA = new Product
        {
            Name = "Czekolada mleczna", SKU = "RB-MILK", Quantity = 100,
            Unit = "szt.", IsActive = true
        };
        var productB = new Product
        {
            Name = "Kakao", SKU = "RB-COCOA", Quantity = 40,
            Unit = "kg", IsActive = true
        };

        db.AddRange(store, productA, productB);
        await db.SaveChangesAsync();

        await db.Database.ExecuteSqlRawAsync($"""
            CREATE TRIGGER FailSecondOrderItem
            BEFORE INSERT ON "OrderItems"
            WHEN NEW."ProductId" = {productB.Id}
            BEGIN
                SELECT RAISE(ABORT, 'forced-test-failure');
            END;
            """);

        var service = new OrderService(db);

        await Assert.ThrowsAsync<DbUpdateException>(() => service.PlaceOrderAsync(
            store.Id,
            new List<OrderLineRequest>
            {
                new(productA.Id, 10),
                new(productB.Id, 5)
            },
            "rollback-tester"));

        db.ChangeTracker.Clear();

        var savedA = await db.Products.AsNoTracking()
            .SingleAsync(p => p.Id == productA.Id);
        var savedB = await db.Products.AsNoTracking()
            .SingleAsync(p => p.Id == productB.Id);

        Assert.Equal(100, savedA.Quantity);
        Assert.Equal(40, savedB.Quantity);
        Assert.Empty(await db.Orders.AsNoTracking().ToListAsync());
        Assert.Empty(await db.OrderItems.AsNoTracking().ToListAsync());
        Assert.Empty(await db.StoreInventories.AsNoTracking().ToListAsync());
        Assert.Empty(await db.StockMovements.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task CancelOrder_WhenCancellationHistoryInsertFails_RollsBackBothInventoriesAndStatus()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Db;

        var store = new Store { Name = "Sklep anulowanie rollback", IsActive = true };
        var product = new Product
        {
            Name = "Czekolada gorzka", SKU = "RB-DARK", Quantity = 100,
            Unit = "szt.", IsActive = true
        };

        db.AddRange(store, product);
        await db.SaveChangesAsync();

        var service = new OrderService(db);
        int orderId = await service.PlaceOrderAsync(
            store.Id,
            new List<OrderLineRequest> { new(product.Id, 20) },
            "store-test");

        await db.Database.ExecuteSqlRawAsync($"""
            CREATE TRIGGER FailCancellationMovement
            BEFORE INSERT ON "StockMovements"
            WHEN NEW."MovementType" = 'OrderCancellation'
            BEGIN
                SELECT RAISE(ABORT, 'forced-cancellation-failure');
            END;
            """);

        await Assert.ThrowsAsync<DbUpdateException>(() => service.CancelOrderAsync(
            orderId,
            "Pracownik magazynu"));

        db.ChangeTracker.Clear();

        var savedProduct = await db.Products.AsNoTracking()
            .SingleAsync(p => p.Id == product.Id);
        var savedInventory = await db.StoreInventories.AsNoTracking()
            .SingleAsync(i => i.StoreId == store.Id && i.ProductId == product.Id);
        var savedOrder = await db.Orders.AsNoTracking()
            .SingleAsync(o => o.Id == orderId);

        Assert.Equal(80, savedProduct.Quantity);
        Assert.Equal(20, savedInventory.Quantity);
        Assert.Equal(OrderStatus.Placed, savedOrder.Status);
        Assert.Single(await db.StockMovements.AsNoTracking().ToListAsync());
    }
}
