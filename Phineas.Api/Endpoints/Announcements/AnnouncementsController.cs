using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Phineas.Api.Authorization;
using Phineas.Api.Endpoints.Announcements.Contracts;
using Phineas.Application.Announcements.DTOs;
using Phineas.Application.Announcements.Interfaces;
using Phineas.Application.Common.Models;

namespace Phineas.Api.Endpoints.Announcements;

/// <summary>Manages announcement drafts and their publication lifecycle.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.DirectorOrSalesAdvisor)]
[Route("api/v1/announcements")]
[Produces("application/json")]
[Tags("Announcements")]
public sealed class AnnouncementsController : ControllerBase
{
    private readonly IAnnouncementService announcementService;

    /// <summary>Creates the announcements controller.</summary>
    public AnnouncementsController(IAnnouncementService announcementService)
    {
        this.announcementService = announcementService;
    }

    /// <summary>Creates an announcement draft.</summary>
    [HttpPost]
    [EndpointName("CreateAnnouncement")]
    [ProducesResponseType(typeof(AnnouncementResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AnnouncementResponse>> Create(
        AnnouncementInputRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out var actorUserId))
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid authentication token",
                detail: "The token does not contain a valid local user identifier.");
        }

        var created = await announcementService.CreateDraftAsync(
            new SaveAnnouncementRequest(
                request.VehicleId ?? Guid.Empty,
                request.Title ?? string.Empty,
                request.Description ?? string.Empty),
            actorUserId,
            cancellationToken);

        return CreatedAtAction(nameof(GetAnnouncement), new { announcementId = created.Id }, created);
    }

    /// <summary>Lists announcements, optionally filtered by status or vehicle.</summary>
    [HttpGet]
    [EndpointName("ListAnnouncements")]
    [ProducesResponseType(typeof(PagedResult<AnnouncementResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<AnnouncementResponse>>> List(
        [FromQuery] AnnouncementListQuery query,
        CancellationToken cancellationToken) =>
        Ok(await announcementService.ListAsync(
            new AnnouncementSearchCriteria(query.Status, query.VehicleId, new PageRequest(query.Page, query.PageSize)),
            cancellationToken));

    /// <summary>Gets an announcement.</summary>
    [HttpGet("{announcementId:guid}")]
    [EndpointName("GetAnnouncement")]
    [ProducesResponseType(typeof(AnnouncementResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AnnouncementResponse>> GetAnnouncement(
        Guid announcementId,
        CancellationToken cancellationToken) =>
        Ok(await announcementService.GetAsync(announcementId, cancellationToken));

    /// <summary>Edits a draft; published or archived announcements cannot be edited.</summary>
    [HttpPut("{announcementId:guid}")]
    [EndpointName("UpdateAnnouncement")]
    [ProducesResponseType(typeof(AnnouncementResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AnnouncementResponse>> Update(
        Guid announcementId,
        AnnouncementUpdateInputRequest request,
        CancellationToken cancellationToken) =>
        Ok(await announcementService.UpdateDraftAsync(
            announcementId,
            new UpdateAnnouncementRequest(request.Title ?? string.Empty, request.Description ?? string.Empty),
            cancellationToken));

    /// <summary>Publishes a reviewed draft.</summary>
    [HttpPost("{announcementId:guid}/publish")]
    [EndpointName("PublishAnnouncement")]
    [ProducesResponseType(typeof(AnnouncementResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AnnouncementResponse>> Publish(
        Guid announcementId,
        PublishAnnouncementInputRequest request,
        CancellationToken cancellationToken) =>
        Ok(await announcementService.PublishAsync(
            announcementId,
            new PublishAnnouncementRequest(request.Reviewed),
            cancellationToken));

    /// <summary>Archives a draft or a published announcement.</summary>
    [HttpPost("{announcementId:guid}/archive")]
    [EndpointName("ArchiveAnnouncement")]
    [ProducesResponseType(typeof(AnnouncementResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AnnouncementResponse>> Archive(
        Guid announcementId,
        CancellationToken cancellationToken) =>
        Ok(await announcementService.ArchiveAsync(announcementId, cancellationToken));
}