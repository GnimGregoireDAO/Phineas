using Phineas.Application.Vehicles.DTOs;

namespace Phineas.Application.Vehicles.Interfaces;

public interface IVehicleDescriptionService
{
    Task<VehicleDescriptionResponse> GetAsync(Guid vehicleId, string? language, CancellationToken cancellationToken);
}