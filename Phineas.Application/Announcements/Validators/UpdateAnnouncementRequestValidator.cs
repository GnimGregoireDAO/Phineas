using FluentValidation;
using Phineas.Application.Announcements.DTOs;

namespace Phineas.Application.Announcements.Validators;

public sealed class UpdateAnnouncementRequestValidator : AbstractValidator<UpdateAnnouncementRequest>
{
    public UpdateAnnouncementRequestValidator()
    {
        RuleFor(request => request.Title).NotEmpty().MaximumLength(AnnouncementTextRules.TitleMaxLength);
        RuleFor(request => request.Description).NotEmpty().MaximumLength(AnnouncementTextRules.DescriptionMaxLength);
    }
}