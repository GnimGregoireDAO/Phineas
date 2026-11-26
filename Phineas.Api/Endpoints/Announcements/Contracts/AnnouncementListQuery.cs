using Phineas.Domain.Enums;

namespace Phineas.Api.Endpoints.Announcements.Contracts;

/// <summary>Query parameters of the announcement list.</summary>
public sealed record AnnouncementListQuery
{
    /// <summary>Restrict results to this status.</summary>
    public AnnouncementStatus? Status { get; init; }

    /// <summary>Restrict results to this vehicle.</summary>
    public Guid? VehicleId { get; init; }

    /// <summary>Page number, starting at 1.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Page size, clamped to 100.</summary>
    public int PageSize { get; init; } = 20;
}