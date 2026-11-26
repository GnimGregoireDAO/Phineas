namespace Phineas.Application.Announcements.DTOs;

public sealed record SaveAnnouncementRequest(Guid VehicleId, string Title, string Description);