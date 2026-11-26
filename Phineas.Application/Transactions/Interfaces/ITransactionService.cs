using Phineas.Application.Common.Models;
using Phineas.Application.Transactions.DTOs;

namespace Phineas.Application.Transactions.Interfaces;

public interface ITransactionService
{
    Task<TransactionResponse> CreateAsync(
        CreateTransactionRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken);

    Task<TransactionResponse> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<TransactionResponse>> SearchAsync(
        TransactionSearchCriteria criteria,
        CancellationToken cancellationToken);

    Task<PaymentSessionResponse> StartPaymentAsync(Guid id, CancellationToken cancellationToken);

    Task HandlePaymentWebhookAsync(string payload, string? signatureHeader, CancellationToken cancellationToken);
}