using Microsoft.EntityFrameworkCore;
using Phineas.Application.Common.Models;
using Phineas.Application.Documents.DTOs;
using Phineas.Application.Documents.Interfaces;
using Phineas.Domain.Entities;

namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class DocumentRepository(PhineasDbContext dbContext) : IDocumentRepository
{
    public async Task AddAsync(Document document, CancellationToken cancellationToken)
    {
        dbContext.Documents.Add(document);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Documents.SingleOrDefaultAsync(
            document => document.Id == id && document.DeletedAt == null,
            cancellationToken);

    public async Task<PagedResult<Document>> ListByParentAsync(
        DocumentParent parent,
        bool includeSensitive,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        var normalized = page.Normalize();
        var query = dbContext.Documents.AsNoTracking().Where(document => document.DeletedAt == null);

        query = parent.Kind switch
        {
            DocumentParentKind.Client => query.Where(document => document.ClientId == parent.Id),
            DocumentParentKind.Vehicle => query.Where(document => document.VehicleId == parent.Id),
            _ => query.Where(document => document.TransactionId == parent.Id)
        };

        if (!includeSensitive)
        {
            query = query.Where(document => !document.IsSensitive);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(document => document.UploadedAt)
            .ThenBy(document => document.Id)
            .Skip(normalized.Skip)
            .Take(normalized.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Document>(items, normalized.Page, normalized.PageSize, totalCount);
    }

    public Task<bool> TransactionExistsAsync(Guid transactionId, CancellationToken cancellationToken) =>
        dbContext.Transactions.AnyAsync(transaction => transaction.Id == transactionId, cancellationToken);

    public async Task AddAccessLogAsync(DocumentAccessLog log, CancellationToken cancellationToken)
    {
        dbContext.DocumentAccessLogs.Add(log);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkDeletedAsync(
        Document document,
        DocumentAccessLog deletionLog,
        CancellationToken cancellationToken)
    {
        if (dbContext.Entry(document).State == EntityState.Detached)
        {
            dbContext.Documents.Attach(document);
        }

        document.DeletedAt = deletionLog.AccessedAt;
        dbContext.DocumentAccessLogs.Add(deletionLog);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}