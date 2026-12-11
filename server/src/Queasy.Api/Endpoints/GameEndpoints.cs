using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Queasy.Api.Http;
using Queasy.Application.Games;

namespace Queasy.Api.Endpoints;

internal static class GameEndpoints
{
    public static IEndpointRouteBuilder MapGameEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/games", ListHistoryAsync)
            .WithTags("Games")
            .WithName("ListFinishedGames")
            .WithSummary("The host's finished games, newest first.")
            .RequireAuthorization();

        return app;
    }

    private static async Task<Ok<IReadOnlyList<GameHistoryEntry>>> ListHistoryAsync(
        ClaimsPrincipal user, IGameHistory history, CancellationToken cancellationToken) =>
        TypedResults.Ok(await history.ListAsync(user.GetHostId(), cancellationToken));
}
