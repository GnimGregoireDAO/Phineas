using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Exceptions;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Application.Vehicles.Services;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;

namespace Phineas.Tests.Application.Vehicles;

public sealed class VehicleStatusServiceTests
{
    private readonly Mock<IVehicleRepository> vehicleRepository = new();
    private readonly Mock<IVehicleStatusRepository> statusRepository = new();
    private readonly Mock<IVehicleStatusNotifier> notifier = new();

    private VehicleStatusService CreateService() =>
        new(
            vehicleRepository.Object,
            statusRepository.Object,
            notifier.Object,
            NullLogger<VehicleStatusService>.Instance);

    private static Vehicle VehicleIn(VehicleStatus status) => new()
    {
        Id = Guid.NewGuid(),
        Make = "Honda",
        Model = "Civic",
        Year = 2024,
        Mileage = 1000,
        Status = status,
        QrCode = "PHINEAS-TEST-QR"
    };

    [Fact]
    public async Task ChangeStatusAsync_UnknownVehicle_ThrowsNotFoundAndCallsNothing()
    {
        vehicleRepository
            .Setup(repo => repo.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehicle?)null);

        var action = () => CreateService().ChangeStatusAsync(
            Guid.NewGuid(),
            new ChangeVehicleStatusRequest(VehicleStatus.Cleaning, null),
            Guid.NewGuid(),
            [UserRoleNames.MechanicPreparer],
            CancellationToken.None);

