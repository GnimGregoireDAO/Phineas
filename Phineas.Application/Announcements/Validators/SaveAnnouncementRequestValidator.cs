using FluentValidation;
using Phineas.Application.Announcements.DTOs;

namespace Phineas.Application.Announcements.Validators;

public sealed class SaveAnnouncementRequestValidator : AbstractValidator<SaveAnnouncementRequest>
{
    public SaveAnnouncementRequestValidator()
    {
        RuleFor(request => request.VehicleId).NotEmpty();
        RuleFor(request => request.Title).NotEmpty().MaximumLength(AnnouncementTextRules.TitleMaxLength);
        RuleFor(request => request.Description).NotEmpty().MaximumLength(AnnouncementTextRules.DescriptionMaxLength);
    }
}