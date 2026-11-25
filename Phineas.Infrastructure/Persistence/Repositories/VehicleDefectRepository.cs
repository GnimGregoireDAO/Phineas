using Microsoft.EntityFrameworkCore;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using System.Linq.Expressions;


namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class VehicleDefectRepository(PhineasDbContext dbContext) : IVehicleDefectRepository
{
    /// <summary>
    /// Reusable projection: EF translates the expression tree (including the actor
    /// joins), so listing and single-read share one mapping.
    /// </summary>
    private static readonly Expression<Func<VehicleDefect, VehicleDefectEntry>> EntryProjection =
        defect => new VehicleDefectEntry(
            defect.Id,
            defect.VehicleId,
            defect.Category,
            defect.Severity,
            defect.Note,
            defect.ReportedById,
            defect.ReportedByUser.DisplayName,
            defect.ReportedAt,
            defect.ResolvedById,
            defect.ResolvedByUser != null ? defect.ResolvedByUser.DisplayName : null,
            defect.ResolvedAt);

    /// <summary>
    /// Loads a tracked defect: the caller mutates it (update or resolve) and the
    /// repository saves those changes.
    /// </summary>
    public async Task<VehicleDefect?> GetByIdAsync(
        Guid vehicleId,
        Guid defectId,
        CancellationToken cancellationToken) =>
        await dbContext.VehicleDefects.FirstOrDefaultAsync(
            defect => defect.VehicleId == vehicleId && defect.Id == defectId,
            cancellationToken);

    public async Task<VehicleDefectEntry?> GetEntryByIdAsync(
        Guid vehicleId,
        Guid defectId,
        CancellationToken cancellationToken) =>
        await dbContext.VehicleDefects
            .AsNoTracking()
            .Where(defect => defect.VehicleId == vehicleId && defect.Id == defectId)
            .Select(EntryProjection)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<PagedResult<VehicleDefectEntry>> SearchAsync(
        VehicleDefectFilter filter,
        CancellationToken cancellationToken)
    {
        var normalized = filter.Page.Normalize();

        var query = dbContext.VehicleDefects
            .AsNoTracking()
            .Where(defect => defect.VehicleId == filter.VehicleId);

        if (filter.Category.HasValue)
        {
            query = query.Where(defect => defect.Category == filter.Category.Value);
        }

        if (filter.Severity.HasValue)
        {
            query = query.Where(defect => defect.Severity == filter.Severity.Value);
        }

        query = filter.Status switch
        {
            DefectHistoryStatus.Active =>
                query.Where(defect => defect.ResolvedAt == null),
            DefectHistoryStatus.Resolved =>
                query.Where(defect => defect.ResolvedAt != null),
            _ => query
        };

        // Active defects first, then newest. Stable tie-breaker on the id.
        var ordered = query
            .OrderBy(defect => defect.ResolvedAt == null ? 0 : 1)
            .ThenByDescending(defect => defect.ReportedAt)
            .ThenBy(defect => defect.Id);

        var totalCount = await ordered.CountAsync(cancellationToken);

        var items = await ordered
            .Skip(normalized.Skip)
            .Take(normalized.PageSize)
            .Select(EntryProjection)
            .ToListAsync(cancellationToken);

        return new PagedResult<VehicleDefectEntry>(
            items,
            normalized.Page,
            normalized.PageSize,
            totalCount);
    }

    public async Task AddAsync(
        VehicleDefect defect,
        CancellationToken cancellationToken)
    {
        await dbContext.VehicleDefects.AddAsync(defect, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        VehicleDefect defect,
        CancellationToken cancellationToken)
    {
        dbContext.VehicleDefects.Update(defect);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ResolveAsync(
        VehicleDefect defect,
        Guid resolvedById,
        CancellationToken cancellationToken)
    {
        defect.ResolvedAt = DateTime.UtcNow;
        defect.ResolvedById = resolvedById;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<VehicleDefectEntry>> GetActiveAsync(
        Guid vehicleId,
        CancellationToken cancellationToken) =>
        await dbContext.VehicleDefects
            .AsNoTracking()
            .Where(defect => defect.VehicleId == vehicleId && defect.ResolvedAt == null)
            .OrderByDescending(defect => defect.Severity)
            .ThenByDescending(defect => defect.ReportedAt)
            .ThenBy(defect => defect.Id)
            .Select(EntryProjection)
            .ToListAsync(cancellationToken);
}
