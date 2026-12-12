using System.Net;
using System.Text.RegularExpressions;
using NBomber.CSharp;

string baseUrl = RequiredEnvironmentVariable("CHW_BASE_URL");
string username = RequiredEnvironmentVariable("CHW_STORE_USER");
string password = RequiredEnvironmentVariable("CHW_STORE_PASSWORD");

var cookieContainer = new CookieContainer();
using var handler = new HttpClientHandler
{
    UseCookies = true,
    CookieContainer = cookieContainer,
    AllowAutoRedirect = false,
    ServerCertificateCustomValidationCallback =
        HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
};

using var httpClient = new HttpClient(handler)
{
    BaseAddress = new Uri(baseUrl),
    Timeout = TimeSpan.FromSeconds(10)
};

await LoginAsync(httpClient, username, password);

var scenario = Scenario.Create("store_dashboard_read", async _ =>
{
    try
    {
        using var response = await httpClient.GetAsync("/");
        return response.IsSuccessStatusCode ? Response.Ok() : Response.Fail();
    }
    catch (HttpRequestException)
    {
        return Response.Fail();
    }
    catch (TaskCanceledException)
    {
        return Response.Fail();
    }
})
.WithoutWarmUp()
.WithLoadSimulations(
    Simulation.Inject(
        rate: 5,
        interval: TimeSpan.FromSeconds(1),
        during: TimeSpan.FromMinutes(2))
);

NBomberRunner
    .RegisterScenarios(scenario)
    .Run();

static async Task LoginAsync(HttpClient client, string username, string password)
{
    using var loginPage = await client.GetAsync("/Login");
    loginPage.EnsureSuccessStatusCode();

    string html = await loginPage.Content.ReadAsStringAsync();
    var match = Regex.Match(
        html,
        "<input(?=[^>]*name=\\\"__RequestVerificationToken\\\")(?=[^>]*value=\\\"([^\\\"]+)\\\")[^>]*>",
        RegexOptions.IgnoreCase);

    if (!match.Success)
        throw new InvalidOperationException(
            "Nie znaleziono tokenu antyforgery na stronie logowania.");

    string token = WebUtility.HtmlDecode(match.Groups[1].Value);

    using var content = new FormUrlEncodedContent(new Dictionary<string, string>
    {
        ["Input.Username"] = username,
        ["Input.Password"] = password,
        ["__RequestVerificationToken"] = token
    });

    using var response = await client.PostAsync("/Login", content);

    if (response.StatusCode is not (HttpStatusCode.Redirect or HttpStatusCode.SeeOther))
        throw new InvalidOperationException(
            $"Logowanie do testu obciążeniowego nie powiodło się. HTTP {(int)response.StatusCode}.");
}

static string RequiredEnvironmentVariable(string name)
{
    return Environment.GetEnvironmentVariable(name)
        ?? throw new InvalidOperationException(
            $"Ustaw zmienną środowiskową {name} przed uruchomieniem testu obciążeniowego.");
}
