using Phineas.Domain.Enums;

namespace Phineas.Application.Announcements.DTOs;

public sealed record AnnouncementResponse(
    Guid Id,
    Guid VehicleId,
    Guid CreatedByUserId,
    string Title,
    string Description,
    AnnouncementStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? PublishedAt);