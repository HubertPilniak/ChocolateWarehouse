using ChocolateWarehouse.Data;
using ChocolateWarehouse.Models;
using ChocolateWarehouse.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Data.Sqlite;

namespace ChocolateWarehouse.Tests.Authentication;

public sealed class CookieAuthWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath;

    public CookieAuthWebApplicationFactory()
    {
        _databasePath = Path.Combine(
            Path.GetTempPath(),
            $"ChocolateWarehouse-cookie-{Guid.NewGuid():N}.db");

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite($"Data Source={_databasePath};Pooling=False")
            .Options;

        using var db = new ApplicationDbContext(options);
        db.Database.EnsureCreated();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    $"Data Source={_databasePath};Pooling=False",
                ["InitialWarehouseAccount:Username"] = "test-magazyn",
                ["InitialWarehouseAccount:Password"] = "test-magazyn-123"
            });
        });
    }

    public async Task CreateStoreAccountAsync()
    {
        using var scope = Services.CreateScope();
        var storeService = scope.ServiceProvider.GetRequiredService<StoreService>();

        await storeService.CreateAsync(
            name: "Sklep do testów cookies",
            address: "Adres testowy",
            email: "cookies-test@example.invalid",
            username: "test-sklep",
            password: "test-sklep-123");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            SqliteConnection.ClearAllPools();

            if (File.Exists(_databasePath))
                File.Delete(_databasePath);
        }
    }
}
