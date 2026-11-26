using Phineas.Domain.Enums;

namespace Phineas.Application.Transactions.DTOs;

public sealed record CreateTransactionRequest(
    Guid ClientId,
    Guid VehicleId,
    TransactionKind Kind,
    decimal Amount,
    FinancingDetails? Financing);