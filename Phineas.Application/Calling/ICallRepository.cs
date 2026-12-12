using Phineas.Domain.Entities;

namespace Phineas.Application.Calling;

public interface ICallRepository
{
    Task<CallSession?> GetByIdAsync(
        Guid callId,
        CancellationToken cancellationToken);

    Task<CallSession?> GetCurrentCallAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<bool> TryCreateAsync(
        CallSession call,
        CancellationToken cancellationToken);

    Task<bool> TryUpdateAsync(
        CallSession call,
        CancellationToken cancellationToken);

    Task<(IReadOnlyList<CallSession> Items, int TotalCount)>
        ListByConversationAsync(
            Guid conversationId,
            int page,
            int pageSize,
            CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> ListExpiredCallIdsAsync(
        DateTimeOffset now,
        TimeSpan heartbeatTimeout,
        int batchSize,
        CancellationToken cancellationToken);

    Task<int> CountUnreadMissedCallsAsync(
        Guid userId,
        CancellationToken cancellationToken);
}
