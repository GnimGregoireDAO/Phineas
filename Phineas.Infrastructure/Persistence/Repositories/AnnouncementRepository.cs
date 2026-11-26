using Microsoft.EntityFrameworkCore;
using Phineas.Application.Announcements.DTOs;
using Phineas.Application.Announcements.Interfaces;
using Phineas.Application.Common.Models;
using Phineas.Domain.Entities;

namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class AnnouncementRepository(PhineasDbContext dbContext) : IAnnouncementRepository
{
    public Task<Announcement?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Announcements.SingleOrDefaultAsync(announcement => announcement.Id == id, cancellationToken);

    public async Task<PagedResult<Announcement>> ListAsync(
        AnnouncementSearchCriteria criteria,
        CancellationToken cancellationToken)
    {
        var page = criteria.Page.Normalize();
        var query = dbContext.Announcements.AsNoTracking();

        if (criteria.Status is { } status)
        {
            query = query.Where(announcement => announcement.Status == status);
        }

        if (criteria.VehicleId is { } vehicleId)
        {
            query = query.Where(announcement => announcement.VehicleId == vehicleId);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(announcement => announcement.UpdatedAt)
            .ThenBy(announcement => announcement.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Announcement>(items, page.Page, page.PageSize, totalCount);
    }

    public async Task AddAsync(Announcement announcement, CancellationToken cancellationToken)
    {
        dbContext.Announcements.Add(announcement);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Announcement announcement, CancellationToken cancellationToken)
    {
        if (dbContext.Entry(announcement).State == EntityState.Detached)
        {
            dbContext.Announcements.Update(announcement);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}