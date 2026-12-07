
namespace Phineas.Application.Messaging;

public sealed record MessageResponse(
    Guid Id,
    Guid ConversationId,
    Guid SenderId,
    string Content,
    DateTimeOffset CreatedAt,
    long SequenceNumber
);