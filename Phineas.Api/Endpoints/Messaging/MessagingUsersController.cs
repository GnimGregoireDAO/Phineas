using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Phineas.Api.Authorization;
using Phineas.Application.Common.Models;
using Phineas.Application.Messaging;

namespace Phineas.Api.Endpoints.Messaging;

/// <summary>
/// Provides access to eligible messaging recipients.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Any)]
[Route("api/v1/messaging/users")]
[Produces("application/json")]
[Tags("Messaging")]
public sealed class MessagingUsersController(
    IConversationService conversationService)
    : ControllerBase
{
    /// <summary>
    /// Lists eligible users available for direct messaging.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(
        typeof(PagedResult<MessagingUserResponse>), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    public async Task<ActionResult<PagedResult<MessagingUserResponse>>>
        ListUsers(
            CancellationToken cancellationToken,
            [FromQuery] string? search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
    {
        if (User.Identity?.IsAuthenticated != true ||
            string.IsNullOrWhiteSpace(
                User.FindFirst("sub")?.Value) ||
            !User.TryGetAppUserId(out var userId))
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid authentication token",
                detail: "The token does not contain a valid local user identifier.");
        }

        var (items, totalCount) =
            await conversationService.ListEligibleUsersAsync(
                userId,
                search,
                page,
                pageSize,
                cancellationToken);

        return Ok(
            new PagedResult<MessagingUserResponse>(
                items,
                page,
                pageSize,
                totalCount));
    }
}
