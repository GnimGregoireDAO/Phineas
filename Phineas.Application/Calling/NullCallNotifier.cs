namespace Phineas.Application.Calling;

internal sealed class NullCallNotifier : ICallNotifier
{
    public Task NotifyIncomingCallAsync(
        Guid recipientId,
        CallResponse call,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task NotifyCallUpdatedAsync(
        Guid userId,
        CallResponse call,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task NotifyMissedCallAsync(
        Guid recipientId,
        CallResponse call,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task NotifyMissedCallReadAsync(
        Guid userId,
        Guid callId,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
