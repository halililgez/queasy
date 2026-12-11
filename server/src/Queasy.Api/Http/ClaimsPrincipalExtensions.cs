using System.Security.Claims;

namespace Queasy.Api.Http;

internal static class ClaimsPrincipalExtensions
{
    public static Guid GetHostId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The request is not authenticated."));
}
