using FluentValidation;
using Phineas.Application.Clients.DTOs;

namespace Phineas.Application.Clients.Validators;

public sealed class SaveClientRequestValidator : AbstractValidator<SaveClientRequest>
{
    public const int NameMaxLength = 200;
    public const int EmailMaxLength = 254;
    public const int PhoneMaxLength = 30;
    public const int AddressMaxLength = 500;

    public SaveClientRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(NameMaxLength);

        RuleFor(request => request.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(EmailMaxLength);

        RuleFor(request => request.Phone)
            .MaximumLength(PhoneMaxLength)
            .Matches(@"^[0-9+\-(). ]+$")
            .When(request => request.Phone is not null);

        RuleFor(request => request.Address)
            .MaximumLength(AddressMaxLength);
    }
}