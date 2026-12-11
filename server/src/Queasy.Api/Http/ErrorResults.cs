using Microsoft.AspNetCore.Http.HttpResults;
using Queasy.Domain.Common;

namespace Queasy.Api.Http;

internal static class ErrorResults
{
    /// <summary>A ProblemDetails response carrying the domain error's code for the client to translate.</summary>
    public static ProblemHttpResult Problem(DomainError error, int statusCode) =>
        TypedResults.Problem(
            statusCode: statusCode,
            detail: error.Message,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
}
