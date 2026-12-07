using Phineas.Domain.Enums;

namespace Phineas.Application.Calling;

public sealed record CallHistoryResponse(
    Guid Id,
    Guid ConversationId,
    Guid CallerId,
    Guid RecipientId,
    CallType Type,
    CallStatus Status,
    CallTerminationReason? TerminationReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ConnectedAt,
    DateTimeOffset? EndedAt,
    long DurationSeconds,
    bool IsMissedCallUnread);
