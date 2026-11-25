using Phineas.Application.Vehicles.DTOs;

namespace Phineas.Application.Vehicles.Interfaces;

/// <summary>Publishes committed vehicle status changes to real-time clients.</summary>
public interface IVehicleStatusNotifier
{
    Task NotifyAsync(
        VehicleStatusChangedEvent evt,
        CancellationToken cancellationToken);
}
