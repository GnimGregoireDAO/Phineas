namespace Phineas.Application.Messaging;

public sealed class ConversationNotFoundException(string message)
    : Exception(message);
