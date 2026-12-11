using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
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

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Queasy", _postgres.GetConnectionString());
        builder.UseSetting("Database:MigrateOnStartup", "true");
    }
}
