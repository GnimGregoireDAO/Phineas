namespace Phineas.Application.Messaging;

public interface IMessageNotifier
{
    Task NotifyMessageReceivedAsync(
        Guid recipientId,
        MessageResponse message,
        CancellationToken cancellationToken);

    Task NotifyConversationCreatedAsync(
        Guid recipientId,
        Guid conversationId,
        CancellationToken cancellationToken);

    Task NotifyReadStateUpdatedAsync(
        Guid userId,
        Guid conversationId,
        long lastReadSequence,
        CancellationToken cancellationToken);
}
