namespace Phineas.Application.Vehicles.Exceptions;

/// <summary>Thrown when a vehicle already exists for the supplied VIN.</summary>
public sealed class DuplicateVinException(string message) : Exception(message);
