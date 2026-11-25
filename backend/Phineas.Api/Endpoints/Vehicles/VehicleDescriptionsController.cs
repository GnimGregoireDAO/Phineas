using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Phineas.Api.Authorization;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;

namespace Phineas.Api.Endpoints.Vehicles;

/// <summary>Serves the vehicle description in the interface language.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Any)]
[Route("api/v1/vehicles/{vehicleId:guid}/description")]
[Produces("application/json")]
[Tags("Vehicles")]
public sealed class VehicleDescriptionsController : ControllerBase
{
    private readonly IVehicleDescriptionService descriptionService;

    /// <summary>Creates the vehicle descriptions controller.</summary>
    public VehicleDescriptionsController(IVehicleDescriptionService descriptionService)
    {
        this.descriptionService = descriptionService;
    }

    /// <summary>
    /// Gets the description in the requested language (fr, en or es). It is translated once by the AI provider,
    /// cached per vehicle and language, and returned unchanged with status Unavailable when translation is off.
    /// </summary>
    [HttpGet]
    [EndpointName("GetVehicleDescription")]
    [ProducesResponseType(typeof(VehicleDescriptionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VehicleDescriptionResponse>> Get(
        Guid vehicleId,
        [FromQuery] string? language,
        CancellationToken cancellationToken) =>
        Ok(await descriptionService.GetAsync(
            vehicleId,
            language ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
            cancellationToken));
}