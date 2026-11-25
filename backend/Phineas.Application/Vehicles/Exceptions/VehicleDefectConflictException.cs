namespace Phineas.Application.Vehicles.Exceptions;

/// <summary>
/// Thrown when a defect operation conflicts with its recorded history: resolving
/// an already resolved defect, or editing one that is already resolved.
/// </summary>
public sealed class VehicleDefectConflictException(string message) : Exception(message);
