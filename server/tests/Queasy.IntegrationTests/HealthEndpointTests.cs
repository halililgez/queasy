using System.Net;
using Queasy.IntegrationTests.Infrastructure;

namespace Queasy.IntegrationTests;

public class HealthEndpointTests(QueasyApiFactory factory)
{
    [Fact]
    public async Task Health_endpoint_reports_healthy()
    {
        using var client = factory.CreateApiClient();

        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
