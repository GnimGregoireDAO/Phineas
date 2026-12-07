using System.Threading.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Phineas.Api.Authorization;

namespace Phineas.Api.Hubs.Calling;

internal sealed class CallSignalingRateLimitFilter
    : IHubFilter, IDisposable
{
    private readonly PartitionedRateLimiter<Guid> limiter =
        PartitionedRateLimiter.Create<Guid, Guid>(
            userId => RateLimitPartition.GetSlidingWindowLimiter(
                userId,
                _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = 120,
                    Window = TimeSpan.FromSeconds(10),
                    SegmentsPerWindow = 10,
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));

    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        var user = invocationContext.Context.User;

        if (user is null ||
            user.Identity?.IsAuthenticated != true ||
            !user.TryGetAppUserId(out var userId))
        {
            throw new HubException("Invalid authentication.");
        }

        if (invocationContext.HubMethodName ==
            nameof(CallingHub.LeaveCall))
        {
            return await next(invocationContext);
        }

        using var lease = limiter.AttemptAcquire(userId);

        if (!lease.IsAcquired)
        {
            throw new HubException(
                "calling.signaling.rate_limited");
        }

        return await next(invocationContext);
    }

    public void Dispose()
    {
        limiter.Dispose();
    }
}
