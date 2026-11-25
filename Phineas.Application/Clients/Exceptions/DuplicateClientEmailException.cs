namespace Phineas.Application.Clients.Exceptions;

public sealed class DuplicateClientEmailException() : Exception("A client with this e-mail address already exists.");