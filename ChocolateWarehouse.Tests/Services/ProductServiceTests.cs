using ChocolateWarehouse.Models;
using ChocolateWarehouse.Services;
using ChocolateWarehouse.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ChocolateWarehouse.Tests.Services
{
    public class ProductServiceTests
    {
        [Fact]
        public async Task CreateProduct_WithValidData_ShouldCreateProduct()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var service = new ProductService(database.Db);

            var product = await service.CreateAsync(
                "Czekolada mleczna",
                "CH-MILK-001",
                "szt.",
                "Czekolada mleczna 100g");

            Assert.NotNull(product);
            Assert.Equal("Czekolada mleczna", product.Name);
            Assert.Equal("CH-MILK-001", product.SKU);
            Assert.Equal(0, product.Quantity);
            Assert.Equal("szt.", product.Unit);
            Assert.True(product.IsActive);

            var savedProduct = await database.Db.Products
                .AsNoTracking()
                .SingleAsync();

            Assert.Equal(product.Id, savedProduct.Id);
        }

        [Fact]
        public async Task CreateProduct_WithExistingSKU_ShouldThrow()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var service = new ProductService(database.Db);

            await service.CreateAsync(
                "Czekolada mleczna",
                "CH-MILK-001");

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateAsync(
                    "Czekolada gorzka",
                    "ch-milk-001"));

            Assert.Single(
                await database.Db.Products.ToListAsync());
        }

        [Fact]
        public async Task CreateProduct_WithEmptyName_ShouldThrow()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var service = new ProductService(database.Db);

            await Assert.ThrowsAsync<ArgumentException>(
                () => service.CreateAsync(
                    "",
                    "CH-MILK-001"));

            Assert.Empty(
                await database.Db.Products.ToListAsync());
        }

        [Fact]
        public async Task CreateProduct_WithEmptySKU_ShouldThrow()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var service = new ProductService(database.Db);

            await Assert.ThrowsAsync<ArgumentException>(
                () => service.CreateAsync(
                    "Czekolada mleczna",
                    ""));

            Assert.Empty(
                await database.Db.Products.ToListAsync());
        }
    }
}