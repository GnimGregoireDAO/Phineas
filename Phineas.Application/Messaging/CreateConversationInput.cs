namespace Phineas.Application.Messaging;

public sealed record CreateConversationInput(
    Guid RecipientId
);
