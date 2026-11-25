using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;

namespace Phineas.Application.Vehicles.Interfaces;

public interface IVehicleDefectService
{
    Task<PagedResult<VehicleDefectResponse>> GetHistoryAsync(
        Guid vehicleId,
        VehicleDefectFilter filter,
        CancellationToken cancellationToken);

    Task<VehicleDefectResponse> CreateAsync(
        Guid vehicleId,
        VehicleDefectInput input,
        Guid actorUserId,
        CancellationToken cancellationToken);

    Task<VehicleDefectResponse> UpdateAsync(
        Guid vehicleId,
        Guid defectId,
        VehicleDefectInput input,
        CancellationToken cancellationToken);

    Task<VehicleDefectResponse> ResolveAsync(
        Guid vehicleId,
        Guid defectId,
        Guid actorUserId,
        CancellationToken cancellationToken);

    /// <summary>Unpaged active defects of one vehicle, for the vehicle detail.</summary>
    Task<IReadOnlyList<VehicleDefectResponse>> GetActiveAsync(
        Guid vehicleId,
        CancellationToken cancellationToken);
}
