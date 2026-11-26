using FluentValidation;
using Phineas.Application.Vehicles.DTOs;

namespace Phineas.Application.Vehicles.Validators;

/// <summary>Validates a <see cref="VehicleDefectInput"/> before persistence.</summary>
public sealed class VehicleDefectInputValidator : AbstractValidator<VehicleDefectInput>
{
    private const int MaximumNoteLength = 2000;

    public VehicleDefectInputValidator()
    {
        RuleFor(input => input.Category)
            .IsInEnum();

        RuleFor(input => input.Severity)
            .IsInEnum();

        RuleFor(input => input.Note)
            .MaximumLength(MaximumNoteLength);
    }
}
