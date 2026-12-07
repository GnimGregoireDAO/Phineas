namespace Phineas.Application.Calling;

public interface ICallService
{
    Task<CallResponse> InitiateAsync(
        Guid currentUserId,
        InitiateCallInput input,
        CancellationToken cancellationToken);

    Task<CallResponse> GetByIdAsync(
        Guid currentUserId,
        Guid callId,
        CancellationToken cancellationToken);

    Task<CallSignalingContext> AuthorizeSignalingAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        int generation,
        CancellationToken cancellationToken);

    Task<CallResponse?> GetCurrentCallAsync(
        Guid currentUserId,
        CancellationToken cancellationToken);

    Task<CallResponse> AcceptAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        CancellationToken cancellationToken);

    Task<CallResponse> DeclineAsync(
        Guid currentUserId,
        Guid callId,
        CancellationToken cancellationToken);

    Task<CallResponse> CancelAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        CancellationToken cancellationToken);

    Task<CallResponse> ConfirmMediaConnectionAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        int generation,
        CancellationToken cancellationToken);

    Task<CallResponse> RecordHeartbeatAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        int generation,
        CancellationToken cancellationToken);

    Task<CallResponse> StartReconnectionAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        int generation,
        CancellationToken cancellationToken);

    Task<CallResponse> EndAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        CancellationToken cancellationToken);

    Task<CallResponse> ReportMediaFailureAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        int generation,
        CancellationToken cancellationToken);

    Task<(IReadOnlyList<CallHistoryResponse> Items, int TotalCount)>
        GetHistoryAsync(
            Guid currentUserId,
            Guid conversationId,
            int page,
            int pageSize,
            CancellationToken cancellationToken);

    Task<CallResponse> MarkMissedCallAsReadAsync(
        Guid currentUserId,
        Guid callId,
        CancellationToken cancellationToken);

    Task<int> CountUnreadMissedCallsAsync(
        Guid currentUserId,
        CancellationToken cancellationToken);

    Task<int> ExpireCallsAsync(
        CancellationToken cancellationToken);
}
