namespace Phineas.Application.Messaging;

internal sealed class NullMessageNotifier : IMessageNotifier
{
    public Task NotifyMessageReceivedAsync(
        Guid recipientId,
        MessageResponse message,
        CancellationToken cancellationToken) =>
        Task.CompletedTask;

    public Task NotifyConversationCreatedAsync(
        Guid recipientId,
        Guid conversationId,
        CancellationToken cancellationToken) =>
        Task.CompletedTask;

    public Task NotifyReadStateUpdatedAsync(
        Guid userId,
        Guid conversationId,
        long lastReadSequence,
        CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
