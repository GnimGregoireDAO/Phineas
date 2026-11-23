namespace Phineas.Application.Vehicles.Exceptions;

/// <summary>Thrown when a vehicle cannot be found.</summary>
public sealed class VehicleNotFoundException(string message) : Exception(message);
