using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Queasy.Application.Quizzes;
using Queasy.Infrastructure.Persistence;

namespace Queasy.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Queasy";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // The connection string is read when the context is first built, not at registration,
        // so hosts and tests can supply it through any configuration source.
        services.AddDbContext<QueasyDbContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

            options.UseNpgsql(connectionString);
        });

        services.AddScoped<IQuizRepository, QuizRepository>();

        return services;
    }
}
