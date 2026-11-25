using Phineas.Application.Common.Models;
using Phineas.Application.Transactions.DTOs;
using Phineas.Domain.Entities;

namespace Phineas.Application.Transactions.Interfaces;

public interface ITransactionRepository
{
    Task AddAsync(Transaction transaction, CancellationToken cancellationToken);

    Task<Transaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<DirectTransaction?> GetByPaymentIntentIdAsync(string paymentIntentId, CancellationToken cancellationToken);

    Task<PagedResult<Transaction>> SearchAsync(TransactionSearchCriteria criteria, CancellationToken cancellationToken);

    Task<bool> HasOpenTransactionForVehicleAsync(Guid vehicleId, CancellationToken cancellationToken);

    Task UpdateAsync(Transaction transaction, CancellationToken cancellationToken);
}