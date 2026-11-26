using Phineas.Application.Announcements.DTOs;
using Phineas.Application.Common.Models;
using Phineas.Domain.Entities;

namespace Phineas.Application.Announcements.Interfaces;

public interface IAnnouncementRepository
{
    Task<Announcement?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<Announcement>> ListAsync(AnnouncementSearchCriteria criteria, CancellationToken cancellationToken);

    Task AddAsync(Announcement announcement, CancellationToken cancellationToken);

    Task UpdateAsync(Announcement announcement, CancellationToken cancellationToken);
}