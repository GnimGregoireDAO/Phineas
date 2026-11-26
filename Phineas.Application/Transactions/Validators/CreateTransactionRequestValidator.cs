using FluentValidation;
using Phineas.Application.Transactions.DTOs;
using Phineas.Domain.Enums;

namespace Phineas.Application.Transactions.Validators;

public sealed class CreateTransactionRequestValidator : AbstractValidator<CreateTransactionRequest>
{
    public const decimal MaxAmount = 10_000_000m;
    public const int MaxTermMonths = 120;
    public const int LenderMaxLength = 200;

    public CreateTransactionRequestValidator()
    {
        RuleFor(request => request.ClientId).NotEmpty();
        RuleFor(request => request.VehicleId).NotEmpty();
        RuleFor(request => request.Kind).IsInEnum();

        RuleFor(request => request.Amount)
            .GreaterThan(0)
            .LessThanOrEqualTo(MaxAmount)
            .Must(amount => decimal.Round(amount, 2) == amount)
            .WithMessage("The amount must have at most two decimals.");

        RuleFor(request => request.Financing)
            .NotNull()
            .When(request => request.Kind == TransactionKind.Financing)
            .WithMessage("Financing details are required for a financing transaction.");

        RuleFor(request => request.Financing)
            .Null()
            .When(request => request.Kind == TransactionKind.Direct)
            .WithMessage("A direct sale has no financing details.");

        When(request => request.Kind == TransactionKind.Financing && request.Financing is not null, () =>
        {
            RuleFor(request => request.Financing!.DownPayment)
                .GreaterThanOrEqualTo(0)
                .LessThan(request => request.Amount);
            RuleFor(request => request.Financing!.TermMonths).InclusiveBetween(1, MaxTermMonths);
            RuleFor(request => request.Financing!.InterestRate).InclusiveBetween(0m, 100m);
            RuleFor(request => request.Financing!.Lender).NotEmpty().MaximumLength(LenderMaxLength);
        });
    }
}