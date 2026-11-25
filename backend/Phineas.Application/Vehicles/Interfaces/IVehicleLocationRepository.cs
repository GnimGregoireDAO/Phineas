using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Domain.Entities;

namespace Phineas.Application.Vehicles.Interfaces;

public interface IVehicleLocationRepository
{
    /// <summary>
    /// Returns the vehicle occupying exactly this spot, if any: the filtered unique
    /// index is the hard guarantee, this read produces a readable 409.
    /// </summary>
    Task<Vehicle?> FindVehicleAtSpotAsync(
        Guid siteId,
        Domain.Enums.ParkingZone zone,
        string aisle,
        int row,
        int position,
        Guid? excludeVehicleId,
        CancellationToken cancellationToken);

    Task<Site?> GetSiteByIdAsync(Guid siteId, CancellationToken cancellationToken);

    Task AddHistoryAsync(VehicleLocationHistory history, CancellationToken cancellationToken);

    Task<IReadOnlyList<SiteResponse>> GetSitesAsync(CancellationToken cancellationToken);

    Task<PagedResult<VehicleLocationHistoryEntry>> GetHistoryAsync(
        Guid vehicleId,
        PageRequest page,
        CancellationToken cancellationToken);
}
