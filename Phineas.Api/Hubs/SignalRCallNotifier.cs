using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.SignalR;
using Phineas.Application.Calling;

namespace Phineas.Api.Hubs;

internal sealed class SignalRCallNotifier(
    IHubContext<CallingHub> hubContext,
    ILogger<SignalRCallNotifier> logger)
    : ICallNotifier
{
    private static readonly TimeSpan NotificationTimeout =
        TimeSpan.FromSeconds(5);

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            Converters =
            {
                new JsonStringEnumConverter()
            }
        };

    public Task NotifyIncomingCallAsync(
        Guid recipientId,
        CallResponse call,
        CancellationToken cancellationToken)
    {
        return NotifyAsync(
            recipientId,
            "IncomingCall",
            call,
            cancellationToken);
    }

    public Task NotifyCallUpdatedAsync(
        Guid userId,
        CallResponse call,
        CancellationToken cancellationToken)
    {
        return NotifyAsync(
            userId,
            "CallUpdated",
            call,
            cancellationToken);
    }

    public Task NotifyMissedCallAsync(
        Guid recipientId,
        CallResponse call,
        CancellationToken cancellationToken)
    {
        return NotifyAsync(
            recipientId,
            "MissedCall",
            call,
            cancellationToken);
    }

    public Task NotifyMissedCallReadAsync(
        Guid userId,
        Guid callId,
        CancellationToken cancellationToken)
    {
        return NotifyAsync(
            userId,
            "MissedCallRead",
            new { CallId = callId },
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

        timeout.CancelAfter(NotificationTimeout);

        try
        {
            var serializedPayload =
                JsonSerializer.SerializeToElement(
                    payload,
                    JsonOptions);

            await hubContext.Clients
                .Group(CallingHub.GetUserGroup(userId))
                .SendAsync(
                    eventName,
                    serializedPayload,
                    timeout.Token);
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                "Call notification {EventName} failed. " +
                "Error type: {ErrorType}.",
                eventName,
                exception.GetType().Name);
        }
    }
}
