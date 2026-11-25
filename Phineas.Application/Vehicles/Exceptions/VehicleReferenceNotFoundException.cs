namespace Phineas.Application.Vehicles.Exceptions;

/// <summary>Thrown when a make or model being merged does not exist.</summary>
public sealed class VehicleReferenceNotFoundException(string message) : Exception(message);
