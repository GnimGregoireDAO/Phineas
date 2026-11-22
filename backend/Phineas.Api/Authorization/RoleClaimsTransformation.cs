using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Phineas.Application.Users.Interfaces;

namespace Phineas.Api.Authorization;

internal sealed class RoleClaimsTransformation(IAppUserRepository userRepository)
    : IClaimsTransformation
{
    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        var sub = principal.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(sub))
        {
            return principal;
        }

        if (principal.HasClaim(match: claim => claim.Type == "role"))
        {
            return principal;
        }

        var user = await userRepository.GetByClerkUserIdAsync(sub, CancellationToken.None);
        if (user is null)
        {
            return principal;
        }

        var identity = new ClaimsIdentity(authenticationType: "PhineasRoles", nameType: null, roleType: "role");
        foreach (var role in user.Roles)
        {
            identity.AddClaim(new Claim(type: "role", value: role.Name));
        }
        principal.AddIdentity(identity);

        return principal;
    }
}