using Microsoft.AspNetCore.SignalR;
using Phineas.Application.Messaging;

namespace Phineas.Api.Hubs;

/// <summary>
/// Publishes private notifications after messaging data is persisted.
/// </summary>
internal sealed class SignalRMessageNotifier(
    IHubContext<MessagingHub> hub,
    ILogger<SignalRMessageNotifier> logger)
    : IMessageNotifier
{
    public Task NotifyMessageReceivedAsync(
        Guid recipientId,
        MessageResponse message,
        CancellationToken cancellationToken)
    {
        return NotifyAsync(
            recipientId,
            "MessageReceived",
            new
            {
                MessageId = message.Id,
                message.ConversationId,
                message.SequenceNumber
            },
            cancellationToken);
    }

    public Task NotifyConversationCreatedAsync(
        Guid recipientId,
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        return NotifyAsync(
            recipientId,
            "ConversationCreated",
            new
            {
                ConversationId = conversationId
            },
            cancellationToken);
    }

    public Task NotifyReadStateUpdatedAsync(
        Guid userId,
        Guid conversationId,
        long lastReadSequence,
        CancellationToken cancellationToken)
    {
        return NotifyAsync(
            userId,
            "ReadStateUpdated",
            new
            {
                ConversationId = conversationId,
                LastReadSequence = lastReadSequence
            },
            cancellationToken);
    }

    private async Task NotifyAsync(
        Guid userId,
        string eventName,
        object payload,
        CancellationToken cancellationToken)
    {
        using var timeout =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        timeout.CancelAfter(TimeSpan.FromSeconds(5));

        try
        {
            await hub.Clients
                .Group(MessagingHub.GetUserGroup(userId))
                .SendAsync(
                    eventName,
                    payload,
                    timeout.Token);
        }
        catch (Exception)
        {
            logger.LogWarning(
                "A messaging notification could not be delivered.");
        }
    }
}
