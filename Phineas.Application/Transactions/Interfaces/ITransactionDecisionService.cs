using Phineas.Application.Transactions.DTOs;

namespace Phineas.Application.Transactions.Interfaces;

public interface ITransactionDecisionService
{
    Task<TransactionResponse> ApproveAsync(
        Guid id,
        Guid actorUserId,
        IReadOnlyCollection<string> actorRoles,
        CancellationToken cancellationToken);

    Task<TransactionResponse> RejectAsync(
        Guid id,
        RejectTransactionRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken);
}