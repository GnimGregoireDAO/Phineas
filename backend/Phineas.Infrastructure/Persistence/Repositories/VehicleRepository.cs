using Microsoft.EntityFrameworkCore;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;

namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class VehicleRepository(
    PhineasDbContext dbContext) : IVehicleRepository
{
    public Task<Vehicle?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        dbContext.Vehicles.SingleOrDefaultAsync(
            v => v.Id == id,
            cancellationToken);

    public Task<Vehicle?> GetByQrCodeAsync(
        string qrCode,
        CancellationToken cancellationToken) =>
        dbContext.Vehicles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                v => v.QrCode == qrCode,
                cancellationToken);

    public Task<bool> VinExistsAsync(
        string vin,
        Guid? excludeVehicleId,
        CancellationToken cancellationToken) =>
        dbContext.Vehicles
            .AsNoTracking()
            .AnyAsync(
                v => v.Vin == vin &&
                     (!excludeVehicleId.HasValue ||
                      v.Id != excludeVehicleId.Value),
                cancellationToken);
    public async Task AddAsync(
        Vehicle vehicle,
        CancellationToken cancellationToken)
    {
        await dbContext.Vehicles.AddAsync(
            vehicle,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        Vehicle vehicle,
        CancellationToken cancellationToken)
    {
        dbContext.Vehicles.Update(vehicle);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Vehicle vehicle,
        CancellationToken cancellationToken)
    {
        dbContext.Vehicles.Remove(vehicle);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<Vehicle>> SearchAsync(
    VehicleSearchCriteria criteria,
    CancellationToken cancellationToken)
    {
        var query = dbContext.Vehicles.AsNoTracking();

        // Filtrer par statut
        if (criteria.Status.HasValue)
        {
            query = query.Where(v => v.Status == criteria.Status.Value);
        }

        // Recherche textuelle
        if (!string.IsNullOrWhiteSpace(criteria.Search))
        {
            var escaped = criteria.Search.Trim()
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");

            var pattern = $"%{escaped}%";

            query = query.Where(v =>
                EF.Functions.ILike(v.Make, pattern, "\\") ||
                EF.Functions.ILike(v.Model, pattern, "\\") ||
                EF.Functions.ILike(v.Vin!, pattern, "\\") ||
                EF.Functions.ILike(v.QrCode, pattern, "\\"));
        }

        // Tri
        var sortBy = criteria.SortBy?.ToLowerInvariant();

        query = (sortBy, criteria.Descending) switch
        {
            ("model", false) => query.OrderBy(v => v.Model),
            ("model", true) => query.OrderByDescending(v => v.Model),

            ("year", false) => query.OrderBy(v => v.Year),
            ("year", true) => query.OrderByDescending(v => v.Year),

            ("mileage", false) => query.OrderBy(v => v.Mileage),
            ("mileage", true) => query.OrderByDescending(v => v.Mileage),

            ("status", false) => query.OrderBy(v => v.Status),
            ("status", true) => query.OrderByDescending(v => v.Status),

            ("make", true) => query.OrderByDescending(v => v.Make),

            _ => query.OrderBy(v => v.Make)
        };

        // Ordre stable
        query = ((IOrderedQueryable<Vehicle>)query).ThenBy(v => v.Id);

        // Pagination
        var page = criteria.Page.Normalize();

        var totalCount = await query.CountAsync(cancellationToken);

        var vehicles = await query
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Vehicle>(
            vehicles,
            page.Page,
            page.PageSize,
            totalCount);
    }

    public async Task<bool> HasDependentRecordsAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        // Vérifier les historiques de statut
        if (await dbContext.VehicleStatusHistory
                .AnyAsync(h => h.VehicleId == id, cancellationToken))
        {
            return true;
        }

        // Vérifier les transactions
        if (await dbContext.Transactions
                .AnyAsync(t => t.VehicleId == id, cancellationToken))
        {
            return true;
        }

        // Vérifier les documents
        if (await dbContext.Documents
                .AnyAsync(d => d.VehicleId == id, cancellationToken))
        {
            return true;
        }

        // Vérifier les annonces
        if (await dbContext.Announcements
                .AnyAsync(a => a.VehicleId == id, cancellationToken))
        {
            return true;
        }

        return false;
    }

}