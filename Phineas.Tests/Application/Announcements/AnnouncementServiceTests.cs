using FluentAssertions;
using Moq;
using Phineas.Application.Announcements.DTOs;
using Phineas.Application.Announcements.Exceptions;
using Phineas.Application.Announcements.Interfaces;
using Phineas.Application.Announcements.Services;
using Phineas.Application.Announcements.Validators;
using Phineas.Application.Common.Exceptions;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;

namespace Phineas.Tests.Application.Announcements;

public sealed class AnnouncementServiceTests
{
    private readonly Mock<IAnnouncementRepository> repository = new();
    private readonly Mock<IVehicleRepository> vehicles = new();
    private readonly Guid vehicleId = Guid.NewGuid();
    private readonly Guid actorUserId = Guid.NewGuid();

    public AnnouncementServiceTests()
    {
        vehicles
            .Setup(r => r.GetByIdAsync(vehicleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Vehicle { Make = "Honda", Model = "Civic", QrCode = "QR-TEST" });
    }

    [Fact]
    public async Task CreateDraftAsync_ValidRequest_SavesTrimmedDraftForActor()
    {
        Announcement? saved = null;
        repository
            .Setup(r => r.AddAsync(It.IsAny<Announcement>(), It.IsAny<CancellationToken>()))
            .Callback<Announcement, CancellationToken>((announcement, _) => saved = announcement)
            .Returns(Task.CompletedTask);

        var response = await CreateService().CreateDraftAsync(
            new SaveAnnouncementRequest(vehicleId, "  Honda Civic 2022 ", " Berline fiable. "),
            actorUserId,
            CancellationToken.None);

        saved!.Status.Should().Be(AnnouncementStatus.Draft);
        saved.CreatedByUserId.Should().Be(actorUserId);
        saved.Title.Should().Be("Honda Civic 2022");
        response.Description.Should().Be("Berline fiable.");
        response.PublishedAt.Should().BeNull();
    }

    [Fact]
    public async Task CreateDraftAsync_UnknownVehicle_Throws()
    {
        var act = () => CreateService().CreateDraftAsync(
            new SaveAnnouncementRequest(Guid.NewGuid(), "Titre", "Texte"),
            actorUserId,
            CancellationToken.None);

        await act.Should().ThrowAsync<AnnouncementVehicleNotFoundException>();
        repository.Verify(r => r.AddAsync(It.IsAny<Announcement>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateDraftAsync_PublishedAnnouncement_ThrowsConflict()
    {
        var announcement = Existing(AnnouncementStatus.Published);

        var act = () => CreateService().UpdateDraftAsync(
            announcement.Id,
            new UpdateAnnouncementRequest("Nouveau titre", "Nouveau texte"),
            CancellationToken.None);

        await act.Should().ThrowAsync<InvalidAnnouncementStateException>();
        repository.Verify(r => r.UpdateAsync(It.IsAny<Announcement>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PublishAsync_ReviewedDraft_PublishesWithTimestamp()
    {
        var announcement = Existing(AnnouncementStatus.Draft);

        var response = await CreateService().PublishAsync(
            announcement.Id,
            new PublishAnnouncementRequest(true),
            CancellationToken.None);

        response.Status.Should().Be(AnnouncementStatus.Published);
        response.PublishedAt.Should().NotBeNull();
        repository.Verify(r => r.UpdateAsync(announcement, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PublishAsync_NotReviewed_ThrowsValidationError()
    {
        var announcement = Existing(AnnouncementStatus.Draft);

        var act = () => CreateService().PublishAsync(
            announcement.Id,
            new PublishAnnouncementRequest(false),
            CancellationToken.None);

        var exception = (await act.Should().ThrowAsync<RequestValidationException>()).Which;
        exception.Errors.Should().ContainKey("reviewed");
        announcement.Status.Should().Be(AnnouncementStatus.Draft);
    }

    [Fact]
    public async Task ArchiveAsync_AlreadyArchived_ThrowsConflict()
    {
        var announcement = Existing(AnnouncementStatus.Archived);

        var act = () => CreateService().ArchiveAsync(announcement.Id, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidAnnouncementStateException>();
    }

    [Fact]
    public async Task GetAsync_Unknown_ThrowsNotFound()
    {
        var act = () => CreateService().GetAsync(Guid.NewGuid(), CancellationToken.None);

        await act.Should().ThrowAsync<AnnouncementNotFoundException>();
    }

    private Announcement Existing(AnnouncementStatus status)
    {
        var announcement = new Announcement
        {
            VehicleId = vehicleId,
            CreatedByUserId = actorUserId,
            Title = "Honda Civic 2022",
            Description = "Berline fiable.",
            Status = status,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        repository
            .Setup(r => r.GetByIdAsync(announcement.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(announcement);

        return announcement;
    }

    private AnnouncementService CreateService() =>
        new(
            repository.Object,
            vehicles.Object,
            new SaveAnnouncementRequestValidator(),
            new UpdateAnnouncementRequestValidator(),
            new PublishAnnouncementRequestValidator());
}