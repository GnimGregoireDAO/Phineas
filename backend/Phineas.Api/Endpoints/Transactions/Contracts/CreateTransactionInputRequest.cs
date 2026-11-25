using System.ComponentModel.DataAnnotations;
using Phineas.Domain.Enums;

namespace Phineas.Api.Endpoints.Transactions.Contracts;

/// <summary>Payload used to create a direct sale or a financing transaction.</summary>
public sealed record CreateTransactionInputRequest
{
    /// <summary>Client buying the vehicle.</summary>
    [Required]
    public Guid? ClientId { get; init; }

    /// <summary>Vehicle being sold; it must be Available or Reserved.</summary>
    [Required]
    public Guid? VehicleId { get; init; }

    /// <summary>Direct (paid by card through Stripe) or Financing.</summary>
    [Required]
    public TransactionKind? Kind { get; init; }

    /// <summary>Total amount in dollars, at most two decimals.</summary>
    [Required]
    public decimal? Amount { get; init; }

    /// <summary>Required for a financing transaction, forbidden for a direct sale.</summary>
    public FinancingInputRequest? Financing { get; init; }
}

/// <summary>Financing terms provided by the lender; no formula is applied.</summary>
public sealed record FinancingInputRequest
{
    /// <summary>Down payment, lower than the total amount.</summary>
    public decimal DownPayment { get; init; }

    /// <summary>Term in months, between 1 and 120.</summary>
    public int TermMonths { get; init; }

    /// <summary>Yearly interest rate in percent, between 0 and 100.</summary>
    public decimal InterestRate { get; init; }

    /// <summary>Name of the lender.</summary>
    [MaxLength(200)]
    public string? Lender { get; init; }
}