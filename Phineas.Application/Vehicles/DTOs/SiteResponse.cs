namespace Phineas.Application.Vehicles.DTOs;

/// <summary>Read model of a dealership.</summary>
public sealed record SiteResponse(
    Guid Id,
    string Code,
    string Name,
    bool IsActive);
