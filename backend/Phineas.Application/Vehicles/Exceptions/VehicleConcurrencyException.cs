namespace Phineas.Application.Vehicles.Exceptions;

/// <summary>Thrown when the vehicle changed in the database while the status was being applied.</summary>
public sealed class VehicleConcurrencyException(string message) : Exception(message);
