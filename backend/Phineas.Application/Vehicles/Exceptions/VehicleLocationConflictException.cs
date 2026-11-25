namespace Phineas.Application.Vehicles.Exceptions;

/// <summary>Thrown when the requested spot is already occupied by another vehicle.</summary>
public sealed class VehicleLocationConflictException(string message) : Exception(message);
