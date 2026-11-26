using Microsoft.Extensions.Logging;
using Phineas.Application.Clients.Interfaces;
using Phineas.Application.Common.Models;
using Phineas.Application.Documents.DTOs;
using Phineas.Application.Documents.Exceptions;
using Phineas.Application.Documents.Interfaces;
using Phineas.Application.Documents.Options;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;

namespace Phineas.Application.Documents.Services;

public sealed class DocumentService(
    IDocumentRepository repository,
    IDocumentStorage storage,
    IVehicleRepository vehicles,
    IClientRepository clients,
    DocumentStorageOptions options,
    ILogger<DocumentService> logger) : IDocumentService
{
    public const string DownloadAction = "Download";
    public const string DeleteAction = "Delete";

    private const int MaxFileNameLength = 255;
    private const int CopyBufferSize = 81920;

    public async Task<DocumentResponse> UploadAsync(UploadDocumentRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.ClientId is null && request.VehicleId is null && request.TransactionId is null)
        {
            throw new DocumentParentRequiredException();
        }

        if (request.Length <= 0)
        {
            throw new UnsupportedDocumentException();
        }

        if (request.Length > options.MaxFileSizeBytes)
        {
            throw new DocumentTooLargeException();
        }

        if (!options.AllowedContentTypes.Contains(request.ContentType?.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            throw new UnsupportedDocumentException();
        }

        await EnsureParentsExistAsync(request, cancellationToken);

        await using var buffer = await BufferAsync(request.Content, cancellationToken);
        var detected = InspectBuffer(buffer, request.ContentType);
        var contentType = DocumentContentInspector.ContentTypeOf(detected);

        buffer.Position = 0;
        var storageKey = await storage.SaveAsync(buffer, contentType, cancellationToken);

        Document document = detected == DetectedDocumentType.Pdf
            ? new PdfDocument { FileName = SanitizeFileName(request.FileName), StorageKey = storageKey }
            : new ImageDocument { FileName = SanitizeFileName(request.FileName), StorageKey = storageKey };

        document.ContentType = contentType;
        document.SizeBytes = buffer.Length;
        document.IsSensitive = request.IsSensitive;
        document.UploadedAt = DateTime.UtcNow;
        document.ClientId = request.ClientId;
        document.VehicleId = request.VehicleId;
        document.TransactionId = request.TransactionId;

        try
        {
            await repository.AddAsync(document, cancellationToken);
        }
        catch (Exception)
        {
            await TryDeleteContentAsync(storageKey);
            throw;
        }

        return ToResponse(document);
    }

    public async Task<PagedResult<DocumentResponse>> ListAsync(
        DocumentParent parent,
        IReadOnlyCollection<string> roles,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        var result = await repository.ListByParentAsync(parent, CanReadSensitive(roles), page, cancellationToken);

        return result.Map(ToResponse);
    }

    public async Task<DocumentResponse> GetAsync(
        Guid id,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken)
    {
        var document = await LoadReadableAsync(id, roles, cancellationToken);

        return ToResponse(document);
    }

    public async Task<DocumentContentResult> OpenAsync(
        Guid id,
        Guid actorUserId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken)
    {
        var document = await LoadReadableAsync(id, roles, cancellationToken);

        await repository.AddAccessLogAsync(
            new DocumentAccessLog
            {
                DocumentId = document.Id,
                AccessedByUserId = actorUserId,
                AccessedAt = DateTime.UtcNow,
                Action = DownloadAction
            },
            cancellationToken);

        var content = await storage.OpenReadAsync(document.StorageKey, cancellationToken);

        return new DocumentContentResult(content, document.ContentType, document.FileName);
    }

    public async Task DeleteAsync(Guid id, Guid actorUserId, CancellationToken cancellationToken)
    {
        var document = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new DocumentNotFoundException();

        await repository.MarkDeletedAsync(
            document,
            new DocumentAccessLog
            {
                DocumentId = document.Id,
                AccessedByUserId = actorUserId,
                AccessedAt = DateTime.UtcNow,
                Action = DeleteAction
            },
            cancellationToken);

        await TryDeleteContentAsync(document.StorageKey);
    }

    private async Task<Document> LoadReadableAsync(
        Guid id,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken)
    {
        var document = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new DocumentNotFoundException();

        if (document.IsSensitive && !CanReadSensitive(roles))
        {
            throw new DocumentAccessDeniedException();
        }

        return document;
    }

    private async Task EnsureParentsExistAsync(UploadDocumentRequest request, CancellationToken cancellationToken)
    {
        if (request.ClientId is { } clientId && await clients.GetByIdAsync(clientId, cancellationToken) is null)
        {
            throw new DocumentParentNotFoundException();
        }

        if (request.VehicleId is { } vehicleId && await vehicles.GetByIdAsync(vehicleId, cancellationToken) is null)
        {
            throw new DocumentParentNotFoundException();
        }

        if (request.TransactionId is { } transactionId
            && !await repository.TransactionExistsAsync(transactionId, cancellationToken))
        {
            throw new DocumentParentNotFoundException();
        }
    }

    private async Task<MemoryStream> BufferAsync(Stream content, CancellationToken cancellationToken)
    {
        var buffer = new MemoryStream();
        var chunk = new byte[CopyBufferSize];
        int read;

        while ((read = await content.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > options.MaxFileSizeBytes)
            {
                await buffer.DisposeAsync();
                throw new DocumentTooLargeException();
            }

            buffer.Write(chunk, 0, read);
        }

        if (buffer.Length == 0)
        {
            await buffer.DisposeAsync();
            throw new UnsupportedDocumentException();
        }

        return buffer;
    }

    private static DetectedDocumentType InspectBuffer(MemoryStream buffer, string? declaredContentType)
    {
        var length = (int)Math.Min(buffer.Length, DocumentContentInspector.HeaderLength);

        return DocumentContentInspector.Inspect(buffer.GetBuffer().AsSpan(0, length), declaredContentType);
    }

    private async Task TryDeleteContentAsync(string storageKey)
    {
        try
        {
            await storage.DeleteAsync(storageKey, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Stored document content could not be removed.");
        }
    }

    private static bool CanReadSensitive(IReadOnlyCollection<string> roles) =>
        roles.Any(role =>
            string.Equals(role, UserRoleNames.Director, StringComparison.OrdinalIgnoreCase)
            || string.Equals(role, UserRoleNames.SalesAdvisor, StringComparison.OrdinalIgnoreCase));

    private static string SanitizeFileName(string? fileName)
    {
        var name = fileName ?? string.Empty;
        var lastSeparator = name.LastIndexOfAny(['/', '\\']);
        name = name[(lastSeparator + 1)..];
        name = new string(name.Where(character => !char.IsControl(character) && character != '"').ToArray()).Trim();

        if (name.Length == 0)
        {
            name = "document";
        }

        return name.Length > MaxFileNameLength ? name[..MaxFileNameLength] : name;
    }

    private static DocumentResponse ToResponse(Document document) =>
        new(
            document.Id,
            document.FileName,
            document is PdfDocument ? "Pdf" : "Image",
            document.ContentType,
            document.SizeBytes,
            document.IsSensitive,
            new DateTimeOffset(DateTime.SpecifyKind(document.UploadedAt, DateTimeKind.Utc)),
            document.ClientId,
            document.VehicleId,
            document.TransactionId);
}