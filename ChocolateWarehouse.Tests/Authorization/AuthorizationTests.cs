using System.Net;
using Xunit;

namespace ChocolateWarehouse.Tests.Authorization
{
    public class AuthorizationTests
        : IClassFixture<TestWebApplicationFactory>
    {
        private readonly TestWebApplicationFactory _factory;

        public AuthorizationTests(TestWebApplicationFactory factory)
        {
            _factory = factory;
        }

        [Theory]

        [InlineData("Warehouse", "/", 200)]
        [InlineData("Warehouse", "/Products", 200)]
        [InlineData("Warehouse", "/Production/Create", 200)]
        [InlineData("Warehouse", "/Stores", 200)]
        [InlineData("Warehouse", "/Orders", 200)]
        [InlineData("Warehouse", "/StockHistory", 200)]

        [InlineData("Warehouse", "/Store/Products", 403)]
        [InlineData("Warehouse", "/Store/Orders", 403)]

        [InlineData("Store", "/", 200)]
        [InlineData("Store", "/Store/Products", 200)]
        [InlineData("Store", "/Store/Orders", 200)]
        [InlineData("Store", "/Store/Orders/Create", 200)]

        [InlineData("Store", "/Products", 403)]
        [InlineData("Store", "/Production/Create", 403)]
        [InlineData("Store", "/Stores", 403)]
        [InlineData("Store", "/Orders", 403)]
        [InlineData("Store", "/StockHistory", 403)]

        public async Task User_ShouldHaveAccessOnlyToAssignedPages(
            string role,
            string path,
            int expectedStatusCode)
        {
            using var client = _factory.CreateClient();

            client.DefaultRequestHeaders.Add(
                "X-Test-Role",
                role);

            client.DefaultRequestHeaders.Add(
                "X-Test-StoreId",
                "1");

            var response = await client.GetAsync(path);

            Assert.Equal(
                (HttpStatusCode)expectedStatusCode,
                response.StatusCode);
        }

        [Fact]
        public async Task AnonymousUser_ShouldNotAccessProducts()
        {
            using var client = _factory.CreateClient();

            var response = await client.GetAsync("/Products");

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        [Fact]
        public async Task AnonymousUser_ShouldAccessLoginPage()
        {
            using var client = _factory.CreateClient();

            var response = await client.GetAsync("/Login");

            Assert.Equal(
                HttpStatusCode.OK,
                response.StatusCode);
        }
    }
}