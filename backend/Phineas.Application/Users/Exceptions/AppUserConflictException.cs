namespace Phineas.Application.Users.Exceptions;

public sealed class AppUserConflictException(string message) : Exception(message);
