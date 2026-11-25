using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Domain.Entities;

namespace Phineas.Application.Vehicles.Interfaces;

/// <summary>Persistence port for vehicle status changes and their audit history.</summary>
public interface IVehicleStatusRepository
{
    /// <summary>
    /// Applies the new status to the vehicle and writes one history row in a
    /// single <c>SaveChangesAsync</c> call.
    /// </summary>
    Task ChangeStatusAsync(
        Vehicle vehicle,
        Domain.Enums.VehicleStatus newStatus,
        Guid actorUserId,
        string? note,
        CancellationToken cancellationToken);

    /// <summary>Returns the change history of a vehicle, newest first.</summary>
    Task<PagedResult<VehicleStatusHistoryEntry>> GetHistoryAsync(
        Guid vehicleId,
        PageRequest page,
        CancellationToken cancellationToken);
}
