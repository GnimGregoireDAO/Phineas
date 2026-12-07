namespace Phineas.Application.Calling;

public sealed class CallRateLimitedException(
    TimeSpan retryAfter)
    : Exception("Too many call invitations.")
{
    public TimeSpan RetryAfter { get; } = retryAfter;
}
