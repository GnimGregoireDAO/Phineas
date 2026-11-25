using Phineas.Application.Common.Models;
using Phineas.Application.Documents.DTOs;
using Phineas.Domain.Entities;

namespace Phineas.Application.Documents.Interfaces;

public interface IDocumentRepository
{
    Task AddAsync(Document document, CancellationToken cancellationToken);

    Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<Document>> ListByParentAsync(
        DocumentParent parent,
        bool includeSensitive,
        PageRequest page,
        CancellationToken cancellationToken);

    Task<bool> TransactionExistsAsync(Guid transactionId, CancellationToken cancellationToken);

    Task AddAccessLogAsync(DocumentAccessLog log, CancellationToken cancellationToken);

    Task MarkDeletedAsync(Document document, DocumentAccessLog deletionLog, CancellationToken cancellationToken);
}