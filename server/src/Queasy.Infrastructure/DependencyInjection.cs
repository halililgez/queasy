using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Queasy.Application.Games;
using Queasy.Application.Quizzes;
using Queasy.Infrastructure.Games;
using Queasy.Infrastructure.Persistence;

namespace Queasy.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Queasy";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // A factory for long-lived consumers (game rooms), plus the usual scoped context for requests.
        // The connection string is read when a context is first built, not at registration,
        // so hosts and tests can supply it through any configuration source.
        services.AddDbContextFactory<QueasyDbContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

            options.UseNpgsql(connectionString);
        });

        services.TryAddScoped(provider =>
            provider.GetRequiredService<IDbContextFactory<QueasyDbContext>>().CreateDbContext());

        services.AddScoped<IQuizRepository, QuizRepository>();
        services.AddSingleton<IGameStore, InMemoryGameStore>();
        services.AddHostedService<ExpiredRoomCleanup>();
        services.AddSingleton<IGameHistory, GameHistory>();

        return services;
    }
}
