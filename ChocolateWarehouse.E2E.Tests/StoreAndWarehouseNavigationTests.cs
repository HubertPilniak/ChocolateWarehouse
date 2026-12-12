using Microsoft.Playwright;
using Xunit;

namespace ChocolateWarehouse.E2E.Tests;

public class StoreAndWarehouseNavigationTests
{
    [Fact]
    public async Task Store_CanOpenOwnPanel_ButIsDeniedFromWarehousePanel()
    {
        string baseUrl = RequiredEnvironmentVariable("CHW_BASE_URL");
        string username = RequiredEnvironmentVariable("CHW_STORE_USER");
        string password = RequiredEnvironmentVariable("CHW_STORE_PASSWORD");

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions { Headless = true });

        var context = await browser.NewContextAsync(
            new BrowserNewContextOptions { IgnoreHTTPSErrors = true });
        var page = await context.NewPageAsync();

        await LoginAsync(page, baseUrl, username, password);

        await page.GotoAsync($"{baseUrl}/Store/Products");
        Assert.Contains("Mój magazyn", await page.Locator("h1").InnerTextAsync());

        await page.GotoAsync($"{baseUrl}/Products");
        Assert.Contains("/AccessDenied", page.Url);
        Assert.Contains("Brak uprawnień", await page.Locator("body").InnerTextAsync());

        await context.DisposeAsync();
    }

    [Fact]
    public async Task Warehouse_CanOpenWarehousePanel_ButIsDeniedFromStorePanel()
    {
        string baseUrl = RequiredEnvironmentVariable("CHW_BASE_URL");
        string username = RequiredEnvironmentVariable("CHW_WAREHOUSE_USER");
        string password = RequiredEnvironmentVariable("CHW_WAREHOUSE_PASSWORD");

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions { Headless = true });

        var context = await browser.NewContextAsync(
            new BrowserNewContextOptions { IgnoreHTTPSErrors = true });
        var page = await context.NewPageAsync();

        await LoginAsync(page, baseUrl, username, password);

        await page.GotoAsync($"{baseUrl}/Products");
        Assert.Contains("Produkty", await page.Locator("h1").InnerTextAsync());

        await page.GotoAsync($"{baseUrl}/Store/Products");
        Assert.Contains("/AccessDenied", page.Url);
        Assert.Contains("Brak uprawnień", await page.Locator("body").InnerTextAsync());

        await context.DisposeAsync();
    }

    private static async Task LoginAsync(
        IPage page,
        string baseUrl,
        string username,
        string password)
    {
        await page.GotoAsync($"{baseUrl}/Login");
        await page.GetByLabel("Login").FillAsync(username);
        await page.GetByLabel("Hasło").FillAsync(password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Zaloguj się" }).ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.DoesNotContain("/Login", page.Url);
    }

    private static string RequiredEnvironmentVariable(string name)
    {
        return Environment.GetEnvironmentVariable(name)
            ?? throw new InvalidOperationException(
                $"Ustaw zmienną środowiskową {name} przed uruchomieniem testu E2E.");
    }
}
