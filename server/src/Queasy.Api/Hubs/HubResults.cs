using Microsoft.AspNetCore.SignalR;
using Queasy.Domain.Common;

namespace Queasy.Api.Hubs;

internal static class HubResults
{
    /// <summary>
    /// Turns an expected failure into a HubException whose message is the error code,
    /// which SignalR passes on to the caller for the client to translate.
    /// </summary>
    public static T OrThrow<T>(this Result<T> result) =>
        result.IsSuccess ? result.Value : throw new HubException(result.Error.Code);

    public static void OrThrow(this Result result)
    {
        if (result.IsFailure)
        {
            throw new HubException(result.Error.Code);
        }
    }
}
