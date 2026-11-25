using Phineas.Domain.Enums;

namespace Phineas.Domain.Entities;

public class Announcement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VehicleId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public AnnouncementStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }

    public Vehicle Vehicle { get; set; } = null!;
    public AppUser CreatedByUser { get; set; } = null!;
}
