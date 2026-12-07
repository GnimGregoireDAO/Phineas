using Microsoft.EntityFrameworkCore;
using Phineas.Application.Messaging;
using Phineas.Domain.Entities;

namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class MessageRepository(
    PhineasDbContext dbContext) : IMessageRepository
{
    public async Task<Message> AddAsync(
        Guid conversationId,
        Guid senderId,
        string content,
        CancellationToken cancellationToken)
    {
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        var affectedRows =
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"""
                UPDATE conversations
                SET last_message_sequence = last_message_sequence + 1
                WHERE id = {conversationId}
                AND (
                    user_one_id = {senderId}
                    OR user_two_id = {senderId}
                )
                """,
                cancellationToken);

        if (affectedRows == 0)
        {
            throw new ConversationNotFoundException(
                "The conversation was not found.");
        }

        var sequenceNumber = await dbContext.Conversations
            .AsNoTracking()
            .Where(conversation =>
                conversation.Id == conversationId)
            .Select(conversation =>
                conversation.LastMessageSequence)
            .SingleAsync(cancellationToken);

        var message = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversationId,
            SenderId = senderId,
            Content = content,
            CreatedAt = DateTimeOffset.UtcNow,
            SequenceNumber = sequenceNumber
        };

        dbContext.Messages.Add(message);

        await dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return message;
    }

    public Task<Message?> GetByIdAsync(
        Guid messageId,
        CancellationToken cancellationToken) =>
        dbContext.Messages
            .AsNoTracking()
            .SingleOrDefaultAsync(
                message => message.Id == messageId,
                cancellationToken);

    public async Task<(
        IReadOnlyList<Message> Items,
        int TotalCount)> ListByConversationAsync(
            Guid conversationId,
            int page,
            int pageSize,
            CancellationToken cancellationToken)
    {
        var query = dbContext.Messages
            .AsNoTracking()
            .Where(message =>
                message.ConversationId == conversationId);

        var totalCount =
            await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(message =>
                message.SequenceNumber)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<Message?> GetLastMessageAsync(
        Guid conversationId,
        CancellationToken cancellationToken) =>
        dbContext.Messages
            .AsNoTracking()
            .Where(message =>
                message.ConversationId == conversationId)
            .OrderByDescending(message =>
                message.SequenceNumber)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<int> CountUnreadAsync(
        Guid conversationId,
        Guid userId,
        long lastReadSequence,
        CancellationToken cancellationToken) =>
        dbContext.Messages
            .AsNoTracking()
            .CountAsync(message =>
                message.ConversationId == conversationId &&
                message.SenderId != userId &&
                message.SequenceNumber > lastReadSequence,
                cancellationToken);
}
