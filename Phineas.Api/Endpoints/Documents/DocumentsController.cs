using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Phineas.Api.Authorization;
using Phineas.Api.Endpoints.Documents.Contracts;
using Phineas.Application.Common.Models;
using Phineas.Application.Documents.DTOs;
using Phineas.Application.Documents.Interfaces;

namespace Phineas.Api.Endpoints.Documents;

/// <summary>Exposes secure document upload, listing, download and deletion.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Any)]
[Route("api/v1/documents")]
[Produces("application/json")]
[Tags("Documents")]
public sealed class DocumentsController : ControllerBase
{
    /// <summary>Largest accepted multipart request: the 10 MB file limit plus form overhead.</summary>
    public const long MaxRequestBytes = 11 * 1024 * 1024;

    private readonly IDocumentService documentService;

    /// <summary>Creates the documents controller.</summary>
    public DocumentsController(IDocumentService documentService)
    {
        this.documentService = documentService;
    }

    /// <summary>Uploads a PDF, JPEG or PNG document attached to a client, vehicle or transaction.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.DirectorOrSalesAdvisor)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    [EndpointName("UploadDocument")]
    [ProducesResponseType(typeof(DocumentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<DocumentResponse>> Upload(
        [FromForm] DocumentUploadForm form,
        CancellationToken cancellationToken)
    {
        var file = form.File!;
        await using var content = file.OpenReadStream();

        var created = await documentService.UploadAsync(
            new UploadDocumentRequest(
                content,
                file.FileName,
                file.ContentType,
                file.Length,
                form.ClientId,
                form.VehicleId,
                form.TransactionId,
                form.IsSensitive),
            cancellationToken);

        return CreatedAtAction(nameof(GetMetadata), new { documentId = created.Id }, created);
    }

    /// <summary>Lists the documents of one client, vehicle or transaction.</summary>
    [HttpGet]
    [EndpointName("ListDocuments")]
    [ProducesResponseType(typeof(PagedResult<DocumentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<DocumentResponse>>> List(
        [FromQuery] DocumentListQuery query,
        CancellationToken cancellationToken)
    {
        var parent = DocumentParent.From(query.ClientId, query.VehicleId, query.TransactionId);

        return Ok(await documentService.ListAsync(
            parent,
            User.GetRoles(),
            new PageRequest(query.Page, query.PageSize),
            cancellationToken));
    }

    /// <summary>Gets the metadata of a document.</summary>
    [HttpGet("{documentId:guid}")]
    [EndpointName("GetDocument")]
    [ProducesResponseType(typeof(DocumentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DocumentResponse>> GetMetadata(
        Guid documentId,
        CancellationToken cancellationToken) =>
        Ok(await documentService.GetAsync(documentId, User.GetRoles(), cancellationToken));

    /// <summary>Downloads the content of a document; every access is written to the audit log first.</summary>
    [HttpGet("{documentId:guid}/content")]
    [EndpointName("DownloadDocument")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetContent(Guid documentId, CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out var actorUserId))
        {
            return InvalidActor();
        }

        var result = await documentService.OpenAsync(documentId, actorUserId, User.GetRoles(), cancellationToken);
        Response.Headers["X-Content-Type-Options"] = "nosniff";

        return File(result.Content, result.ContentType, result.FileName, enableRangeProcessing: false);
    }

    /// <summary>Deletes a document; the audit trail is kept.</summary>
    [HttpDelete("{documentId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.DirectorOrSalesAdvisor)]
    [EndpointName("DeleteDocument")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid documentId, CancellationToken cancellationToken)
    {
        if (!User.TryGetAppUserId(out var actorUserId))
        {
            return InvalidActor();
        }

        await documentService.DeleteAsync(documentId, actorUserId, cancellationToken);

        return NoContent();
    }

    private ObjectResult InvalidActor() =>
        Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Invalid authentication token",
            detail: "The token does not contain a valid local user identifier.");
}