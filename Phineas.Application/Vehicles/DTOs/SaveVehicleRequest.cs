namespace Phineas.Application.Vehicles.DTOs;

/// <summary>
/// Payload used to create or update a vehicle. Mirrors the OpenAPI
/// <c>VehicleInput</c> contract.
/// </summary>
public sealed record SaveVehicleRequest(
    string Make,
    string Model,
    int Year,
    int Mileage,
    string? Vin,
    string? Color,
    string? Description);
