using ChocolateWarehouse.Models;
using ChocolateWarehouse.Services;
using ChocolateWarehouse.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Xunit;

namespace ChocolateWarehouse.Tests.Services
{
    public class AccountServiceTests
    {
        private readonly PasswordHasher<UserAccount> _passwordHasher
            = new();

        private async Task<UserAccount> CreateAccountAsync(
            ChocolateWarehouse.Data.ApplicationDbContext db,
            string username,
            string password,
            AccountRole role = AccountRole.Warehouse,
            bool isActive = true,
            bool storeIsActive = true)
        {
            Store? store = null;

            if (role == AccountRole.Store)
            {
                store = new Store
                {
                    Name = $"Sklep {username}",
                    IsActive = storeIsActive
                };

                db.Stores.Add(store);
            }

            var account = new UserAccount
            {
                Username = username,
                Role = role,
                IsActive = isActive,
                Store = store
            };

            account.PasswordHash =
                _passwordHasher.HashPassword(account, password);

            db.UserAccounts.Add(account);

            await db.SaveChangesAsync();

            return account;
        }

        [Fact]
        public async Task Authenticate_WithCorrectCredentials_ShouldReturnAccount()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var db = database.Db;

            await CreateAccountAsync(
                db,
                "magazyn",
                "test123",
                AccountRole.Warehouse);

            var service = new AccountService(db, _passwordHasher);

            var result = await service.AuthenticateAsync(
                "magazyn",
                "test123");

            Assert.NotNull(result);
            Assert.Equal("magazyn", result.Username);
            Assert.Equal(AccountRole.Warehouse, result.Role);
        }

        [Fact]
        public async Task Authenticate_WithIncorrectPassword_ShouldReturnNull()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var db = database.Db;

            await CreateAccountAsync(
                db,
                "magazyn",
                "test123");

            var service = new AccountService(db, _passwordHasher);

            var result = await service.AuthenticateAsync(
                "magazyn",
                "wrongpassword");

            Assert.Null(result);
        }

        [Fact]
        public async Task Authenticate_WithInactiveAccount_ShouldReturnNull()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var db = database.Db;

            await CreateAccountAsync(
                db,
                "magazyn",
                "test123",
                isActive: false);

            var service = new AccountService(db, _passwordHasher);

            var result = await service.AuthenticateAsync(
                "magazyn",
                "test123");

            Assert.Null(result);
        }

        [Fact]
        public async Task Authenticate_WithInactiveStore_ShouldReturnNull()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var db = database.Db;

            await CreateAccountAsync(
                db,
                "warszawa",
                "test123",
                role: AccountRole.Store,
                storeIsActive: false);

            var service = new AccountService(db, _passwordHasher);

            var result = await service.AuthenticateAsync(
                "warszawa",
                "test123");

            Assert.Null(result);
        }

        [Fact]
        public async Task Authenticate_WithUnknownUsername_ShouldReturnNull()
        {
            await using var database =
                await TestDatabase.CreateAsync();

            var service = new AccountService(
                database.Db,
                _passwordHasher);

            var result = await service.AuthenticateAsync(
                "nieistniejący",
                "test123");

            Assert.Null(result);
        }
    }
}