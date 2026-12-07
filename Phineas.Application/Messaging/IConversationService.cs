namespace Phineas.Application.Messaging;

public interface IConversationService
{
    Task<ConversationResponse> CreateAsync(
        Guid currentUserId,
        CreateConversationInput input,
        CancellationToken cancellationToken);

    Task<ConversationResponse> GetByIdAsync(
        Guid currentUserId,
        Guid conversationId,
        CancellationToken cancellationToken);

    Task<(IReadOnlyList<ConversationResponse> Items, int TotalCount)>
        ListAsync(
            Guid currentUserId,
            int page,
            int pageSize,
            CancellationToken cancellationToken);

    Task<(IReadOnlyList<MessagingUserResponse> Items, int TotalCount)>
        ListEligibleUsersAsync(
            Guid currentUserId,
            string? search,
            int page,
            int pageSize,
            CancellationToken cancellationToken);

    Task<(IReadOnlyList<MessageResponse> Items, int TotalCount)>
        GetMessagesAsync(
            Guid currentUserId,
            Guid conversationId,
            int page,
            int pageSize,
            CancellationToken cancellationToken);

    Task<MessageResponse> SendMessageAsync(
        Guid currentUserId,
        Guid conversationId,
        SendMessageInput input,
        CancellationToken cancellationToken);

    Task<long> MarkAsReadAsync(
        Guid currentUserId,
        Guid conversationId,
        MarkAsReadInput input,
        CancellationToken cancellationToken);
}
