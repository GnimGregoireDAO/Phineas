using FluentValidation;
using Phineas.Application.Transactions.DTOs;
using Phineas.Domain.Rules;

namespace Phineas.Application.Transactions.Validators;

public sealed class RejectTransactionRequestValidator : AbstractValidator<RejectTransactionRequest>
{
    public RejectTransactionRequestValidator()
    {
        RuleFor(request => request.Reason)
            .Must(reason => !string.IsNullOrWhiteSpace(reason))
            .WithMessage("A rejection reason is required.")
            .MaximumLength(TransactionDecisionRules.RejectionReasonMaxLength);
    }
}