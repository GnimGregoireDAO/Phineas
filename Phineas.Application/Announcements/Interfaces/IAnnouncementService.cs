using Phineas.Application.Announcements.DTOs;
using Phineas.Application.Common.Models;

namespace Phineas.Application.Announcements.Interfaces;

public interface IAnnouncementService
{
    Task<AnnouncementResponse> CreateDraftAsync(
        SaveAnnouncementRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken);

    Task<AnnouncementResponse> UpdateDraftAsync(
        Guid id,
        UpdateAnnouncementRequest request,
        CancellationToken cancellationToken);

    Task<AnnouncementResponse> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<AnnouncementResponse>> ListAsync(
        AnnouncementSearchCriteria criteria,
        CancellationToken cancellationToken);

    Task<AnnouncementResponse> PublishAsync(
        Guid id,
        PublishAnnouncementRequest request,
        CancellationToken cancellationToken);

    Task<AnnouncementResponse> ArchiveAsync(Guid id, CancellationToken cancellationToken);
}