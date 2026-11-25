using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Phineas.Api.Authorization;
using Phineas.Api.Endpoints.Vehicles.Contracts;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;

namespace Phineas.Api.Endpoints.Vehicles;

/// <summary>Exposes the vehicle inventory endpoints.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Any)]
[Route("api/v1/vehicles")]
[Produces("application/json")]
[Tags("Vehicles")]
public sealed class VehiclesController : ControllerBase
{
    private readonly IVehicleService vehicleService;

    /// <summary>Creates the vehicles controller.</summary>
    public VehiclesController(IVehicleService vehicleService)
    {
        this.vehicleService = vehicleService;
    }

    /// <summary>Searches and lists vehicles.</summary>
    [HttpGet]
    [EndpointName("SearchVehicles")]
    [ProducesResponseType(typeof(PagedResult<VehicleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<VehicleResponse>>> Search(
        [FromQuery] VehicleSearchQuery query,
        CancellationToken cancellationToken)
    {
        var result = await vehicleService.SearchAsync(ToCriteria(query), cancellationToken);

        return Ok(result);
    }

    /// <summary>Finds a vehicle by its QR code.</summary>
    [HttpGet("by-qr/{qrCode}")]
    [EndpointName("GetVehicleByQrCode")]
    [ProducesResponseType(typeof(VehicleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VehicleResponse>> GetByQrCode(
        string qrCode,
        CancellationToken cancellationToken)
    {
        var vehicle = await vehicleService.GetByQrCodeAsync(qrCode, cancellationToken);

        return Ok(vehicle);
    }

    /// <summary>Gets a vehicle by identifier.</summary>
    [HttpGet("{vehicleId:guid}")]
    [EndpointName("GetVehicle")]
    [ProducesResponseType(typeof(VehicleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VehicleResponse>> GetVehicle(
        Guid vehicleId,
        CancellationToken cancellationToken)
    {
        var vehicle = await vehicleService.GetAsync(vehicleId, cancellationToken);

        return Ok(vehicle);
    }

    /// <summary>Creates a vehicle.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.DirectorOrSalesAdvisor)]
    [EndpointName("CreateVehicle")]
    [ProducesResponseType(typeof(VehicleResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VehicleResponse>> Create(
        VehicleInputRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out var createActor))
        {
            return InvalidToken();
        }

        var created = await vehicleService.CreateAsync(
            ToApplication(request),
            createActor,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetVehicle),
            new { vehicleId = created.Id },
            created);
    }

    /// <summary>Updates a vehicle.</summary>
    [HttpPut("{vehicleId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.DirectorOrSalesAdvisor)]
    [EndpointName("UpdateVehicle")]
    [ProducesResponseType(typeof(VehicleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VehicleResponse>> Update(
        Guid vehicleId,
        VehicleInputRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out var updateActor))
        {
            return InvalidToken();
        }

        var updated = await vehicleService.UpdateAsync(
            vehicleId,
            ToApplication(request),
            updateActor,
            cancellationToken);

        return Ok(updated);
    }

    /// <summary>Deletes a vehicle that has no dependent records.</summary>
    [HttpDelete("{vehicleId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.DirectorOnly)]
    [EndpointName("DeleteVehicle")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        Guid vehicleId,
        CancellationToken cancellationToken)
    {
        await vehicleService.DeleteAsync(vehicleId, cancellationToken);

        return NoContent();
    }

    private static UnauthorizedObjectResult InvalidToken() =>
        new(new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Invalid authentication token",
            Detail = "The token does not contain a valid local user identifier."
        });

    private static VehicleSearchCriteria ToCriteria(VehicleSearchQuery query) =>
        new(
            query.Search,
            query.Status,
            query.SortBy,
            query.Descending,
            new PageRequest(query.Page, query.PageSize),
            query.DefectCategory,
            query.DefectSeverity,
            query.SiteId,
            query.Zone);

    private static SaveVehicleRequest ToApplication(VehicleInputRequest request) =>
        new(
            request.Make ?? string.Empty,
            request.Model ?? string.Empty,
            request.Year,
            request.Mileage,
            request.Vin,
            request.Color,
            request.Description);
}
