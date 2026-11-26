namespace Phineas.Application.Vehicles.Exceptions;

/// <summary>Thrown when the requested status change does not follow the workflow.</summary>
public sealed class InvalidStatusTransitionException(string message) : Exception(message);
