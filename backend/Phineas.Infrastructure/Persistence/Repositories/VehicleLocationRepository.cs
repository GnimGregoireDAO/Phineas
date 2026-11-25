using Microsoft.EntityFrameworkCore;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;

namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class VehicleLocationRepository(PhineasDbContext dbContext)
    : IVehicleLocationRepository
{
    public async Task<Vehicle?> FindVehicleAtSpotAsync(
        Guid siteId,
        Domain.Enums.ParkingZone zone,
        string aisle,
        int row,
        int position,
        Guid? excludeVehicleId,
        CancellationToken cancellationToken) =>
        await dbContext.Vehicles.AsNoTracking()
            .FirstOrDefaultAsync(
                vehicle => vehicle.SiteId == siteId &&
                           vehicle.Zone == zone &&
                           vehicle.Aisle == aisle &&
                           vehicle.Row == row &&
                           vehicle.Position == position &&
                           (!excludeVehicleId.HasValue || vehicle.Id != excludeVehicleId.Value),
                cancellationToken);

    public async Task<Site?> GetSiteByIdAsync(Guid siteId, CancellationToken cancellationToken) =>
        await dbContext.Sites.FirstOrDefaultAsync(site => site.Id == siteId, cancellationToken);

    public async Task<IReadOnlyList<SiteResponse>> GetSitesAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Sites.AsNoTracking()
            .Where(site => site.IsActive)
            .OrderBy(site => site.Name)
            .Select(site => new SiteResponse(site.Id, site.Code, site.Name, site.IsActive))
            .ToListAsync(cancellationToken);

    public async Task AddHistoryAsync(
        VehicleLocationHistory history,
        CancellationToken cancellationToken)
    {
        await dbContext.VehicleLocationHistory.AddAsync(history, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<VehicleLocationHistoryEntry>> GetHistoryAsync(
        Guid vehicleId,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        var normalized = page.Normalize();

        var query = dbContext.VehicleLocationHistory
            .AsNoTracking()
            .Where(entry => entry.VehicleId == vehicleId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(entry => entry.ChangedAt)
            .ThenBy(entry => entry.Id)
            .Skip(normalized.Skip)
            .Take(normalized.PageSize)
            .Select(entry => new VehicleLocationHistoryEntry(
                entry.Id,
                entry.VehicleId,
                entry.PreviousZone,
                entry.NewZone,
                entry.PreviousCallNumber,
                entry.NewCallNumber,
                entry.ChangedById,
                entry.ChangedByUser.DisplayName,
                entry.ChangedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<VehicleLocationHistoryEntry>(
            items,
            normalized.Page,
            normalized.PageSize,
            totalCount);
    }
}
