using FluentValidation;
using Phineas.Application.Listings.DTOs;

namespace Phineas.Application.Listings.Validators;

public sealed class GenerateListingRequestValidator : AbstractValidator<GenerateListingRequest>
{
    public const int ToneMaxLength = 50;

    public GenerateListingRequestValidator()
    {
        RuleFor(request => request.VehicleId).NotEmpty();

        RuleFor(request => request.Language)
            .Must(language => language is null || ListingLanguages.IsSupported(language))
            .WithMessage("Language must be fr, en or es.");

        RuleFor(request => request.Tone).MaximumLength(ToneMaxLength);
    }
}