using FluentAssertions;
using Moq;
using Phineas.Application.Dashboard.DTOs;
using Phineas.Application.Dashboard.Interfaces;
using Phineas.Application.Dashboard.Services;
using Phineas.Domain.Constants;
using Phineas.Domain.Enums;

namespace Phineas.Tests;

public class DashboardServiceTests
{
    private readonly Mock<IDashboardReadRepository> repository = new();

    private DashboardService CreateService() => new(repository.Object);

    private void SetupRepository(params StatusCount[] counts)
    {
        repository
            .Setup(repo => repo.CountVehiclesByStatusAsync(It.IsAny<IReadOnlyCollection<VehicleStatus>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(counts);
        repository
            .Setup(repo => repo.GetRecentChangesAsync(It.IsAny<IReadOnlyCollection<VehicleStatus>>(), 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
    }

    [Theory]
    [InlineData(UserRoleNames.Director)]
    [InlineData(UserRoleNames.SalesAdvisor)]
    public async Task GetSummary_DirectorOrSalesAdvisor_SeesEveryStatusWithZeroFill(string role)
    {
        SetupRepository(new StatusCount(VehicleStatus.Available, 3), new StatusCount(VehicleStatus.Sold, 1));

        var summary = await CreateService().GetSummaryAsync([role], CancellationToken.None);

        summary.VehiclesByStatus.Select(count => count.Status).Should().BeEquivalentTo(Enum.GetValues<VehicleStatus>());
        summary.VehiclesByStatus.Single(count => count.Status == VehicleStatus.Cleaning).Count.Should().Be(0);
        summary.TotalVehicles.Should().Be(4);
    }

    [Fact]
    public async Task GetSummary_Mechanic_IsLimitedToPreparationStatuses()
    {
        SetupRepository(new StatusCount(VehicleStatus.Cleaning, 2));

        var summary = await CreateService().GetSummaryAsync([UserRoleNames.MechanicPreparer], CancellationToken.None);

        VehicleStatus[] expected = [VehicleStatus.InInspection, VehicleStatus.Cleaning];
        summary.VehiclesByStatus.Select(count => count.Status).Should().BeEquivalentTo(expected);
        summary.TotalVehicles.Should().Be(2);
        repository.Verify(repo => repo.CountVehiclesByStatusAsync(
            It.Is<IReadOnlyCollection<VehicleStatus>>(statuses => statuses.SequenceEqual(expected)),
            It.IsAny<CancellationToken>()));
        repository.Verify(repo => repo.GetRecentChangesAsync(
            It.Is<IReadOnlyCollection<VehicleStatus>>(statuses => statuses.SequenceEqual(expected)),
            10,
            It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task GetSummary_NoRole_SeesNothing()
    {
        SetupRepository();

        var summary = await CreateService().GetSummaryAsync([], CancellationToken.None);

        summary.VehiclesByStatus.Should().BeEmpty();
        summary.TotalVehicles.Should().Be(0);
    }
}
