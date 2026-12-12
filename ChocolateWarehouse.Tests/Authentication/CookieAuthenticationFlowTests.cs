using System.Net;
using System.Text.RegularExpressions;
using System.Net.Http;
using Xunit;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ChocolateWarehouse.Tests.Authentication;

public class CookieAuthenticationFlowTests
    : IClassFixture<CookieAuthWebApplicationFactory>
{
    private readonly CookieAuthWebApplicationFactory _factory;

    public CookieAuthenticationFlowTests(CookieAuthWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Warehouse_CanLoginAndOpenWarehousePage()
    {
        using var client = CreateClient();

        var loginResponse = await LoginAsync(
            client,
            "test-magazyn",
            "test-magazyn-123");

        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);

        var productsResponse = await client.GetAsync("/Products");
        Assert.Equal(HttpStatusCode.OK, productsResponse.StatusCode);

        var dashboardResponse = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, dashboardResponse.StatusCode);
    }

    [Fact]
    public async Task Login_WithIncorrectPassword_ShouldNotCreateAuthenticatedSession()
    {
        using var client = CreateClient();

        var response = await LoginAsync(
            client,
            "test-magazyn",
            "incorrect-password");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var setCookieHeaders = response.Headers.TryGetValues(
            "Set-Cookie", out var cookies)
                ? cookies
                : Enumerable.Empty<string>();

        Assert.DoesNotContain(
            setCookieHeaders,
            cookie => cookie.StartsWith(
                "ChocolateWarehouse.Auth=",
                StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Store_CanOpenOwnPages_ButCannotOpenWarehousePages()
    {
        await _factory.CreateStoreAccountAsync();
        using var client = CreateClient();

        var loginResponse = await LoginAsync(
            client,
            "test-sklep",
            "test-sklep-123");

        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);

        var ownInventory = await client.GetAsync("/Store/Products");
        Assert.Equal(HttpStatusCode.OK, ownInventory.StatusCode);

        var ownOrders = await client.GetAsync("/Store/Orders");
        Assert.Equal(HttpStatusCode.OK, ownOrders.StatusCode);

        var warehousePage = await client.GetAsync("/Products");
        Assert.Equal(HttpStatusCode.Redirect, warehousePage.StatusCode);
        Assert.Contains("/AccessDenied", warehousePage.Headers.Location?.ToString());

        var deniedLocation = warehousePage.Headers.Location;
        Assert.NotNull(deniedLocation);
        using var deniedPage = await client.GetAsync(deniedLocation!);
        Assert.Equal(HttpStatusCode.OK, deniedPage.StatusCode);
        Assert.Contains(
            "Brak uprawnień",
            await deniedPage.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Logout_ShouldRemoveAuthenticationCookie()
    {
        using var client = CreateClient();

        var loginResponse = await LoginAsync(
            client,
            "test-magazyn",
            "test-magazyn-123");

        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);

        var dashboard = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, dashboard.StatusCode);

        string dashboardHtml = await dashboard.Content.ReadAsStringAsync();
        string token = ExtractAntiforgeryToken(dashboardHtml);

        var logoutResponse = await client.PostAsync(
            "/Logout",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));

        Assert.Equal(HttpStatusCode.Redirect, logoutResponse.StatusCode);
        Assert.Contains("/Login", logoutResponse.Headers.Location?.ToString());

        var protectedResponse = await client.GetAsync("/Products");
        Assert.Equal(HttpStatusCode.Redirect, protectedResponse.StatusCode);
        Assert.Contains("/Login", protectedResponse.Headers.Location?.ToString());
    }

    private HttpClient CreateClient()
    {
        return _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
    }

    private static async Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string username,
        string password)
    {
        using var loginPage = await client.GetAsync("/Login");
        Assert.Equal(HttpStatusCode.OK, loginPage.StatusCode);

        string html = await loginPage.Content.ReadAsStringAsync();
        string token = ExtractAntiforgeryToken(html);

        return await client.PostAsync(
            "/Login",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.Username"] = username,
                ["Input.Password"] = password,
                ["__RequestVerificationToken"] = token
            }));
    }

    private static string ExtractAntiforgeryToken(string html)
    {
        var match = Regex.Match(
            html,
            "<input(?=[^>]*name=\\\"__RequestVerificationToken\\\")(?=[^>]*value=\\\"([^\\\"]+)\\\")[^>]*>",
            RegexOptions.IgnoreCase);

        Assert.True(
            match.Success,
            "Nie znaleziono tokenu antyforgery w formularzu Razor Pages.");

        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }
}
