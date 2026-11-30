using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using QuanLyChoThuePhongTroWeb.Web.IntegrationTests.Fixtures;
using Xunit;

namespace QuanLyChoThuePhongTroWeb.Web.IntegrationTests
{
    // /healthz cho Azure App Service Health check: không cần đăng nhập, chỉ trả trạng thái.
    [Collection(WebTestCollection.Name)]
    public class HealthCheckEndpointTests
    {
        private readonly CustomWebApplicationFactory _factory;

        public HealthCheckEndpointTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Anonymous_DatabaseReachable_Returns200Healthy()
        {
            var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

            var res = await client.GetAsync("/healthz");

            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            Assert.Equal("Healthy", await res.Content.ReadAsStringAsync());
        }
    }
}
