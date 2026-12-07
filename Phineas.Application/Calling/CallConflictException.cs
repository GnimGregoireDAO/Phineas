namespace Phineas.Application.Calling;

public sealed class CallConflictException(string message)
    : Exception(message)
{
}