        await action.Should().ThrowAsync<VehicleNotFoundException>();
        statusRepository.Verify(
            repo => repo.ChangeStatusAsync(
                It.IsAny<Vehicle>(),
                It.IsAny<VehicleStatus>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        notifier.Verify(
            repo => repo.NotifyAsync(It.IsAny<VehicleStatusChangedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ChangeStatusAsync_InvalidTransition_ThrowsAndDoesNotWrite()
    {
        var vehicle = VehicleIn(VehicleStatus.InInspection);
        vehicleRepository
            .Setup(repo => repo.GetByIdAsync(vehicle.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehicle);

        var action = () => CreateService().ChangeStatusAsync(
            vehicle.Id,
            new ChangeVehicleStatusRequest(VehicleStatus.Sold, null),
            Guid.NewGuid(),
            [UserRoleNames.Director],
            CancellationToken.None);

        await action.Should().ThrowAsync<InvalidStatusTransitionException>();
        statusRepository.Verify(
            repo => repo.ChangeStatusAsync(
                It.IsAny<Vehicle>(),
                It.IsAny<VehicleStatus>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        notifier.Verify(
            repo => repo.NotifyAsync(It.IsAny<VehicleStatusChangedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ChangeStatusAsync_SameStatus_Throws()
    {
        var vehicle = VehicleIn(VehicleStatus.Available);
        vehicleRepository
            .Setup(repo => repo.GetByIdAsync(vehicle.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehicle);

        var action = () => CreateService().ChangeStatusAsync(
            vehicle.Id,
            new ChangeVehicleStatusRequest(VehicleStatus.Available, null),
            Guid.NewGuid(),
            [UserRoleNames.SalesAdvisor],
            CancellationToken.None);

        await action.Should().ThrowAsync<InvalidStatusTransitionException>();
    }

    [Fact]
    public async Task ChangeStatusAsync_RoleCannotSetTarget_ThrowsForbidden()
    {
        var vehicle = VehicleIn(VehicleStatus.Available);
        vehicleRepository
            .Setup(repo => repo.GetByIdAsync(vehicle.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehicle);

        var action = () => CreateService().ChangeStatusAsync(
            vehicle.Id,
            new ChangeVehicleStatusRequest(VehicleStatus.Reserved, null),
            Guid.NewGuid(),
            [UserRoleNames.MechanicPreparer],
            CancellationToken.None);

        await action.Should().ThrowAsync<StatusChangeForbiddenException>();
        statusRepository.Verify(
            repo => repo.ChangeStatusAsync(
                It.IsAny<Vehicle>(),
                It.IsAny<VehicleStatus>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ChangeStatusAsync_ActorWithSeveralRoles_IsAllowedWhenOneRoleMaySetTarget()
    {
        var vehicle = VehicleIn(VehicleStatus.Reserved);
        vehicleRepository
            .Setup(repo => repo.GetByIdAsync(vehicle.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehicle);
        statusRepository
            .Setup(repo => repo.ChangeStatusAsync(
                It.IsAny<Vehicle>(),
                It.IsAny<VehicleStatus>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        notifier
            .Setup(repo => repo.NotifyAsync(It.IsAny<VehicleStatusChangedEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var actorId = Guid.NewGuid();

        var response = await CreateService().ChangeStatusAsync(
            vehicle.Id,
            new ChangeVehicleStatusRequest(VehicleStatus.Sold, null),
            actorId,
            [UserRoleNames.MechanicPreparer, UserRoleNames.SalesAdvisor],
            CancellationToken.None);

        response.Status.Should().Be(VehicleStatus.Sold);
        statusRepository.Verify(
            repo => repo.ChangeStatusAsync(
                vehicle,
                VehicleStatus.Sold,
                actorId,
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ChangeStatusAsync_AllowedChange_WritesOnceThenNotifiesOnce()
    {
        var vehicle = VehicleIn(VehicleStatus.InInspection);
        var actorId = Guid.NewGuid();
        vehicleRepository
            .Setup(repo => repo.GetByIdAsync(vehicle.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehicle);
        statusRepository
            .Setup(repo => repo.ChangeStatusAsync(
                It.IsAny<Vehicle>(),
                It.IsAny<VehicleStatus>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        VehicleStatusChangedEvent? published = null;
        notifier
            .Setup(repo => repo.NotifyAsync(It.IsAny<VehicleStatusChangedEvent>(), It.IsAny<CancellationToken>()))
            .Callback<VehicleStatusChangedEvent, CancellationToken>((evt, _) => published = evt)
            .Returns(Task.CompletedTask);

        var response = await CreateService().ChangeStatusAsync(
            vehicle.Id,
            new ChangeVehicleStatusRequest(VehicleStatus.Cleaning, "  Wash scheduled  "),
            actorId,
            [UserRoleNames.MechanicPreparer],
            CancellationToken.None);

        response.Status.Should().Be(VehicleStatus.Cleaning);
        statusRepository.Verify(
            repo => repo.ChangeStatusAsync(
                vehicle,
                VehicleStatus.Cleaning,
                actorId,
                "Wash scheduled",
                It.IsAny<CancellationToken>()),
            Times.Once);
        notifier.Verify(
            repo => repo.NotifyAsync(It.IsAny<VehicleStatusChangedEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);
        published.Should().NotBeNull();
        published!.VehicleId.Should().Be(vehicle.Id);
        published.PreviousStatus.Should().Be(VehicleStatus.InInspection);
        published.NewStatus.Should().Be(VehicleStatus.Cleaning);
    }

    [Fact]
    public async Task ChangeStatusAsync_NotifierFails_RequestStillSucceeds()
    {
        var vehicle = VehicleIn(VehicleStatus.Cleaning);
        vehicleRepository
            .Setup(repo => repo.GetByIdAsync(vehicle.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehicle);
        statusRepository
            .Setup(repo => repo.ChangeStatusAsync(
                It.IsAny<Vehicle>(),
                It.IsAny<VehicleStatus>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        notifier
            .Setup(repo => repo.NotifyAsync(It.IsAny<VehicleStatusChangedEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SignalR is down."));

        var act = async () => await CreateService().ChangeStatusAsync(
            vehicle.Id,
            new ChangeVehicleStatusRequest(VehicleStatus.Available, null),
            Guid.NewGuid(),
            [UserRoleNames.MechanicPreparer],
            CancellationToken.None);

        var response = await act.Should().NotThrowAsync();
        response.Subject.Status.Should().Be(VehicleStatus.Available);
        statusRepository.Verify(
            repo => repo.ChangeStatusAsync(
                It.IsAny<Vehicle>(),
                It.IsAny<VehicleStatus>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ChangeStatusAsync_RepositoryFails_NotifierIsNotCalled()
    {
        var vehicle = VehicleIn(VehicleStatus.Cleaning);
        vehicleRepository
            .Setup(repo => repo.GetByIdAsync(vehicle.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehicle);
        statusRepository
            .Setup(repo => repo.ChangeStatusAsync(
                It.IsAny<Vehicle>(),
                It.IsAny<VehicleStatus>(),
                It.IsAny<Guid>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new VehicleConcurrencyException("concurrent"));

        var action = () => CreateService().ChangeStatusAsync(
            vehicle.Id,
            new ChangeVehicleStatusRequest(VehicleStatus.Available, null),
            Guid.NewGuid(),
            [UserRoleNames.MechanicPreparer],
            CancellationToken.None);

        await action.Should().ThrowAsync<VehicleConcurrencyException>();
        notifier.Verify(
            repo => repo.NotifyAsync(It.IsAny<VehicleStatusChangedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetHistoryAsync_UnknownVehicle_ThrowsNotFound()
    {
        vehicleRepository
            .Setup(repo => repo.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehicle?)null);

        var action = () => CreateService().GetHistoryAsync(
            Guid.NewGuid(),
            new PageRequest(1, 20),
            CancellationToken.None);

        await action.Should().ThrowAsync<VehicleNotFoundException>();
        statusRepository.Verify(
            repo => repo.GetHistoryAsync(
                It.IsAny<Guid>(),
                It.IsAny<PageRequest>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetHistoryAsync_MapsEntriesAndNormalizesPaging()
    {
        var vehicleId = Guid.NewGuid();
        vehicleRepository
            .Setup(repo => repo.GetByIdAsync(vehicleId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(VehicleIn(VehicleStatus.Available));
        // PageRequest is a record: the mock matches on value equality, so the
        // expectation uses the normalized page the service actually sends.
        statusRepository
            .Setup(repo => repo.GetHistoryAsync(vehicleId, It.Is<PageRequest>(page => page.Page == 2 && page.PageSize == 100), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<VehicleStatusHistoryEntry>(
                new VehicleStatusHistoryEntry[]
                {
                    new(
                        Guid.NewGuid(),
                        vehicleId,
                        VehicleStatus.InInspection,
                        VehicleStatus.Cleaning,
                        Guid.NewGuid(),
                        "Alex Taylor",
                        new DateTime(2026, 1, 2, 3, 0, 0, DateTimeKind.Utc),
                        "Note")
                },
                2,
                5,
                7));

        var result = await CreateService().GetHistoryAsync(
            vehicleId,
            new PageRequest(2, 500),
            CancellationToken.None);

        result.Page.Should().Be(2);
        result.PageSize.Should().Be(5);
        result.TotalCount.Should().Be(7);
        result.Items.Should().ContainSingle();
        var entry = result.Items[0];
        entry.ChangedByName.Should().Be("Alex Taylor");
        entry.Note.Should().Be("Note");
        entry.ChangedAt.Should().Be(new DateTimeOffset(2026, 1, 2, 3, 0, 0, TimeSpan.Zero));
    }
}
