namespace Phineas.Application.Calling;

public interface ICallNotifier
{
    Task NotifyIncomingCallAsync(
        Guid recipientId,
        CallResponse call,
        CancellationToken cancellationToken);

    Task NotifyCallUpdatedAsync(
        Guid userId,
        CallResponse call,
        CancellationToken cancellationToken);

    Task NotifyMissedCallAsync(
        Guid recipientId,
        CallResponse call,
        CancellationToken cancellationToken);

    Task NotifyMissedCallReadAsync(
        Guid userId,
        Guid callId,
        CancellationToken cancellationToken);
}
