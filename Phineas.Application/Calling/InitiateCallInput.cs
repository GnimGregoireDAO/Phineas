using Phineas.Domain.Enums;

namespace Phineas.Application.Calling;

public sealed record InitiateCallInput(
    Guid ConversationId,
    CallType Type,
    Guid EndpointId);
