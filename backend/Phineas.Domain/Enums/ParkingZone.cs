namespace Phineas.Domain.Enums;

/// <summary>
/// Where a vehicle is parked inside its site. This describes the **space**, which is
/// deliberately separate from <see cref="VehicleStatus"/>: « InInspection » says
/// where the process stands, not which aisle the car is in.
/// </summary>
public enum ParkingZone
{
    Showroom,
    FrontLot,
    BackLot,
    Workshop,
    Wash,
    Delivery,
    Customer
}
