using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Phineas.Api.Authorization;
using Phineas.Api.Endpoints.Listings.Contracts;
using Phineas.Application.Listings.DTOs;
using Phineas.Application.Listings.Interfaces;

namespace Phineas.Api.Endpoints.Listings;

/// <summary>Generates AI listing drafts that staff must review before saving.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.DirectorOrSalesAdvisor)]
[Route("api/v1/listings")]
[Produces("application/json")]
[Tags("Listings")]
public sealed class ListingsController : ControllerBase
{
    /// <summary>Rate limiting policy applied to listing generation (5 requests per minute per user).</summary>
    public const string RateLimitPolicy = "listings";

    private readonly IListingService listingService;

    /// <summary>Creates the listings controller.</summary>
    public ListingsController(IListingService listingService)
    {
        this.listingService = listingService;
    }

    /// <summary>Generates a listing draft for a vehicle; nothing is saved or published.</summary>
    [HttpPost("generate")]
    [EnableRateLimiting(RateLimitPolicy)]
    [EndpointName("GenerateListing")]
    [ProducesResponseType(typeof(ListingDraftResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ListingDraftResponse>> Generate(
        GenerateListingInputRequest request,
        CancellationToken cancellationToken) =>
        Ok(await listingService.GenerateAsync(
            new GenerateListingRequest(request.VehicleId ?? Guid.Empty, request.Tone, request.Language),
            cancellationToken));
}