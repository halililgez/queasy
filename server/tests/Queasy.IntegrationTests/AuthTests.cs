using System.Net;
using System.Net.Http.Json;
using Queasy.IntegrationTests.Infrastructure;

namespace Queasy.IntegrationTests;

public class AuthTests(QueasyApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Registered_host_can_log_in_and_reach_protected_endpoints()
    {
        using var client = await HostClient.CreateAsync(factory);

        var response = await client.GetAsync("/api/quizzes", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Quiz_endpoints_reject_anonymous_requests()
    {
        using var client = factory.CreateApiClient();

        var response = await client.GetAsync("/api/quizzes", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_with_a_wrong_password_fails()
    {
        using var client = factory.CreateApiClient();
        var email = $"host-{Guid.NewGuid():N}@queasy.test";
        await client.PostAsJsonAsync("/api/auth/register", new { email, password = HostClient.Password }, Ct);

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Wrong-Horse-9" }, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Weak_password_is_rejected_at_registration()
    {
        using var client = factory.CreateApiClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register", new { email = $"host-{Guid.NewGuid():N}@queasy.test", password = "short" }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
