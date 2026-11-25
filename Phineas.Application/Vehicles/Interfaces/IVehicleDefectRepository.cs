using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Domain.Entities;

namespace Phineas.Application.Vehicles.Interfaces;

public interface IVehicleDefectRepository
{
    Task<VehicleDefect?> GetByIdAsync(
        Guid vehicleId,
        Guid defectId,
        CancellationToken cancellationToken);

    /// <summary>Reads one defect already flattened with the actor display names.</summary>
    Task<VehicleDefectEntry?> GetEntryByIdAsync(
        Guid vehicleId,
        Guid defectId,
        CancellationToken cancellationToken);

    /// <summary>Lists defects of one vehicle, newest first, active ones on top.</summary>
    Task<PagedResult<VehicleDefectEntry>> SearchAsync(
        VehicleDefectFilter filter,
        CancellationToken cancellationToken);

    Task AddAsync(
        VehicleDefect defect,
        CancellationToken cancellationToken);

    /// <summary>Persists an edit to category, severity or note.</summary>
    Task UpdateAsync(
        VehicleDefect defect,
        CancellationToken cancellationToken);

    /// <summary>Records the resolution: timestamp and resolving user.</summary>
    Task ResolveAsync(
        VehicleDefect defect,
        Guid resolvedById,
        CancellationToken cancellationToken);

    /// <summary>Active defects of a vehicle, used to enrich the vehicle detail.</summary>
    Task<IReadOnlyList<VehicleDefectEntry>> GetActiveAsync(
        Guid vehicleId,
        CancellationToken cancellationToken);
}
