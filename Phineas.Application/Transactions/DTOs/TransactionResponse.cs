using Phineas.Domain.Enums;

namespace Phineas.Application.Transactions.DTOs;

public sealed record DirectPaymentResponse(string Method, bool IsPaid, DateTimeOffset? PaidAt);

public sealed record TransactionResponse(
    Guid Id,
    TransactionKind Kind,
    TransactionStatus Status,
    Guid ClientId,
    string ClientName,
    Guid VehicleId,
    string VehicleLabel,
    decimal TotalAmount,
    Guid CreatedByUserId,
    DateTimeOffset CreatedAt,
    Guid? DecidedByUserId,
    DateTimeOffset? DecisionAt,
    string? RejectionReason,
    DirectPaymentResponse? Payment,
    FinancingDetails? Financing);