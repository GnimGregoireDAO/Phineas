using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;

namespace Phineas.Application.Vehicles.Services;

/// <summary>Reads the dealership reference data.</summary>
internal sealed class SiteService(IVehicleLocationRepository locationRepository)
    : ISiteService
{
    public async Task<IReadOnlyList<SiteResponse>> GetAsync(CancellationToken cancellationToken) =>
        await locationRepository.GetSitesAsync(cancellationToken);
}
