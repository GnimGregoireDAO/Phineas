using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Phineas.Api.Authorization;
using Phineas.Application.Dashboard.DTOs;
using Phineas.Application.Dashboard.Interfaces;

namespace Phineas.Api.Endpoints.Dashboard;

/// <summary>Exposes the role-aware dashboard summary.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Any)]
[Route("api/v1/dashboard")]
[Produces("application/json")]
[Tags("Dashboard")]
public sealed class DashboardController(IDashboardService dashboardService) : ControllerBase
{
    /// <summary>Gets vehicle totals by status and the latest status changes visible to the caller.</summary>
    [HttpGet]
    [EndpointName("GetDashboardSummary")]
    [ProducesResponseType(typeof(DashboardSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<DashboardSummaryResponse>> GetSummary(CancellationToken cancellationToken)
    {
        var roles = User.FindAll("role").Select(claim => claim.Value).ToArray();
        var summary = await dashboardService.GetSummaryAsync(roles, cancellationToken);

        return Ok(summary);
    }
}
