namespace Phineas.Application.Vehicles.Exceptions;

/// <summary>Thrown when the requested defect does not exist for that vehicle.</summary>
public sealed class VehicleDefectNotFoundException(string message) : Exception(message);
