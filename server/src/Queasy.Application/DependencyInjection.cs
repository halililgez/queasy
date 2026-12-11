using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Queasy.Application.Quizzes;

namespace Queasy.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<QuizInputValidator>(includeInternalTypes: true);
        services.AddScoped<QuizService>();

        return services;
    }
}
