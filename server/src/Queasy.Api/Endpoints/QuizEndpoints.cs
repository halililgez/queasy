using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Queasy.Api.Http;
using Queasy.Application.Quizzes;

namespace Queasy.Api.Endpoints;

internal static class QuizEndpoints
{
    public static IEndpointRouteBuilder MapQuizEndpoints(this IEndpointRouteBuilder app)
    {
        var quizzes = app.MapGroup("/api/quizzes")
            .WithTags("Quizzes")
            .RequireAuthorization();

        quizzes.MapGet("/", ListAsync).WithName("ListQuizzes");
        quizzes.MapGet("/{id:guid}", GetAsync).WithName("GetQuiz");
        quizzes.MapPost("/", CreateAsync).WithName("CreateQuiz").Validate<QuizInput>();
        quizzes.MapPut("/{id:guid}", UpdateAsync).WithName("UpdateQuiz").Validate<QuizInput>();
        quizzes.MapDelete("/{id:guid}", DeleteAsync).WithName("DeleteQuiz");

        return app;
    }

    private static async Task<Ok<IReadOnlyList<QuizSummary>>> ListAsync(
        ClaimsPrincipal user, QuizService service, CancellationToken cancellationToken) =>
        TypedResults.Ok(await service.ListAsync(user.GetHostId(), cancellationToken));

    private static async Task<Results<Ok<QuizDetails>, ProblemHttpResult>> GetAsync(
        Guid id, ClaimsPrincipal user, QuizService service, CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(user.GetHostId(), id, cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(result.Value)
            : ErrorResults.Problem(result.Error, StatusCodes.Status404NotFound);
    }

    private static async Task<CreatedAtRoute<QuizDetails>> CreateAsync(
        QuizInput input, ClaimsPrincipal user, QuizService service, CancellationToken cancellationToken)
    {
        var quiz = await service.CreateAsync(user.GetHostId(), input, cancellationToken);

        return TypedResults.CreatedAtRoute(quiz, "GetQuiz", new { id = quiz.Id });
    }

    private static async Task<Results<Ok<QuizDetails>, ProblemHttpResult>> UpdateAsync(
        Guid id, QuizInput input, ClaimsPrincipal user, QuizService service, CancellationToken cancellationToken)
    {
        var result = await service.UpdateAsync(user.GetHostId(), id, input, cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(result.Value)
            : ErrorResults.Problem(result.Error, StatusCodes.Status404NotFound);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        Guid id, ClaimsPrincipal user, QuizService service, CancellationToken cancellationToken)
    {
        var result = await service.DeleteAsync(user.GetHostId(), id, cancellationToken);

        return result.IsSuccess
            ? TypedResults.NoContent()
            : ErrorResults.Problem(result.Error, StatusCodes.Status404NotFound);
    }
}
