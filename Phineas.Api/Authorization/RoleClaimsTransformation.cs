using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Phineas.Application.Users.Interfaces;

namespace Phineas.Api.Authorization;

internal sealed class RoleClaimsTransformation(IAppUserRepository userRepository)
    : IClaimsTransformation
{
    private const string RolesAuthenticationType = "PhineasRoles";
    private const string RoleClaimType = "role";
    private const string AppUserIdClaimType = "app_user_id";

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        var sub = principal.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(sub)
            || principal.Identities.Any(identity => identity.AuthenticationType == RolesAuthenticationType))
        {
            return principal;
        }

        // A role claim inside the token is never trusted: only the database authorizes.
        var sanitized = new ClaimsPrincipal(principal.Identities.Select(identity => new ClaimsIdentity(
            identity.Claims.Where(claim =>
              claim.Type != RoleClaimType &&
              claim.Type != AppUserIdClaimType),
            identity.AuthenticationType,
            identity.NameClaimType,
            identity.RoleClaimType)));

        var user = await userRepository.GetByClerkUserIdAsync(sub, CancellationToken.None);
        if (user is null || !user.IsActive)
        {
            return sanitized;
        }

        var rolesIdentity = new ClaimsIdentity(RolesAuthenticationType, nameType: null, roleType: RoleClaimType);
        rolesIdentity.AddClaim(new Claim(AppUserIdClaimType, user.Id.ToString()));
        foreach (var role in user.Roles)
        {
            rolesIdentity.AddClaim(new Claim(RoleClaimType, role.Name));
        }
        sanitized.AddIdentity(rolesIdentity);

        return sanitized;
    }
}
