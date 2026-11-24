using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Moq;
using Phineas.Api.Hubs;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Domain.Enums;

namespace Phineas.Tests.Api;

public sealed class SignalRVehicleStatusNotifierTests
{
    [Fact]
    public async Task NotifyAsync_PublishesOneMinimalEvent()
    {
        var proxy = new Mock<IClientProxy>();
        object?[]? published = null;

        proxy
            .Setup(proxyMock => proxyMock.SendCoreAsync(
                "VehicleStatusChanged",
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, object?[], CancellationToken>((_, args, _) => published = args)
            .Returns(Task.CompletedTask);

        var clients = new Mock<IHubClients>();
        clients.Setup(clientMock => clientMock.All).Returns(proxy.Object);

        var hub = new Mock<IHubContext<VehicleStatusHub>>();
        hub.Setup(hubMock => hubMock.Clients).Returns(clients.Object);

        var changedAt = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        var evt = new VehicleStatusChangedEvent(
            Guid.Parse("cf835658-654c-4bfb-904b-22a2c4b85231"),
            VehicleStatus.InInspection,
            VehicleStatus.Cleaning,
            changedAt);

        await new SignalRVehicleStatusNotifier(hub.Object).NotifyAsync(evt, CancellationToken.None);

        proxy.Verify(
            proxyMock => proxyMock.SendCoreAsync(
                "VehicleStatusChanged",
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        published.Should().NotBeNull();
        published!.Should().ContainSingle();

        // The payload must stay minimal: no VIN, no display name, no note.
        var payload = published[0];
        payload.GetType().GetProperties()
            .Select(property => property.Name)
            .OrderBy(name => name)
            .Should().Equal("ChangedAt", "NewStatus", "PreviousStatus", "VehicleId");

        var type = payload!.GetType();
        type.GetProperty("VehicleId")!.GetValue(payload).Should().Be(evt.VehicleId);
        type.GetProperty("PreviousStatus")!.GetValue(payload).Should().Be(VehicleStatus.InInspection);
        type.GetProperty("NewStatus")!.GetValue(payload).Should().Be(VehicleStatus.Cleaning);
        type.GetProperty("ChangedAt")!.GetValue(payload).Should().Be(changedAt);
    }
}
