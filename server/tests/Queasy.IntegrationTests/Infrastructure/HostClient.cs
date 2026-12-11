using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication.BearerToken;

namespace Queasy.IntegrationTests.Infrastructure;

internal static class HostClient
{
    public const string Password = "Correct-Horse-9";

    /// <summary>Registers a fresh host account and returns a client that sends its bearer token.</summary>
    public static async Task<HttpClient> CreateAsync(QueasyApiFactory factory)
    {
        var client = factory.CreateClient();
        var email = $"host-{Guid.NewGuid():N}@queasy.test";
        var ct = TestContext.Current.CancellationToken;

        var register = await client.PostAsJsonAsync("/api/auth/register", new { email, password = Password }, ct);
        register.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password }, ct);
        login.EnsureSuccessStatusCode();
        var token = await login.Content.ReadFromJsonAsync<AccessTokenResponse>(ct);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        return client;
    }
}
