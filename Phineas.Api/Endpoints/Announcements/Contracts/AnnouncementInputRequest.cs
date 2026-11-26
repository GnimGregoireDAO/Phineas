using System.ComponentModel.DataAnnotations;

namespace Phineas.Api.Endpoints.Announcements.Contracts;

/// <summary>Payload used to create an announcement draft.</summary>
public sealed record AnnouncementInputRequest
{
    /// <summary>Vehicle the announcement describes.</summary>
    [Required]
    public Guid? VehicleId { get; init; }

    /// <summary>Announcement title.</summary>
    [Required]
    [MaxLength(200)]
    public string? Title { get; init; }

    /// <summary>Announcement text reviewed by staff.</summary>
    [Required]
    [MaxLength(5000)]
    public string? Description { get; init; }
}