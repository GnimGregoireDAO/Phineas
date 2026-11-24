using Microsoft.AspNetCore.SignalR;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;

namespace Phineas.Api.Hubs;

/// <summary>
/// Publishes committed status changes to every connected dashboard.
/// The payload is deliberately minimal: a VIN, a display name or a note would
/// leak data to clients that may not be allowed to see it.
/// </summary>
internal sealed class SignalRVehicleStatusNotifier(IHubContext<VehicleStatusHub> hub)
    : IVehicleStatusNotifier
{
    public async Task NotifyAsync(
        VehicleStatusChangedEvent evt,
        CancellationToken cancellationToken)
    {
        await hub.Clients.All.SendAsync(
            "VehicleStatusChanged",
            new { evt.VehicleId, evt.PreviousStatus, evt.NewStatus, evt.ChangedAt },
            cancellationToken);
    }
}
