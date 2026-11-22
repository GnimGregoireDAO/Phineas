namespace Phineas.Application.Users.Exceptions;

public sealed class UserNotFoundException(string message) : Exception(message);