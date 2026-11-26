using Phineas.Domain.Enums;

namespace Phineas.Domain.Rules;

public static class AnnouncementRules
{
    public static bool CanTransition(AnnouncementStatus current, AnnouncementStatus target) =>
        (current, target) switch
        {
            (AnnouncementStatus.Draft, AnnouncementStatus.Published) => true,
            (AnnouncementStatus.Draft, AnnouncementStatus.Archived) => true,
            (AnnouncementStatus.Published, AnnouncementStatus.Archived) => true,
            _ => false
        };

    public static bool CanEdit(AnnouncementStatus status) => status == AnnouncementStatus.Draft;
}