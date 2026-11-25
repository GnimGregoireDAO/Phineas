using Phineas.Domain.Enums;

namespace Phineas.Application.Vehicles.DTOs;

/// <summary>Read model returned by the vehicle endpoints.</summary>
public sealed record VehicleResponse(
    Guid Id,
    string Make,
    string Model,
    int Year,
    int Mileage,
    string? Vin,
    string? Color,
    string? Description,
    VehicleStatus Status,
    string QrCode,
    Guid? MakeId = null,
    Guid? ModelId = null,
    IReadOnlyList<VehicleDefectResponse>? ActiveDefects = null);
