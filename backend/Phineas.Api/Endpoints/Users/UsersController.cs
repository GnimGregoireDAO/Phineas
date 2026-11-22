using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Phineas.Api.Authorization;
using Phineas.Application.Users.DTOs;
using Phineas.Application.Users.Interfaces;

namespace Phineas.Api.Endpoints.Users;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.DirectorOnly)]
[Route("api/v1/users")]
[Produces("application/json")]
[Tags("Users")]

public sealed class UsersController : ControllerBase
{
    private readonly IAppUserService userService;

    /// <summary>Creates the users controller.</summary>
    public UsersController(
        IAppUserService userService
        )
    {
        this.userService = userService;
    }

    [HttpGet]
    [EndpointName("ListUsers")]
    [ProducesResponseType(typeof(IReadOnlyList<AppUserResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AppUserResponse>>> ListUsers(CancellationToken cancellationToken) =>
        Ok(await userService.ListUsersAsync(cancellationToken));

    [HttpPut("{userId:guid}/role")]
    [EndpointName("AssignRole")]
    [ProducesResponseType(typeof(AppUserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppUserResponse>> AssignRole(
        Guid userId, AssignRoleRequest request, CancellationToken cancellationToken
        )
    {
        if (!TryGetClerkUserId(User, out var actingClerkUser))
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid authentication token",
                detail: "The token does not contain a valid Clerk user identifier.");
        }
        var user = await userService.AssignRoleAsync(userId, request.RoleName, actingClerkUser, cancellationToken);

        return Ok(user);
    }

    private static bool TryGetClerkUserId(ClaimsPrincipal principal, out string clerkUserId)
    {
        clerkUserId = principal.FindFirst("sub")?.Value ?? string.Empty;
        return !string.IsNullOrWhiteSpace(clerkUserId);
    }


}