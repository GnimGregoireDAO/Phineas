using Microsoft.EntityFrameworkCore;
using Phineas.Application.Calling;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;

namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class CallRepository(
    PhineasDbContext dbContext) : ICallRepository
{
    public async Task<CallSession?> GetByIdAsync(
        Guid callId,
        CancellationToken cancellationToken)
    {
        var trackedEntry = dbContext.ChangeTracker
            .Entries<CallSession>()
            .FirstOrDefault(entry =>
                entry.Entity.Id == callId);

        if (trackedEntry is not null)
        {
            trackedEntry.State = EntityState.Detached;
        }

        return await dbContext.CallSessions
            .AsTracking()
            .SingleOrDefaultAsync(
                call => call.Id == callId,
                cancellationToken);
    }

    public Task<CallSession?> GetCurrentCallAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return dbContext.ActiveCallReservations
            .AsNoTracking()
            .Where(reservation =>
                reservation.UserId == userId)
            .Select(reservation =>
                reservation.CallSession)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> TryCreateAsync(
        CallSession call,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(call);

        if (call.Status != CallStatus.Ringing)
        {
            throw new InvalidOperationException(
                "A new call must be ringing.");
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            dbContext.CallSessions.Add(call);

            await dbContext.SaveChangesAsync(
                cancellationToken);

            var participantIds = new[]
            {
                call.CallerId,
                call.RecipientId
            };

            Array.Sort(participantIds);

            foreach (var participantId in participantIds)
            {
                var affectedRows =
                    await dbContext.Database
                        .ExecuteSqlInterpolatedAsync(
                            $"""
                            INSERT INTO active_call_reservations
                                (user_id, call_session_id)
                            VALUES
                                ({participantId}, {call.Id})
                            ON CONFLICT (user_id)
                            DO NOTHING
                            """,
                            cancellationToken);

                if (affectedRows == 0)
                {
                    await transaction.RollbackAsync(
                        CancellationToken.None);

                    dbContext.Entry(call).State =
                        EntityState.Detached;

                    return false;
                }
            }

            await transaction.CommitAsync(
                cancellationToken);

            return true;
        }
        catch
        {
            await transaction.RollbackAsync(
                CancellationToken.None);

            dbContext.Entry(call).State =
                EntityState.Detached;

            throw;
        }
    }

    public async Task<bool> TryUpdateAsync(
        CallSession call,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(call);

        var entry = dbContext.Entry(call);

        if (entry.State == EntityState.Detached)
        {
            throw new InvalidOperationException(
                "The call must be tracked before updating.");
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            await dbContext.SaveChangesAsync(
                cancellationToken);

            if (call.IsTerminal())
            {
                await dbContext.ActiveCallReservations
                    .Where(reservation =>
                        reservation.CallSessionId == call.Id)
                    .ExecuteDeleteAsync(cancellationToken);
            }

            await transaction.CommitAsync(
                cancellationToken);

            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(
                CancellationToken.None);

            entry.State = EntityState.Detached;

            return false;
        }
        catch
        {
            await transaction.RollbackAsync(
                CancellationToken.None);

            entry.State = EntityState.Detached;

            throw;
        }
    }

    public async Task<(
        IReadOnlyList<CallSession> Items,
        int TotalCount)> ListByConversationAsync(
        Guid conversationId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.CallSessions
            .AsNoTracking()
            .Where(call =>
                call.ConversationId == conversationId &&
                (
                    call.Status == CallStatus.Completed ||
                    call.Status == CallStatus.Missed ||
                    call.Status == CallStatus.Declined ||
                    call.Status == CallStatus.Cancelled ||
                    call.Status == CallStatus.Failed
                ));

        var totalCount =
            await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(call => call.CreatedAt)
            .ThenByDescending(call => call.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<Guid>>
        ListExpiredCallIdsAsync(
            DateTimeOffset now,
            TimeSpan heartbeatTimeout,
            int batchSize,
            CancellationToken cancellationToken)
    {
        var heartbeatCutoff = now.Subtract(
            heartbeatTimeout);

        return await dbContext.CallSessions
            .AsNoTracking()
            .Where(call =>
                (call.Status == CallStatus.Ringing &&
                 call.RingingExpiresAt <= now)
                ||
                (call.Status == CallStatus.Connecting &&
                 call.ConnectionExpiresAt.HasValue &&
                 call.ConnectionExpiresAt.Value <= now)
                ||
                (call.Status == CallStatus.Reconnecting &&
                 call.ReconnectionExpiresAt.HasValue &&
                 call.ReconnectionExpiresAt.Value <= now)
                ||
                (call.Status == CallStatus.Active &&
                 (
                     (call.CallerLastHeartbeatAt.HasValue &&
                      call.CallerLastHeartbeatAt.Value <= heartbeatCutoff)
                     ||
                     (call.RecipientLastHeartbeatAt.HasValue &&
                      call.RecipientLastHeartbeatAt.Value <= heartbeatCutoff)
                 )))
            .OrderBy(call =>
                call.Status == CallStatus.Ringing
                    ? call.RingingExpiresAt
                    : call.Status == CallStatus.Connecting
                        ? call.ConnectionExpiresAt
                        : call.Status == CallStatus.Reconnecting
                            ? call.ReconnectionExpiresAt
                            : call.CallerLastHeartbeatAt <=
                              call.RecipientLastHeartbeatAt
                                ? call.CallerLastHeartbeatAt
                                : call.RecipientLastHeartbeatAt)
            .ThenBy(call => call.Id)
            .Select(call => call.Id)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountUnreadMissedCallsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return dbContext.CallSessions
            .AsNoTracking()
            .CountAsync(
                call =>
                    call.RecipientId == userId &&
                    call.Status == CallStatus.Missed &&
                    call.MissedCallReadAt == null,
                cancellationToken);
    }
}
