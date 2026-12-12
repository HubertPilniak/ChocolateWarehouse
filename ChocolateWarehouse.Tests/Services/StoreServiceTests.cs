using ChocolateWarehouse.Models;
using ChocolateWarehouse.Services;
using ChocolateWarehouse.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ChocolateWarehouse.Tests.Services
{
    public class StoreServiceTests
    {
        private readonly PasswordHasher<UserAccount> _passwordHasher
            = new();

        [Fact]
        public async Task CreateStore_ShouldCreateStoreAndAccount()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var db = database.Db;

            var service = new StoreService(
                db,
                _passwordHasher);

            var store = await service.CreateAsync(
                "Sklep Warszawa",
                "Warszawa",
                "warszawa@example.com",
                "warszawa",
                "sklep123");

            Assert.NotNull(store);
            Assert.Equal("Sklep Warszawa", store.Name);

            var account = await db.UserAccounts
                .Include(a => a.Store)
                .SingleAsync();

            Assert.Equal("warszawa", account.Username);
            Assert.Equal(AccountRole.Store, account.Role);
            Assert.True(account.IsActive);

            Assert.NotNull(account.Store);
            Assert.Equal(store.Id, account.Store.Id);

            Assert.NotEqual("sklep123", account.PasswordHash);

            var passwordResult =
                _passwordHasher.VerifyHashedPassword(
                    account,
                    account.PasswordHash,
                    "sklep123");

            Assert.NotEqual(
                PasswordVerificationResult.Failed,
                passwordResult);
        }

        [Fact]
        public async Task CreateStore_WithExistingUsername_ShouldThrow()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var service = new StoreService(
                database.Db,
                _passwordHasher);

            await service.CreateAsync(
                "Sklep Warszawa",
                null,
                null,
                "warszawa",
                "sklep123");

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateAsync(
                    "Sklep Kraków",
                    null,
                    null,
                    "warszawa",
                    "sklep456"));

            Assert.Single(
                await database.Db.Stores.ToListAsync());

            Assert.Single(
                await database.Db.UserAccounts.ToListAsync());
        }

        [Fact]
        public async Task CreateStore_WithExistingName_ShouldThrow()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var service = new StoreService(
                database.Db,
                _passwordHasher);

            await service.CreateAsync(
                "Sklep Warszawa",
                null,
                null,
                "warszawa",
                "sklep123");

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateAsync(
                    "Sklep Warszawa",
                    null,
                    null,
                    "warszawa2",
                    "sklep456"));

            Assert.Single(
                await database.Db.Stores.ToListAsync());
        }
    }
}