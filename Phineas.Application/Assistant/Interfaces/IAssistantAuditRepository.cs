using Phineas.Application.Assistant.DTOs;

namespace Phineas.Application.Assistant.Interfaces;

public interface IAssistantAuditRepository
{
    Task StartAsync(
        Guid correlationId,
        Guid actorUserId,
        string actorRoles,
        string scope,
        string provider,
        string model,
        DateTimeOffset createdAt,
        CancellationToken cancellationToken);

    Task CompleteAsync(
        Guid correlationId,
        string outcome,
        int? resultCount,
        string? sanitizedFilters,
        long durationMilliseconds,
        CancellationToken cancellationToken);

    Task<AssistantAuditPage> GetPageAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<int> DeleteExpiredAsync(
        DateTimeOffset createdBefore,
        CancellationToken cancellationToken);
}
