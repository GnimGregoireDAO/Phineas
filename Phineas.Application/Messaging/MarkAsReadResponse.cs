namespace Phineas.Application.Messaging;

public sealed record MarkAsReadResponse(
    Guid ConversationId,
    long LastReadSequence);
