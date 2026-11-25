using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Phineas.Api.Authorization;
using Phineas.Api.Endpoints.Vehicles.Contracts;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Enums;

namespace Phineas.Api.Endpoints.Vehicles;

/// <summary>
/// Exposes the vehicle defect workflow: report, update, resolve and filter by
/// category or severity. Defects are never deleted — resolving keeps them dated.
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Any)]
[Route("api/v1/vehicles/{vehicleId:guid}/defects")]
[Produces("application/json")]
[Tags("Vehicles")]
public sealed class VehicleDefectsController : ControllerBase
{
    private readonly IVehicleDefectService vehicleDefectService;

    /// <summary>Creates the vehicle defects controller.</summary>
    public VehicleDefectsController(IVehicleDefectService vehicleDefectService)
    {
        this.vehicleDefectService = vehicleDefectService;
    }

    /// <summary>Lists the defects of a vehicle, filterable by category and severity.</summary>
    [HttpGet]
    [EndpointName("SearchVehicleDefects")]
    [ProducesResponseType(typeof(PagedResult<VehicleDefectResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<VehicleDefectResponse>>> Search(
        Guid vehicleId,
        [FromQuery] string? category,
        [FromQuery] string? severity,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        DefectCategory? parsedCategory = null;

        if (!string.IsNullOrWhiteSpace(category))
        {
            if (!Enum.TryParse<DefectCategory>(category, ignoreCase: true, out var categoryValue))
            {
                return InvalidFilter("category");
            }

            parsedCategory = categoryValue;
        }

        DefectSeverity? parsedSeverity = null;

        if (!string.IsNullOrWhiteSpace(severity))
        {
            if (!Enum.TryParse<DefectSeverity>(severity, ignoreCase: true, out var severityValue))
            {
                return InvalidFilter("severity");
            }

            parsedSeverity = severityValue;
        }

        // An absent or unknown status lists everything: the default stays readable
        // rather than rejecting a mistyped value from a filter dropdown.
        var parsedStatus =
            Enum.TryParse<DefectHistoryStatus>(status, ignoreCase: true, out var statusValue)
                ? statusValue
                : DefectHistoryStatus.All;

        var result = await vehicleDefectService.GetHistoryAsync(
            vehicleId,
            new VehicleDefectFilter(
                vehicleId,
                parsedCategory,
                parsedSeverity,
                parsedStatus,
                new PageRequest(page, pageSize)),
            cancellationToken);

        return Ok(result);
    }

    /// <summary>Reports a defect on a vehicle.</summary>
    [HttpPost]
    [EndpointName("CreateVehicleDefect")]
    [ProducesResponseType(typeof(VehicleDefectResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VehicleDefectResponse>> Create(
        Guid vehicleId,
        VehicleDefectHttpRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out var actorUserId))
        {
            return InvalidToken();
        }

        var created = await vehicleDefectService.CreateAsync(
            vehicleId,
            new VehicleDefectInput(request.Category, request.Severity, request.Note),
            actorUserId,
            cancellationToken);

        return CreatedAtAction(
            nameof(Search),
            new { vehicleId },
            created);
    }

    /// <summary>Updates an unresolved defect.</summary>
    [HttpPut("{defectId:guid}")]
    [EndpointName("UpdateVehicleDefect")]
    [ProducesResponseType(typeof(VehicleDefectResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VehicleDefectResponse>> Update(
        Guid vehicleId,
        Guid defectId,
        VehicleDefectHttpRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out _))
        {
            return InvalidToken();
        }

        var updated = await vehicleDefectService.UpdateAsync(
            vehicleId,
            defectId,
            new VehicleDefectInput(request.Category, request.Severity, request.Note),
            cancellationToken);

        return Ok(updated);
    }

    /// <summary>Resolves a defect, recording who did it and when.</summary>
    [HttpPost("{defectId:guid}/resolve")]
    [EndpointName("ResolveVehicleDefect")]
    [ProducesResponseType(typeof(VehicleDefectResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VehicleDefectResponse>> Resolve(
        Guid vehicleId,
        Guid defectId,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out var actorUserId))
        {
            return InvalidToken();
        }

        var resolved = await vehicleDefectService.ResolveAsync(
            vehicleId,
            defectId,
            actorUserId,
            cancellationToken);

        return Ok(resolved);
    }

    private static UnauthorizedObjectResult InvalidToken() =>
        new(new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Invalid authentication token",
            Detail = "The token does not contain a valid local user identifier."
        });

    private static BadRequestObjectResult InvalidFilter(string parameter) =>
        new(new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid filter",
            Detail = $"The value of '{parameter}' is not a recognized value."
        });
}
