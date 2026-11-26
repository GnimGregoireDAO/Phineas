using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;

namespace Phineas.Application.Vehicles.Interfaces;

public interface IVehicleService
{
    Task<PagedResult<VehicleResponse>> SearchAsync(
        VehicleSearchCriteria criteria,
        CancellationToken cancellationToken);

    Task<VehicleResponse> GetAsync(
        Guid vehicleId,
        CancellationToken cancellationToken);

    Task<VehicleResponse> GetByQrCodeAsync(
        string qrCode,
        CancellationToken cancellationToken);

    Task<VehicleResponse> CreateAsync(
        SaveVehicleRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken);

    Task<VehicleResponse> UpdateAsync(
        Guid vehicleId,
        SaveVehicleRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken);

    Task DeleteAsync(
        Guid vehicleId,
        CancellationToken cancellationToken);
}
