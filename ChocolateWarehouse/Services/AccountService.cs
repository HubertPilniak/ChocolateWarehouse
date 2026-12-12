using ChocolateWarehouse.Data;
using ChocolateWarehouse.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ChocolateWarehouse.Services
{
    public class AccountService
    {
        private readonly ApplicationDbContext _db;

        private readonly IPasswordHasher<UserAccount> _passwordHasher;

        public AccountService(
            ApplicationDbContext db,
            IPasswordHasher<UserAccount> passwordHasher)
        {
            _db = db;
            _passwordHasher = passwordHasher;
        }

        public async Task<UserAccount?> AuthenticateAsync(
            string username,
            string password)
        {
            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrEmpty(password))
            {
                return null;
            }

            string normalizedUsername =
                username.Trim().ToLowerInvariant();

            var account = await _db.UserAccounts
                .Include(a => a.Store)
                .SingleOrDefaultAsync(
                    a => a.Username == normalizedUsername);

            if (account == null || !account.IsActive)
                return null;

            if (account.Role == AccountRole.Store &&
                (account.Store == null || !account.Store.IsActive))
            {
                return null;
            }

            var result = _passwordHasher.VerifyHashedPassword(
                account,
                account.PasswordHash,
                password);

            if (result == PasswordVerificationResult.Failed)
                return null;

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                account.PasswordHash =
                    _passwordHasher.HashPassword(account, password);

                await _db.SaveChangesAsync();
            }

            return account;
        }
    }
}