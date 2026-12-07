namespace Phineas.Application.Messaging;

public sealed class MessagingAccessDeniedException(string message)
    : Exception(message);
