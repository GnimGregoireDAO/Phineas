using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Phineas.Api.Authorization;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;

namespace Phineas.Api.Endpoints.Vehicles;

/// <summary>
/// Exposes the physical location of a vehicle (space) separately from its status
/// (process), plus the site reference data.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Any)]
[Route("api/v1")]
[Produces("application/json")]
[Tags("Vehicles")]
public sealed class VehicleLocationController : ControllerBase
{
    private readonly IVehicleLocationService locationService;
    private readonly ISiteService siteService;

    /// <summary>Creates the vehicle location controller.</summary>
    public VehicleLocationController(
        IVehicleLocationService locationService,
        ISiteService siteService)
    {
        this.locationService = locationService;
        this.siteService = siteService;
    }

    /// <summary>Parks a vehicle: writes the move in history and rejects an occupied spot.</summary>
    [HttpPut("vehicles/{vehicleId:guid}/location")]
    [EndpointName("UpdateVehicleLocation")]
    [ProducesResponseType(typeof(VehicleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VehicleResponse>> ChangeLocation(
        Guid vehicleId,
        UpdateVehicleLocationRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out var actorUserId))
        {
            return InvalidToken();
        }

        var updated = await locationService.ChangeLocationAsync(
            vehicleId,
            request,
            actorUserId,
            cancellationToken);

        return Ok(updated);
    }

    /// <summary>Gets the recorded moves of a vehicle, newest first.</summary>
    [HttpGet("vehicles/{vehicleId:guid}/location-history")]
    [EndpointName("GetVehicleLocationHistory")]
    [ProducesResponseType(typeof(PagedResult<VehicleLocationHistoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<VehicleLocationHistoryResponse>>> GetHistory(
        Guid vehicleId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var history = await locationService.GetHistoryAsync(
            vehicleId,
            new PageRequest(page, pageSize),
            cancellationToken);

        return Ok(history);
    }

    /// <summary>Lists the dealerships, for the site picker.</summary>
    [HttpGet("sites")]
    [EndpointName("ListSites")]
    [ProducesResponseType(typeof(IReadOnlyList<SiteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<SiteResponse>>> GetSites(
        CancellationToken cancellationToken = default)
    {
        var sites = await siteService.GetAsync(cancellationToken);

        return Ok(sites);
    }

    private static UnauthorizedObjectResult InvalidToken() =>
        new(new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Invalid authentication token",
            Detail = "The token does not contain a valid local user identifier."
        });
}
