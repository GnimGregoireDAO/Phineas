using System.Security.Claims;

namespace Phineas.Api.Authorization;

/// <summary>
/// Reads the authenticated user's local profile from the claims added by
/// <see cref="RoleClaimsTransformation"/>. The Clerk token never carries roles.
/// </summary>
internal static class ClaimsPrincipalExtensions
{
    private const string AppUserIdClaimType = "app_user_id";
    private const string RoleClaimType = "role";

    public static bool TryGetAppUserId(this ClaimsPrincipal principal, out Guid appUserId)
    {
        appUserId = principal.FindFirst(AppUserIdClaimType)?.Value is { } value
            && Guid.TryParse(value, out var parsed)
                ? parsed
                : Guid.Empty;

        return appUserId != Guid.Empty;
    }

    public static IReadOnlyCollection<string> GetRoles(this ClaimsPrincipal principal) =>
        principal.FindAll(RoleClaimType)
            .Select(claim => claim.Value)
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
}
