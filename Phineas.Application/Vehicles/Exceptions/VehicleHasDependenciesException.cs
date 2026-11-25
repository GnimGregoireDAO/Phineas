namespace Phineas.Application.Vehicles.Exceptions;

/// <summary>Thrown when a vehicle still has related records and cannot be deleted.</summary>
public sealed class VehicleHasDependenciesException(string message) : Exception(message);
