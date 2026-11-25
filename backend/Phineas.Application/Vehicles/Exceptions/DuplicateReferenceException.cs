namespace Phineas.Application.Vehicles.Exceptions;

/// <summary>Thrown when a reference entry already exists under another casing.</summary>
public sealed class DuplicateReferenceException(string message) : Exception(message);
