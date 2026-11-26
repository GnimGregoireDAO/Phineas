using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Phineas.Api.Authorization;
using Phineas.Api.Endpoints.Vehicles.Contracts;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;

namespace Phineas.Api.Endpoints.Vehicles;

/// <summary>Exposes the vehicle status workflow endpoints.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Any)]
[Route("api/v1/vehicles")]
[Produces("application/json")]
[Tags("Vehicles")]
public sealed class VehicleStatusController : ControllerBase
{
    private readonly IVehicleStatusService vehicleStatusService;

    /// <summary>Creates the vehicle status controller.</summary>
    public VehicleStatusController(IVehicleStatusService vehicleStatusService)
    {
        this.vehicleStatusService = vehicleStatusService;
    }

    /// <summary>Records an authorized vehicle status change and its audit entry.</summary>
    [HttpPost("{vehicleId:guid}/status")]
    [EndpointName("ChangeVehicleStatus")]
    [ProducesResponseType(typeof(VehicleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VehicleResponse>> ChangeStatus(
        Guid vehicleId,
        ChangeVehicleStatusHttpRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out var actorUserId))
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid authentication token",
                detail: "The token does not contain a valid local user identifier.");
        }

        var updated = await vehicleStatusService.ChangeStatusAsync(
            vehicleId,
            new ChangeVehicleStatusRequest(request.Status, request.Note),
            actorUserId,
            User.GetRoles(),
            cancellationToken);

        return Ok(updated);
    }

    /// <summary>Gets the paginated status history of a vehicle.</summary>
    [HttpGet("{vehicleId:guid}/status-history")]
    [EndpointName("GetVehicleStatusHistory")]
    [ProducesResponseType(typeof(PagedResult<VehicleStatusHistoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<VehicleStatusHistoryResponse>>> GetStatusHistory(
        Guid vehicleId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var history = await vehicleStatusService.GetHistoryAsync(
            vehicleId,
            new PageRequest(page, pageSize),
            cancellationToken);

        return Ok(history);
    }
}
