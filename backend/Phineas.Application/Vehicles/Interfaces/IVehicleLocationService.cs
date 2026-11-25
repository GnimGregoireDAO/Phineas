using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;

namespace Phineas.Application.Vehicles.Interfaces;

public interface IVehicleLocationService
{
    /// <summary>
    /// Parks a vehicle: validates the spot, rejects an occupied one, writes a history
    /// entry and returns the updated vehicle.
    /// </summary>
    Task<VehicleResponse> ChangeLocationAsync(
        Guid vehicleId,
        UpdateVehicleLocationRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken);

    Task<PagedResult<VehicleLocationHistoryResponse>> GetHistoryAsync(
        Guid vehicleId,
        PageRequest page,
        CancellationToken cancellationToken);
}
