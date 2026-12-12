using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace ChocolateWarehouse.Tests.Authorization
{
    public class TestAuthHandler
        : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "TestAuthentication";

        public TestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult>
            HandleAuthenticateAsync()
        {
            string? role = Request.Headers["X-Test-Role"]
                .FirstOrDefault();

            if (string.IsNullOrWhiteSpace(role))
            {
                return Task.FromResult(
                    AuthenticateResult.NoResult());
            }

            var claims = new List<Claim>
            {
                new(
                    ClaimTypes.Name,
                    "test-user"),

                new(
                    ClaimTypes.NameIdentifier,
                    "1"),

                new(
                    ClaimTypes.Role,
                    role)
            };

            string? storeId =
                Request.Headers["X-Test-StoreId"].FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(storeId))
            {
                claims.Add(new Claim("StoreId", storeId));
            }

            var identity = new ClaimsIdentity(
                claims,
                SchemeName);

            var principal = new ClaimsPrincipal(identity);

            var ticket = new AuthenticationTicket(
                principal,
                SchemeName);

            return Task.FromResult(
                AuthenticateResult.Success(ticket));
        }
    }
}