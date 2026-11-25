using Microsoft.EntityFrameworkCore;
using Npgsql;
using Phineas.Application.Common.Models;
using Phineas.Application.Transactions.DTOs;
using Phineas.Application.Transactions.Exceptions;
using Phineas.Application.Transactions.Interfaces;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;

namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class TransactionRepository(PhineasDbContext dbContext) : ITransactionRepository
{
    private const string PendingVehicleIndex = "ix_transactions_vehicle_pending";

    public async Task AddAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        dbContext.Transactions.Add(transaction);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: PendingVehicleIndex
        })
        {
            throw new VehicleAlreadyInTransactionException();
        }
    }

    public Task<Transaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        WithReferences().SingleOrDefaultAsync(transaction => transaction.Id == id, cancellationToken);

    public Task<DirectTransaction?> GetByPaymentIntentIdAsync(string paymentIntentId, CancellationToken cancellationToken) =>
        dbContext.Transactions
            .OfType<DirectTransaction>()
            .Include(transaction => transaction.Client)
            .Include(transaction => transaction.Vehicle)
            .SingleOrDefaultAsync(transaction => transaction.StripePaymentIntentId == paymentIntentId, cancellationToken);

    public async Task<PagedResult<Transaction>> SearchAsync(
        TransactionSearchCriteria criteria,
        CancellationToken cancellationToken)
    {
        var page = criteria.Page.Normalize();
        var query = WithReferences().AsNoTracking();

        if (criteria.Status is { } status)
        {
            query = query.Where(transaction => transaction.Status == status);
        }

        if (criteria.ClientId is { } clientId)
        {
            query = query.Where(transaction => transaction.ClientId == clientId);
        }

        if (criteria.VehicleId is { } vehicleId)
        {
            query = query.Where(transaction => transaction.VehicleId == vehicleId);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(transaction => transaction.CreatedAt)
            .ThenBy(transaction => transaction.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Transaction>(items, page.Page, page.PageSize, totalCount);
    }

    public Task<bool> HasOpenTransactionForVehicleAsync(Guid vehicleId, CancellationToken cancellationToken) =>
        dbContext.Transactions.AnyAsync(
            transaction => transaction.VehicleId == vehicleId && transaction.Status == TransactionStatus.Pending,
            cancellationToken);

    public async Task UpdateAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        if (dbContext.Entry(transaction).State == EntityState.Detached)
        {
            dbContext.Transactions.Update(transaction);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> TryDecideAsync(
        Transaction transaction,
        TransactionStatus status,
        Guid deciderUserId,
        string? rejectionReason,
        DateTime decidedAt,
        CancellationToken cancellationToken)
    {
        var newStatus = status.ToString();
        var pending = nameof(TransactionStatus.Pending);

        var affected = await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $@"UPDATE transactions
               SET status = {newStatus}, decided_by_user_id = {deciderUserId}, decision_at = {decidedAt}, rejection_reason = {rejectionReason}
               WHERE id = {transaction.Id} AND status = {pending}",
            cancellationToken);

        if (affected == 0)
        {
            return false;
        }

        transaction.Status = status;
        transaction.DecidedByUserId = deciderUserId;
        transaction.DecisionAt = decidedAt;
        transaction.RejectionReason = rejectionReason;

        var entry = dbContext.Entry(transaction);
        if (entry.State != EntityState.Detached)
        {
            entry.OriginalValues.SetValues(entry.CurrentValues);
            entry.State = EntityState.Unchanged;
        }

        return true;
    }

    private IQueryable<Transaction> WithReferences() =>
        dbContext.Transactions
            .Include(transaction => transaction.Client)
            .Include(transaction => transaction.Vehicle);
}