namespace Phineas.Application.Messaging;

public sealed record ConversationResponse(
    Guid Id,
    Guid RecipientId,
    string RecipientDisplayName,
    DateTimeOffset CreatedAt,
    MessageResponse? LastMessage,
    long LastReadSequence,
    int UnreadCount
);
