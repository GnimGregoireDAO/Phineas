using System.Data;
using Microsoft.EntityFrameworkCore;
using Phineas.Application.Calling;
using Phineas.Domain.Entities;
using Phineas.Infrastructure.Persistence;

namespace Phineas.Infrastructure.Calling;

internal sealed class CallInvitationRateLimiter(
    PhineasDbContext dbContext,
    CallingOptions options,
    TimeProvider timeProvider) : ICallInvitationRateLimiter
{
    public async Task<CallInvitationRateLimitResult> TryAcquireAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "The user identifier cannot be empty.",
                nameof(userId));
        }

        var permitLimit = options.RateLimiting.PermitLimit;
        var window = options.RateLimiting.Window;

        if (permitLimit <= 0 || window <= TimeSpan.Zero)
        {
            throw new InvalidOperationException(
                "Invalid call rate limiting configuration.");
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var lockKey = $"calling:invitation:{userId:D}";

        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            SELECT pg_advisory_xact_lock(
                hashtextextended({lockKey}, 0)
            )
            """,
            cancellationToken);

        var now = timeProvider.GetUtcNow();

        var windowStart = now.Subtract(window);

        var recentAttempts = await dbContext.CallInvitationAttempts
            .AsNoTracking()
            .Where(attempt =>
                attempt.UserId == userId &&
                attempt.CreatedAt > windowStart)
            .OrderByDescending(attempt => attempt.CreatedAt)
            .ThenByDescending(attempt => attempt.Id)
            .Select(attempt => attempt.CreatedAt)
            .Take(permitLimit)
            .ToListAsync(cancellationToken);

        if (recentAttempts.Count >= permitLimit)
        {
            var oldestRelevantAttempt = recentAttempts[^1];

            var retryAfter =
                oldestRelevantAttempt.Add(window) - now;

            if (retryAfter < TimeSpan.Zero)
            {
                retryAfter = TimeSpan.Zero;
            }

            await transaction.CommitAsync(cancellationToken);

            return new CallInvitationRateLimitResult(
                false,
                retryAfter);
        }

        var invitationAttempt =
            new CallInvitationAttempt(userId, now);

        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO call_invitation_attempts
                (id, user_id, created_at)
            VALUES
                (
                    {invitationAttempt.Id},
                    {invitationAttempt.UserId},
                    {invitationAttempt.CreatedAt}
                )
            """,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new CallInvitationRateLimitResult(
            true,
            null);
    }
}
