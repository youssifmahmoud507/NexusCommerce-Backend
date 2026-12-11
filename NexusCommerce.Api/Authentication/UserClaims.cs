using System.Security.Claims;
using Azure;

namespace NexusCommerce.Api.Authentication;

/// <summary>
/// Reads the user id and roles from claims. A principal counts as authenticated only when it has a
/// canonical, non-empty Guid in claim "sub" (or NameIdentifier). Garbled ids mean "unauthenticated".
/// </summary>
public static class UserClaims
{
    public static bool TryGetUserId(ClaimsPrincipal? principal, out Guid userId)
    {
        userId = Guid.Empty;

        if (principal?.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        var raw = principal.FindFirst("sub")?.Value ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return Guid.TryParseExact(raw, "D", out userId) && userId != Guid.Empty;
    }

    public static IReadOnlyList<string> GetRoles(ClaimsPrincipal principal) =>
        [.. principal.Claims
            .Where(c => c.Type == ClaimTypes.Role || c.Type == "role")
            .Select(c => c.Value)
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Distinct(StringComparer.Ordinal)];
}


