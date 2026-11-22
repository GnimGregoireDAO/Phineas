using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Phineas.Api.Endpoints.Authentication.Contracts;
using Phineas.Application.Users.DTOs;
using Phineas.Application.Users.Interfaces;

namespace Phineas.Api.Endpoints.Authentication;

/// <summary>Exposes authenticated profile synchronization endpoints for Clerk users.</summary>
[ApiController]
[Authorize]
[Route("api/v1/auth")]
[Produces("application/json")]
[Tags("Authentication")]
public sealed class 
    AuthController : ControllerBase
{
    private readonly IAppUserService userService;
    private readonly IDevelopmentDataSeeder developmentDataSeeder;

    /// <summary>Creates the authentication controller.</summary>
    public AuthController(
        IAppUserService userService,
        IDevelopmentDataSeeder developmentDataSeeder)
    {
        this.userService = userService;
        this.developmentDataSeeder = developmentDataSeeder;
    }

    /// <summary>Gets the local profile associated with the authenticated Clerk session.</summary>
    [HttpGet("me")]
    [EndpointName("GetCurrentUser")]
    [ProducesResponseType(typeof(AppUserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppUserResponse>> GetCurrentUser(CancellationToken cancellationToken)
    {
        if (!TryGetClerkUserId(User, out var clerkUserId))
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid authentication token",
                detail: "The token does not contain a valid Clerk user identifier.");
        }

        var user = await userService.GetCurrentUserAsync(clerkUserId, cancellationToken);

        return user is null ? NotFound() : Ok(user);
    }

    /// <summary>Creates or synchronizes the local profile from verified Clerk claims.</summary>
    [HttpPut("me")]
    [EndpointName("SynchronizeCurrentUser")]
    [ProducesResponseType(typeof(AppUserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(AppUserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AppUserResponse>> SynchronizeCurrentUser(
        [FromBody] SynchronizeProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetClerkUserId(User, out var clerkUserId)
            || !TryGetEmail(User, out var email))
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid authentication token",
                detail: "The token must contain the Clerk subject and email claims.");
        }

        var result = await userService.SynchronizeCurrentUserAsync(
            new SyncCurrentUserRequest
            {
                ClerkUserId = clerkUserId,
                Email = email,
                DisplayName = User.FindFirst("name")?.Value,
                AccountType = request.AccountType
            },
            cancellationToken);

        await developmentDataSeeder.SeedAsync(result.User.Id, cancellationToken);

        return result.WasCreated
            ? CreatedAtAction(nameof(GetCurrentUser), result.User)
            : Ok(result.User);
    }

    private static bool TryGetClerkUserId(ClaimsPrincipal principal, out string clerkUserId)
    {
        clerkUserId = principal.FindFirst("sub")?.Value ?? string.Empty;
        return !string.IsNullOrWhiteSpace(clerkUserId);
    }

    private static bool TryGetEmail(ClaimsPrincipal principal, out string email)
    {
        email = principal.FindFirst("email")?.Value ?? string.Empty;
        return !string.IsNullOrWhiteSpace(email);
    }
}
