using System.ComponentModel.DataAnnotations;

namespace Phineas.Api.Endpoints.Announcements.Contracts;

/// <summary>Payload used to edit an announcement draft.</summary>
public sealed record AnnouncementUpdateInputRequest
{
    /// <summary>Announcement title.</summary>
    [Required]
    [MaxLength(200)]
    public string? Title { get; init; }

    /// <summary>Announcement text reviewed by staff.</summary>
    [Required]
    [MaxLength(5000)]
    public string? Description { get; init; }
}