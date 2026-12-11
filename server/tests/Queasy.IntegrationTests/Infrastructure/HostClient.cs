using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication.BearerToken;

namespace Queasy.IntegrationTests.Infrastructure;

/// <summary>A registered, logged-in host: an HTTP client that sends the bearer token, and the token itself.</summary>
internal sealed record HostSession(HttpClient Http, string AccessToken) : IDisposable
{
    public void Dispose() => Http.Dispose();
}

internal static class HostClient
{
    public const string Password = "Correct-Horse-9";

    public static async Task<HttpClient> CreateAsync(QueasyApiFactory factory) =>
        (await CreateSessionAsync(factory)).Http;

    /// <summary>Registers a fresh host account and logs it in.</summary>
    public static async Task<HostSession> CreateSessionAsync(QueasyApiFactory factory)
    {
        var client = factory.CreateApiClient();
        var email = $"host-{Guid.NewGuid():N}@queasy.test";
        var ct = TestContext.Current.CancellationToken;

        var register = await client.PostAsJsonAsync("/api/auth/register", new { email, password = Password }, ct);
        register.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password }, ct);
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<AccessTokenResponse>(ct))!.AccessToken;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return new HostSession(client, token);
    }
}
