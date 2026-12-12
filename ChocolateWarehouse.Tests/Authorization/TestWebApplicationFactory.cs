using ChocolateWarehouse.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ChocolateWarehouse.Tests.Authorization
{
    public class TestWebApplicationFactory
        : WebApplicationFactory<Program>
    {
        private readonly string _databasePath;

        public TestWebApplicationFactory()
        {
            _databasePath = Path.Combine(
                Path.GetTempPath(),
                $"ChocolateWarehouse-{Guid.NewGuid():N}.db");

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite($"Data Source={_databasePath};Pooling=False")
                .Options;

            using var db = new ApplicationDbContext(options);

            db.Database.EnsureCreated();
        }

        protected override void ConfigureWebHost(
            IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");

            builder.ConfigureAppConfiguration((context, configuration) =>
            {
                configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] =
                            $"Data Source={_databasePath};Pooling=False",

                        ["InitialWarehouseAccount:Username"] =
                            "test-magazyn",

                        ["InitialWarehouseAccount:Password"] =
                            "test-magazyn123"
                    });
            });

            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme =
                        TestAuthHandler.SchemeName;

                    options.DefaultChallengeScheme =
                        TestAuthHandler.SchemeName;

                    options.DefaultForbidScheme =
                        TestAuthHandler.SchemeName;

                }).AddScheme<
                    AuthenticationSchemeOptions,
                    TestAuthHandler>(
                        TestAuthHandler.SchemeName,
                        options => { });
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (disposing && File.Exists(_databasePath))
            {
                File.Delete(_databasePath);
            }
        }
    }
}