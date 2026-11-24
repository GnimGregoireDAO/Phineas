namespace Phineas.Application.Listings.DTOs;

public sealed record GenerateListingRequest(Guid VehicleId, string? Tone, string? Language);