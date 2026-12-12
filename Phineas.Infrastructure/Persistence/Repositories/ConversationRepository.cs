using Microsoft.EntityFrameworkCore;
using Phineas.Application.Messaging;
using Phineas.Domain.Entities;

namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class ConversationRepository(
    PhineasDbContext dbContext) : IConversationRepository
{
    public Task<Conversation?> GetByIdAsync(
        Guid conversationId,
        CancellationToken cancellationToken) =>
        dbContext.Conversations
            .AsNoTracking()
            .SingleOrDefaultAsync(
                conversation => conversation.Id == conversationId,
                cancellationToken);

    public Task<Conversation?> GetByParticipantsAsync(
        Guid userOneId,
        Guid userTwoId,
        CancellationToken cancellationToken)
    {
        var (firstId, secondId) =
            NormalizeParticipants(userOneId, userTwoId);

        return dbContext.Conversations
            .AsNoTracking()
            .SingleOrDefaultAsync(
                conversation =>
                    conversation.UserOneId == firstId &&
                    conversation.UserTwoId == secondId,
                cancellationToken);
    }

    public async Task<(Conversation Conversation, bool WasCreated)>
        GetOrCreateAsync(
        Guid firstUserId,
        Guid secondUserId,
        CancellationToken cancellationToken)
    {
        var (userOneId, userTwoId) =
            NormalizeParticipants(firstUserId, secondUserId);

        var conversationId = Guid.NewGuid();
        var createdAt = DateTimeOffset.UtcNow;

        var affectedRows =
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO conversations
                (id, user_one_id, user_two_id,
                 created_at, last_message_sequence)
            VALUES
                ({conversationId}, {userOneId}, {userTwoId},
                 {createdAt}, 0)
            ON CONFLICT (user_one_id, user_two_id)
            DO NOTHING
            """,
            cancellationToken);

        var conversation = await GetByParticipantsAsync(
            userOneId,
            userTwoId,
            cancellationToken)
            ?? throw new InvalidOperationException(
                "The conversation could not be retrieved.");

        return (conversation, affectedRows == 1);
    }

    public async Task<(
        IReadOnlyList<ConversationResponse> Items,
        int TotalCount)> ListByUserAsync(
            Guid userId,
            int page,
            int pageSize,
            CancellationToken cancellationToken)
    {
        var query = dbContext.Conversations
            .AsNoTracking()
            .Where(conversation =>
                conversation.UserOneId == userId ||
                conversation.UserTwoId == userId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(conversation =>
                conversation.Messages
                    .Max(message => (DateTimeOffset?)message.CreatedAt)
                    ?? conversation.CreatedAt)
            .ThenBy(conversation => conversation.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(conversation => new ConversationResponse(
                conversation.Id,

                conversation.UserOneId == userId
                    ? conversation.UserTwoId
                    : conversation.UserOneId,

                conversation.UserOneId == userId
                    ? conversation.UserTwo.DisplayName
                    : conversation.UserOne.DisplayName,

                conversation.CreatedAt,

                conversation.Messages
                    .OrderByDescending(message => message.SequenceNumber)
                    .Select(message => new MessageResponse(
                        message.Id,
                        message.ConversationId,
                        message.SenderId,
                        message.Content,
                        message.CreatedAt,
                        message.SequenceNumber))
                    .FirstOrDefault(),

                conversation.ReadStates
                    .Where(state => state.UserId == userId)
                    .Select(state => state.LastReadSequence)
                    .FirstOrDefault(),

                conversation.Messages.Count(message =>
                    message.SenderId != userId &&
                    message.SequenceNumber >
                        conversation.ReadStates
                            .Where(state => state.UserId == userId)
                            .Select(state => state.LastReadSequence)
                            .FirstOrDefault())
            ))
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<ConversationReadState?> GetReadStateAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken) =>
        dbContext.ConversationReadStates
            .AsNoTracking()
            .SingleOrDefaultAsync(
                state =>
                    state.ConversationId == conversationId &&
                    state.UserId == userId,
                cancellationToken);

    public async Task<long> MarkAsReadAsync(
        Guid conversationId,
        Guid userId,
        long lastReadSequence,
        CancellationToken cancellationToken)
    {
        var conversation = await GetByIdAsync(
            conversationId,
            cancellationToken);

        if (conversation is null ||
            (conversation.UserOneId != userId &&
             conversation.UserTwoId != userId))
        {
            throw new ConversationNotFoundException(
                "The conversation was not found.");
        }

        if (lastReadSequence < 0 ||
            lastReadSequence > conversation.LastMessageSequence)
        {
            throw new ArgumentOutOfRangeException(
                nameof(lastReadSequence));
        }

        var updatedAt = DateTimeOffset.UtcNow;

        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO conversation_read_states
                (conversation_id, user_id,
                 last_read_sequence, updated_at)
            VALUES
                ({conversationId}, {userId},
                 {lastReadSequence}, {updatedAt})
            ON CONFLICT (conversation_id, user_id)
            DO UPDATE SET
                last_read_sequence = GREATEST(
                    conversation_read_states.last_read_sequence,
                    EXCLUDED.last_read_sequence),
                updated_at = EXCLUDED.updated_at
            WHERE EXCLUDED.last_read_sequence >
                conversation_read_states.last_read_sequence
            """,
            cancellationToken);

        var state = await GetReadStateAsync(
            conversationId,
            userId,
            cancellationToken);

        return state?.LastReadSequence
            ?? throw new InvalidOperationException(
                "The read state could not be retrieved.");
    }

    private static (Guid FirstId, Guid SecondId)
        NormalizeParticipants(Guid firstId, Guid secondId)
    {
        if (firstId == Guid.Empty || secondId == Guid.Empty)
        {
            throw new ArgumentException(
                "Participant identifiers cannot be empty.");
        }

        if (firstId == secondId)
        {
            throw new ArgumentException(
                "A user cannot create a conversation with themselves.");
        }

        return firstId.CompareTo(secondId) < 0
            ? (firstId, secondId)
            : (secondId, firstId);
    }
}
