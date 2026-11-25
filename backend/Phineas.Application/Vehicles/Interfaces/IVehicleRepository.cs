using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Domain.Entities;

namespace Phineas.Application.Vehicles.Interfaces;

public interface IVehicleRepository
{
    Task<Vehicle?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<Vehicle?> GetByQrCodeAsync(
        string qrCode,
        CancellationToken cancellationToken);

    Task<Vehicle?> GetByCallNumberAsync(
        string callNumber,
        CancellationToken cancellationToken);

    Task<PagedResult<Vehicle>> SearchAsync(
        VehicleSearchCriteria criteria,
        CancellationToken cancellationToken);

    Task<bool> VinExistsAsync(
        string vin,
        Guid? excludeVehicleId,
        CancellationToken cancellationToken);

    Task AddAsync(
        Vehicle vehicle,
        CancellationToken cancellationToken);

    Task UpdateAsync(
        Vehicle vehicle,
        CancellationToken cancellationToken);

    Task<bool> HasDependentRecordsAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task DeleteAsync(
        Vehicle vehicle,
        CancellationToken cancellationToken);
}