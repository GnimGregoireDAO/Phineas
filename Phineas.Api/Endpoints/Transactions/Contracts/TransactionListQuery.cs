using Phineas.Domain.Enums;

namespace Phineas.Api.Endpoints.Transactions.Contracts;

/// <summary>Query parameters of the transaction list.</summary>
public sealed record TransactionListQuery
{
    /// <summary>Restrict results to this status.</summary>
    public TransactionStatus? Status { get; init; }

    /// <summary>Restrict results to this client.</summary>
    public Guid? ClientId { get; init; }

    /// <summary>Restrict results to this vehicle.</summary>
    public Guid? VehicleId { get; init; }

    /// <summary>Page number, starting at 1.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Page size, clamped to 100.</summary>
    public int PageSize { get; init; } = 20;
}