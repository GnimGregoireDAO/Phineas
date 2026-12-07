using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Phineas.Api.Authorization;
using Phineas.Api.Endpoints.Assistant.Contracts;
using Phineas.Application.Assistant.DTOs;
using Phineas.Application.Assistant.Interfaces;

namespace Phineas.Api.Endpoints.Assistant;

/// <summary>Provides authenticated, audited vehicle-inventory assistant searches.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Any)]
[Route("api/v1/assistant")]
[Produces("application/json")]
[Tags("Assistant")]
public sealed class AssistantSearchController(IAssistantSearchService assistantSearchService) : ControllerBase
{
    /// <summary>Rate limit policy for assistant searches.</summary>
    public const string RateLimitPolicy = "assistant-search";

    /// <summary>Interprets a natural-language request and searches authorized vehicle fields.</summary>
    [HttpPost("search")]
    [EnableRateLimiting(RateLimitPolicy)]
    [ProducesResponseType(typeof(AssistantSearchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<AssistantSearchResponse>> Search(
        AssistantSearchHttpRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out var actorUserId))
        {
            return Unauthorized();
        }

        return Ok(await assistantSearchService.SearchAsync(
            actorUserId,
            User.GetRoles(),
            new AssistantSearchRequest(
                request.Question ?? string.Empty,
                request.Page,
                request.PageSize,
                request.SortBy,
                request.Descending),
            cancellationToken));
    }

    /// <summary>Returns paginated assistant audit metadata to Directors.</summary>
    [HttpGet("audit")]
    [Authorize(Policy = AuthorizationPolicies.DirectorOnly)]
    [ProducesResponseType(typeof(AssistantAuditPage), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AssistantAuditPage>> GetAudit(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default) =>
        Ok(await assistantSearchService.GetAuditPageAsync(page, pageSize, cancellationToken));
}
