using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Phineas.Api.Authorization;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;

namespace Phineas.Api.Endpoints.Vehicles;

/// <summary>
/// Read-only reference data for the cascading make → model dropdowns, plus the
/// management endpoints used to fix duplicates after the fact.
/// </summary>
[ApiController]
[Route("api/v1/reference")]
[Produces("application/json")]
[Tags("Reference")]
public sealed class VehicleReferenceController : ControllerBase
{
    private readonly IVehicleReferenceService referenceService;

    /// <summary>Creates the vehicle reference controller.</summary>
    public VehicleReferenceController(IVehicleReferenceService referenceService)
    {
        this.referenceService = referenceService;
    }

    /// <summary>Lists the makes, optionally including the merged-away ones.</summary>
    [HttpGet("makes")]
    [Authorize(Policy = AuthorizationPolicies.Any)]
    [EndpointName("ListVehicleMakes")]
    [ProducesResponseType(typeof(PagedResult<VehicleMakeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<VehicleMakeResponse>>> GetMakes(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var result = await referenceService.GetMakesAsync(
            new PageRequest(page, pageSize),
            includeInactive,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>Lists the models of one make (or every model).</summary>
    [HttpGet("models")]
    [Authorize(Policy = AuthorizationPolicies.Any)]
    [EndpointName("ListVehicleModels")]
    [ProducesResponseType(typeof(IReadOnlyList<VehicleModelResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<VehicleModelResponse>>> GetModels(
        [FromQuery] Guid? makeId,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var models = await referenceService.GetModelsAsync(
            makeId,
            includeInactive,
            cancellationToken);

        return Ok(models);
    }

    /// <summary>Registers a make by hand.</summary>
    [HttpPost("makes")]
    [Authorize(Policy = AuthorizationPolicies.DirectorOrSalesAdvisor)]
    [EndpointName("CreateVehicleMake")]
    [ProducesResponseType(typeof(VehicleMakeResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VehicleMakeResponse>> CreateMake(
        CreateVehicleMakeRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out var actorUserId))
        {
            return InvalidToken();
        }

        var created = await referenceService.CreateMakeAsync(
            request,
            actorUserId,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetMakes),
            null,
            created);
    }

    /// <summary>Registers a model under an existing make.</summary>
    [HttpPost("models")]
    [Authorize(Policy = AuthorizationPolicies.DirectorOrSalesAdvisor)]
    [EndpointName("CreateVehicleModel")]
    [ProducesResponseType(typeof(VehicleModelResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VehicleModelResponse>> CreateModel(
        CreateVehicleModelRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out var actorUserId))
        {
            return InvalidToken();
        }

        var created = await referenceService.CreateModelAsync(
            request,
            actorUserId,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetModels),
            null,
            created);
    }

    /// <summary>Merges a duplicate entry into the surviving one.</summary>
    [HttpPost("merge")]
    [Authorize(Policy = AuthorizationPolicies.DirectorOrSalesAdvisor)]
    [EndpointName("MergeVehicleReference")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Merge(
        MergeVehicleReferenceRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out _))
        {
            return InvalidToken();
        }

        await referenceService.MergeAsync(request, cancellationToken);

        return NoContent();
    }

    private static UnauthorizedObjectResult InvalidToken() =>
        new(new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Invalid authentication token",
            Detail = "The token does not contain a valid local user identifier."
        });
}
