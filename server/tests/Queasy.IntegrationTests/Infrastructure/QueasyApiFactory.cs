using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Queasy.IntegrationTests.Infrastructure;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(QueasyApiFactory))]

namespace Queasy.IntegrationTests.Infrastructure;

/// <summary>
/// One API host and one real PostgreSQL container shared by every test in the assembly.
/// Tests stay independent by each registering their own host account.
/// </summary>
public sealed class QueasyApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18-alpine").Build();

    /// <summary>
    /// The server's clock. Game tests move it forward instead of waiting for real deadlines.
    /// Each reading advances it by a millisecond so timestamps taken in a row still differ.
    /// </summary>
    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow) { AutoAdvanceAmount = TimeSpan.FromMilliseconds(1) };

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        // Build the host once, up front, instead of racing to build it from parallel tests.
        _ = Server;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    /// <summary>
    /// An HTTP client for the test server. Used instead of <c>CreateClient()</c>, which records each
    /// client in a list that is not thread-safe and breaks when parallel tests create clients at once.
    /// The caller disposes the client.
    /// </summary>
    public HttpClient CreateApiClient() => Server.CreateClient();

    /// <summary>A SignalR connection to <paramref name="hubPath"/> over a real WebSocket on the test server.</summary>
    public HubConnection CreateHubConnection(string hubPath, string? accessToken = null) =>
        new HubConnectionBuilder()
            .WithUrl(new Uri(Server.BaseAddress, hubPath), options =>
            {
                options.Transports = HttpTransportType.WebSockets;
                options.SkipNegotiation = true;
                options.HttpMessageHandlerFactory = _ => Server.CreateHandler();

                // Sends the token the way browsers must: WebSocket requests cannot carry headers.
                options.WebSocketFactory = (context, cancellationToken) =>
                {
                    var uri = accessToken is null
                        ? context.Uri
                        : new UriBuilder(context.Uri) { Query = $"access_token={Uri.EscapeDataString(accessToken)}" }.Uri;

                    return new ValueTask<System.Net.WebSockets.WebSocket>(
                        Server.CreateWebSocketClient().ConnectAsync(uri, cancellationToken));
                };
            })
            .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Queasy", _postgres.GetConnectionString());
        builder.UseSetting("Database:MigrateOnStartup", "true");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }
}
