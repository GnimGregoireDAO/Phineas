using Phineas.Domain.Enums;

namespace Phineas.Application.Calling;

public sealed record CallResponse(
    Guid Id,
    Guid ConversationId,
    Guid CallerId,
    Guid RecipientId,
    CallType Type,
    CallStatus Status,
    CallTerminationReason? TerminationReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset RingingExpiresAt,
    DateTimeOffset? AcceptedAt,
    DateTimeOffset? ConnectedAt,
    bool CallerMediaConnected,
    bool RecipientMediaConnected,
    int MediaConnectionGeneration,
    DateTimeOffset? EndedAt,
    DateTimeOffset? ConnectionExpiresAt,
    DateTimeOffset? ReconnectionExpiresAt,
    DateTimeOffset? MissedCallReadAt,
    long DurationSeconds,
    DateTimeOffset ServerTime);
