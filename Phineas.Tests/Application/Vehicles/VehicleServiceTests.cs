using FluentAssertions;
using Moq;
using Phineas.Application.Common.Exceptions;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Exceptions;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Application.Vehicles.Services;
using Phineas.Application.Vehicles.Validators;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;

namespace Phineas.Tests.Application.Vehicles;

public sealed class VehicleServiceTests
{
    private readonly Mock<IVehicleRepository> repository = new();
    private readonly Mock<IVehicleDefectService> defectService = new();
    private readonly Mock<IVehicleReferenceService> referenceService = new();
    private static readonly Guid Actor = Guid.NewGuid();
    private static readonly Guid ReferenceMakeId = Guid.NewGuid();
    private static readonly Guid ReferenceModelId = Guid.NewGuid();

    private VehicleService CreateService()
    {
        referenceService
            .Setup(service => service.ResolveOrCreateAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ResolvedVehicleMakeModel(
                ReferenceMakeId,
                ReferenceModelId,
                "Honda",
                "Civic"));

        return new VehicleService(
            repository.Object,
            new SaveVehicleRequestValidator(),
            defectService.Object,
            referenceService.Object);
    }

    private static SaveVehicleRequest CreateRequest(
        string? vin = null,
        int year = 2022,
        int mileage = 1000) =>
        new("Honda", "Civic", year, mileage, vin, "Black", "Test vehicle");

    [Fact]
    public async Task CreateAsync_ValidRequest_AssignsOpaqueQrAndInitialStatus()
    {
        Vehicle? captured = null;
        repository
            .Setup(repo => repo.AddAsync(It.IsAny<Vehicle>(), It.IsAny<CancellationToken>()))
            .Callback<Vehicle, CancellationToken>((vehicle, _) => captured = vehicle)
            .Returns(Task.CompletedTask);

        var response = await CreateService().CreateAsync(CreateRequest(), Actor, CancellationToken.None);

        captured.Should().NotBeNull();
        captured!.Status.Should().Be(VehicleStatus.InInspection);
        captured.QrCode.Should().HaveLength(32).And.NotBeNullOrWhiteSpace();
        captured.QrCode.Should().NotContain("-");
        response.Status.Should().Be(VehicleStatus.InInspection);
        response.Id.Should().Be(captured.Id);
    }

    [Fact]
    public async Task CreateAsync_NormalizesOptionalFields()
    {
        Vehicle? captured = null;
        repository
            .Setup(repo => repo.AddAsync(It.IsAny<Vehicle>(), It.IsAny<CancellationToken>()))
            .Callback<Vehicle, CancellationToken>((vehicle, _) => captured = vehicle)
            .Returns(Task.CompletedTask);

        await CreateService().CreateAsync(
            CreateRequest(vin: "  hgcd5f7k0mr123456  "),
            Actor,
            CancellationToken.None);

        captured!.Vin.Should().Be("HGCD5F7K0MR123456");
        captured.Make.Should().Be("Honda");
    }

    [Fact]
    public async Task CreateAsync_DuplicateVin_Throws()
    {
        repository
            .Setup(repo => repo.VinExistsAsync(It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var action = () => CreateService().CreateAsync(
            CreateRequest(vin: "HGCD5F7K0MR123456"),
            Actor,
            CancellationToken.None);

        await action.Should().ThrowAsync<DuplicateVinException>();
        repository.Verify(repo => repo.AddAsync(It.IsAny<Vehicle>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(1800)]
    [InlineData(2100)]
    public async Task CreateAsync_InvalidYear_ThrowsValidation(int year)
    {
        var action = () => CreateService().CreateAsync(CreateRequest(year: year), Actor, CancellationToken.None);

        var exception = (await action.Should().ThrowAsync<RequestValidationException>()).Which;
        exception.Errors.Should().ContainKey("year");
    }

    [Fact]
    public async Task UpdateAsync_UnknownId_ThrowsNotFound()
    {
        repository
            .Setup(repo => repo.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehicle?)null);

        var action = () => CreateService().UpdateAsync(
            Guid.NewGuid(),
            CreateRequest(),
            Actor,
            CancellationToken.None);

        await action.Should().ThrowAsync<VehicleNotFoundException>();
    }

    [Fact]
    public async Task DeleteAsync_WithDependencies_Throws()
    {
        var vehicle = new Vehicle
        {
            Make = "Honda",
            Model = "Civic",
            QrCode = "qr-1"
        };
        repository
            .Setup(repo => repo.GetByIdAsync(vehicle.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehicle);
        repository
            .Setup(repo => repo.HasDependentRecordsAsync(vehicle.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var action = () => CreateService().DeleteAsync(vehicle.Id, CancellationToken.None);

        await action.Should().ThrowAsync<VehicleHasDependenciesException>();
        repository.Verify(repo => repo.DeleteAsync(It.IsAny<Vehicle>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SearchAsync_InvalidSort_ThrowsValidation()
    {
        var criteria = new VehicleSearchCriteria(
            null,
            null,
            "price",
            false,
            new PageRequest(1, 20));

        var action = () => CreateService().SearchAsync(criteria, CancellationToken.None);

        var exception = (await action.Should().ThrowAsync<RequestValidationException>()).Which;
        exception.Errors.Should().ContainKey("sortBy");
        repository.Verify(
            repo => repo.SearchAsync(It.IsAny<VehicleSearchCriteria>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
