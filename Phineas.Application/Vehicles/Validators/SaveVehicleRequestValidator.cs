using System.Text.RegularExpressions;
using FluentValidation;
using Phineas.Application.Vehicles.DTOs;

namespace Phineas.Application.Vehicles.Validators;

/// <summary>Validates a <see cref="SaveVehicleRequest"/> before persistence.</summary>
public sealed class SaveVehicleRequestValidator : AbstractValidator<SaveVehicleRequest>
{
    private const int MinimumYear = 1886;
    private const int MaximumColorLength = 50;
    private const int MaximumDescriptionLength = 2000;
    private const int VinLength = 17;

    private static readonly Regex VinPattern =
        new("^[A-HJ-NPR-Z0-9]{17}$", RegexOptions.Compiled);

    public SaveVehicleRequestValidator()
    {
        RuleFor(request => request.Make)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(request => request.Model)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(request => request.Year)
            .InclusiveBetween(MinimumYear, DateTime.UtcNow.Year + 1);

        RuleFor(request => request.Mileage)
            .GreaterThanOrEqualTo(0);

        RuleFor(request => request.Vin)
            .Must(BeValidVin)
            .When(request => !string.IsNullOrWhiteSpace(request.Vin))
            .WithMessage(
                "The VIN must be exactly 17 characters from A-Z (excluding I, O and Q) and 0-9.");

        RuleFor(request => request.Color)
            .MaximumLength(MaximumColorLength);

        RuleFor(request => request.Description)
            .MaximumLength(MaximumDescriptionLength);
    }

    private static bool BeValidVin(string? vin)
    {
        var normalized = NormalizeVin(vin);

        return normalized is not null && VinPattern.IsMatch(normalized);
    }

    private static string? NormalizeVin(string? vin) =>
        string.IsNullOrWhiteSpace(vin) ? null : vin.Trim().ToUpperInvariant();
}
