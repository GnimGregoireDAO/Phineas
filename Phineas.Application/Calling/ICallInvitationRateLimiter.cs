namespace Phineas.Application.Calling;

public interface ICallInvitationRateLimiter
{
    Task<CallInvitationRateLimitResult> TryAcquireAsync(
        Guid userId,
        CancellationToken cancellationToken);
}

public sealed record CallInvitationRateLimitResult(
    bool IsAllowed,
    TimeSpan? RetryAfter);
