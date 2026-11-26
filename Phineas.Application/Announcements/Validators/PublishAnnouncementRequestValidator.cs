using FluentValidation;
using Phineas.Application.Announcements.DTOs;

namespace Phineas.Application.Announcements.Validators;

public sealed class PublishAnnouncementRequestValidator : AbstractValidator<PublishAnnouncementRequest>
{
    public PublishAnnouncementRequestValidator()
    {
        RuleFor(request => request.Reviewed)
            .Equal(true)
            .WithMessage("The text must be reviewed by a person before publication.");
    }
}