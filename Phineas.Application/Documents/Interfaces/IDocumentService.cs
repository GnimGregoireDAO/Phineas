using Phineas.Application.Common.Models;
using Phineas.Application.Documents.DTOs;

namespace Phineas.Application.Documents.Interfaces;

public interface IDocumentService
{
    Task<DocumentResponse> UploadAsync(UploadDocumentRequest request, CancellationToken cancellationToken);

    Task<PagedResult<DocumentResponse>> ListAsync(
        DocumentParent parent,
        IReadOnlyCollection<string> roles,
        PageRequest page,
        CancellationToken cancellationToken);

    Task<DocumentResponse> GetAsync(Guid id, IReadOnlyCollection<string> roles, CancellationToken cancellationToken);

    Task<DocumentContentResult> OpenAsync(
        Guid id,
        Guid actorUserId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, Guid actorUserId, CancellationToken cancellationToken);
}