using Phineas.Domain.Entities;

namespace Phineas.Application.Messaging;

public interface IMessageRepository
{
    Task<Message> AddAsync(
        Guid conversationId,
        Guid senderId,
        string content,
        CancellationToken cancellationToken);

    Task<Message?> GetByIdAsync(
        Guid messageId,
        CancellationToken cancellationToken);

    Task<(IReadOnlyList<Message> Items, int TotalCount)>
        ListByConversationAsync(
            Guid conversationId,
            int page,
            int pageSize,
            CancellationToken cancellationToken);

    Task<Message?> GetLastMessageAsync(
        Guid conversationId,
        CancellationToken cancellationToken);

    Task<int> CountUnreadAsync(
        Guid conversationId,
        Guid userId,
        long lastReadSequence,
        CancellationToken cancellationToken);
}
