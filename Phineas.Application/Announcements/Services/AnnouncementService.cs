using FluentValidation;
using Phineas.Application.Announcements.DTOs;
using Phineas.Application.Announcements.Exceptions;
using Phineas.Application.Announcements.Interfaces;
using Phineas.Application.Common.Models;
using Phineas.Application.Common.Validation;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Domain.Rules;

namespace Phineas.Application.Announcements.Services;

public sealed class AnnouncementService(
    IAnnouncementRepository repository,
    IVehicleRepository vehicles,
    IValidator<SaveAnnouncementRequest> saveValidator,
    IValidator<UpdateAnnouncementRequest> updateValidator,
    IValidator<PublishAnnouncementRequest> publishValidator) : IAnnouncementService
{
    public async Task<AnnouncementResponse> CreateDraftAsync(
        SaveAnnouncementRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        var normalized = request with
        {
            Title = request.Title?.Trim() ?? string.Empty,
            Description = request.Description?.Trim() ?? string.Empty
        };
        await saveValidator.ValidateOrThrowAsync(normalized, cancellationToken);

        if (await vehicles.GetByIdAsync(normalized.VehicleId, cancellationToken) is null)
        {
            throw new AnnouncementVehicleNotFoundException();
        }

        var now = DateTime.UtcNow;
        var announcement = new Announcement
        {
            VehicleId = normalized.VehicleId,
            CreatedByUserId = actorUserId,
            Title = normalized.Title,
            Description = normalized.Description,
            Status = AnnouncementStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now
        };

        await repository.AddAsync(announcement, cancellationToken);

        return ToResponse(announcement);
    }

    public async Task<AnnouncementResponse> UpdateDraftAsync(
        Guid id,
        UpdateAnnouncementRequest request,
        CancellationToken cancellationToken)
    {
        var normalized = new UpdateAnnouncementRequest(
            request.Title?.Trim() ?? string.Empty,
            request.Description?.Trim() ?? string.Empty);
        await updateValidator.ValidateOrThrowAsync(normalized, cancellationToken);

        var announcement = await LoadAsync(id, cancellationToken);

        if (!AnnouncementRules.CanEdit(announcement.Status))
        {
            throw new InvalidAnnouncementStateException();
        }

        announcement.Title = normalized.Title;
        announcement.Description = normalized.Description;
        announcement.UpdatedAt = DateTime.UtcNow;
        await repository.UpdateAsync(announcement, cancellationToken);

        return ToResponse(announcement);
    }

    public async Task<AnnouncementResponse> GetAsync(Guid id, CancellationToken cancellationToken) =>
        ToResponse(await LoadAsync(id, cancellationToken));

    public async Task<PagedResult<AnnouncementResponse>> ListAsync(
        AnnouncementSearchCriteria criteria,
        CancellationToken cancellationToken)
    {
        var result = await repository.ListAsync(criteria, cancellationToken);

        return result.Map(ToResponse);
    }

    public async Task<AnnouncementResponse> PublishAsync(
        Guid id,
        PublishAnnouncementRequest request,
        CancellationToken cancellationToken)
    {
        await publishValidator.ValidateOrThrowAsync(request, cancellationToken);

        var announcement = await LoadAsync(id, cancellationToken);
        var now = DateTime.UtcNow;
        Transition(announcement, AnnouncementStatus.Published, now);
        announcement.PublishedAt = now;
        await repository.UpdateAsync(announcement, cancellationToken);

        return ToResponse(announcement);
    }

    public async Task<AnnouncementResponse> ArchiveAsync(Guid id, CancellationToken cancellationToken)
    {
        var announcement = await LoadAsync(id, cancellationToken);
        Transition(announcement, AnnouncementStatus.Archived, DateTime.UtcNow);
        await repository.UpdateAsync(announcement, cancellationToken);

        return ToResponse(announcement);
    }

    private async Task<Announcement> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        await repository.GetByIdAsync(id, cancellationToken) ?? throw new AnnouncementNotFoundException();

    private static void Transition(Announcement announcement, AnnouncementStatus target, DateTime now)
    {
        if (!AnnouncementRules.CanTransition(announcement.Status, target))
        {
            throw new InvalidAnnouncementStateException();
        }

        announcement.Status = target;
        announcement.UpdatedAt = now;
    }

    private static DateTimeOffset ToUtc(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static AnnouncementResponse ToResponse(Announcement announcement) =>
        new(
            announcement.Id,
            announcement.VehicleId,
            announcement.CreatedByUserId,
            announcement.Title,
            announcement.Description,
            announcement.Status,
            ToUtc(announcement.CreatedAt),
            ToUtc(announcement.UpdatedAt),
            announcement.PublishedAt is { } publishedAt ? ToUtc(publishedAt) : null);
}