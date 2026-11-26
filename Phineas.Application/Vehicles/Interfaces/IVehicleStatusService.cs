using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;

namespace Phineas.Application.Vehicles.Interfaces;

public interface IVehicleStatusService
{
    Task<VehicleResponse> ChangeStatusAsync(
        Guid vehicleId,
        ChangeVehicleStatusRequest request,
        Guid actorUserId,
        IReadOnlyCollection<string> actorRoles,
        CancellationToken cancellationToken);

    Task<PagedResult<VehicleStatusHistoryResponse>> GetHistoryAsync(
        Guid vehicleId,
        PageRequest page,
        CancellationToken cancellationToken);
}
