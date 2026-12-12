using ChocolateWarehouse.Data;
using ChocolateWarehouse.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ChocolateWarehouse.Services
{
    public class StoreService
    {
        private readonly ApplicationDbContext _db;

        private readonly IPasswordHasher<UserAccount> _passwordHasher;

        public StoreService(
            ApplicationDbContext db,
            IPasswordHasher<UserAccount> passwordHasher)
        {
            _db = db;
            _passwordHasher = passwordHasher;
        }

        public async Task<List<Store>> GetAllAsync()
        {
            return await _db.Stores
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .ToListAsync();
        }

        public async Task<List<Store>> GetActiveAsync()
        {
            return await _db.Stores
                .AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync();
        }

        public async Task<Store> CreateAsync(
            string name,
            string? address,
            string? email,
            string username,
            string password)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException(
                    "Nazwa sklepu jest wymagana.");

            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException(
                    "Nazwa użytkownika jest wymagana.");

            if (string.IsNullOrWhiteSpace(password))
                throw new ArgumentException(
                    "Hasło jest wymagane.");

            if (password.Length < 6)
                throw new ArgumentException(
                    "Hasło musi mieć minimum 6 znaków.");

            string normalizedUsername =
                username.Trim().ToLowerInvariant();

            bool usernameExists = await _db.UserAccounts
                .AnyAsync(a => a.Username == normalizedUsername);

            if (usernameExists)
                throw new InvalidOperationException(
                    "Podana nazwa użytkownika jest już zajęta.");

            string normalizedName = name.Trim();

            bool storeExists = await _db.Stores
                .AnyAsync(s => s.Name == normalizedName);

            if (storeExists)
                throw new InvalidOperationException(
                    "Sklep o podanej nazwie już istnieje.");

            var store = new Store
            {
                Name = normalizedName,
                Address = address?.Trim(),
                Email = email?.Trim(),
                IsActive = true
            };

            var account = new UserAccount
            {
                Username = normalizedUsername,
                Role = AccountRole.Store,
                IsActive = true,
                Store = store
            };

            account.PasswordHash =
                _passwordHasher.HashPassword(account, password);

            _db.Stores.Add(store);
            _db.UserAccounts.Add(account);

            await _db.SaveChangesAsync();

            return store;
        }
    }
}