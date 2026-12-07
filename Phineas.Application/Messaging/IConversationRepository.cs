using Phineas.Domain.Entities;

namespace Phineas.Application.Messaging;

public interface IConversationRepository
{
    Task<Conversation?> GetByIdAsync(
        Guid conversationId,
        CancellationToken cancellationToken);

    Task<Conversation?> GetByParticipantsAsync(
        Guid userOneId,
        Guid userTwoId,
        CancellationToken cancellationToken);

    Task<(Conversation Conversation, bool WasCreated)> GetOrCreateAsync(
        Guid firstUserId,
        Guid secondUserId,
        CancellationToken cancellationToken);

    Task<(IReadOnlyList<ConversationResponse> Items, int TotalCount)>
        ListByUserAsync(
            Guid userId,
            int page,
            int pageSize,
            CancellationToken cancellationToken);

    Task<ConversationReadState?> GetReadStateAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<long> MarkAsReadAsync(
        Guid conversationId,
        Guid userId,
        long lastReadSequence,
        CancellationToken cancellationToken);
}
