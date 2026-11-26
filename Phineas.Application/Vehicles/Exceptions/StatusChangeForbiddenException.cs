namespace Phineas.Application.Vehicles.Exceptions;

/// <summary>Thrown when none of the actor's roles may assign the target status.</summary>
public sealed class StatusChangeForbiddenException(string message) : Exception(message);
