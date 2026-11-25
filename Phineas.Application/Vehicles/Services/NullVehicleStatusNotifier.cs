using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;

namespace Phineas.Application.Vehicles.Services;

/// <summary>
/// Default notifier used until the SignalR hub replaces it. It deliberately
/// does nothing so a missing real-time transport never breaks a status change.
/// </summary>
internal sealed class NullVehicleStatusNotifier : IVehicleStatusNotifier
{
    public Task NotifyAsync(
        VehicleStatusChangedEvent evt,
        CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
