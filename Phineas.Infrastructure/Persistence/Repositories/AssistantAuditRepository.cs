using Microsoft.EntityFrameworkCore;
using Phineas.Application.Assistant.DTOs;
using Phineas.Application.Assistant.Interfaces;
using Phineas.Domain.Entities;

namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class AssistantAuditRepository(PhineasDbContext dbContext) : IAssistantAuditRepository
{
    public async Task StartAsync(
        Guid correlationId,
        Guid actorUserId,
        string actorRoles,
        string scope,
        string provider,
        string model,
        DateTimeOffset createdAt,
        CancellationToken cancellationToken)
    {
        dbContext.AssistantAuditEvents.Add(new AssistantAuditEvent
        {
            CorrelationId = correlationId,
            ActorUserId = actorUserId,
            ActorRoles = actorRoles,
            Scope = scope,
            CreatedAt = createdAt,
            Provider = provider,
            Model = model,
            Outcome = "Started"
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task CompleteAsync(
        Guid correlationId,
        string outcome,
        int? resultCount,
        string? sanitizedFilters,
        long durationMilliseconds,
        CancellationToken cancellationToken)
    {
        var entry = await dbContext.AssistantAuditEvents
            .SingleAsync(item => item.CorrelationId == correlationId, cancellationToken);
        entry.Outcome = outcome;
        entry.ResultCount = resultCount;
        entry.SanitizedFilters = sanitizedFilters;
        entry.DurationMilliseconds = durationMilliseconds;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<AssistantAuditPage> GetPageAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.AssistantAuditEvents.AsNoTracking()
            .OrderByDescending(item => item.CreatedAt);
        var totalCount = await query.CountAsync(cancellationToken);
        var entries = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(item => new AssistantAuditRecord(
                item.CorrelationId,
                item.ActorUserId,
                item.ActorRoles,
                item.Scope,
                item.CreatedAt,
                item.Provider,
                item.Model,
                item.Outcome,
                item.ResultCount,
                item.SanitizedFilters,
                item.DurationMilliseconds))
            .ToArrayAsync(cancellationToken);

        return new AssistantAuditPage(entries, page, pageSize, totalCount);
    }

    public Task<int> DeleteExpiredAsync(
        DateTimeOffset createdBefore,
        CancellationToken cancellationToken) =>
        dbContext.AssistantAuditEvents
            .Where(item => item.CreatedAt < createdBefore)
            .ExecuteDeleteAsync(cancellationToken);
}
