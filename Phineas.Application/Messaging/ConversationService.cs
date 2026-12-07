using Phineas.Application.Users.Interfaces;
using Phineas.Application.Users.Exceptions;
using Phineas.Domain.Entities;
using Phineas.Domain.Constants;

namespace Phineas.Application.Messaging;

internal sealed class ConversationService(
    IConversationRepository conversationRepository,
    IMessageRepository messageRepository,
    IAppUserRepository appUserRepository,
    IMessageNotifier messageNotifier)
    : IConversationService
{
    private const int MaxMessageLength = 4000;
    private const int MaxPageSize = 100;

    public async Task<ConversationResponse> CreateAsync(
        Guid currentUserId,
        CreateConversationInput input,
        CancellationToken cancellationToken)
    {
        if (currentUserId == input.RecipientId)
        {
            throw new ArgumentException(
                "A user cannot create a conversation with themselves.");
        }

        await EnsureEligibleUserAsync(
            currentUserId,
            cancellationToken);

        await EnsureEligibleUserAsync(
            input.RecipientId,
            cancellationToken);

        var (conversation, wasCreated) =
            await conversationRepository.GetOrCreateAsync(
                currentUserId,
                input.RecipientId,
                cancellationToken);

        if (wasCreated)
        {
            await messageNotifier.NotifyConversationCreatedAsync(
                input.RecipientId,
                conversation.Id,
                CancellationToken.None);
        }

        return await ToConversationResponseAsync(
            conversation,
            currentUserId,
            cancellationToken);
    }

    public async Task<ConversationResponse> GetByIdAsync(
        Guid currentUserId,
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        await EnsureEligibleUserAsync(
            currentUserId,
            cancellationToken);

        var conversation = await EnsureParticipantAsync(
            currentUserId,
            conversationId,
            cancellationToken);

        return await ToConversationResponseAsync(
            conversation,
            currentUserId,
            cancellationToken);
    }

    public async Task<(
        IReadOnlyList<ConversationResponse> Items,
        int TotalCount)> ListAsync(
            Guid currentUserId,
            int page,
            int pageSize,
            CancellationToken cancellationToken)
    {
        await EnsureEligibleUserAsync(
            currentUserId,
            cancellationToken);

        ValidatePagination(page, pageSize);

        return await conversationRepository.ListByUserAsync(
            currentUserId,
            page,
            pageSize,
            cancellationToken);
    }

    public async Task<(
        IReadOnlyList<MessagingUserResponse> Items,
        int TotalCount)> ListEligibleUsersAsync(
            Guid currentUserId,
            string? search,
            int page,
            int pageSize,
            CancellationToken cancellationToken)
    {
        await EnsureEligibleUserAsync(
            currentUserId,
            cancellationToken);

        ValidatePagination(page, pageSize);

        var users = await appUserRepository.ListAsync(
            cancellationToken);

        var normalizedSearch = search?.Trim();

        var eligibleUsers = users
            .Where(user =>
                user.Id != currentUserId &&
                IsEligibleUser(user))
            .Where(user =>
                string.IsNullOrWhiteSpace(normalizedSearch) ||
                user.DisplayName.Contains(
                    normalizedSearch,
                    StringComparison.OrdinalIgnoreCase))
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.Id)
            .ToList();

        var totalCount = eligibleUsers.Count;

        var items = eligibleUsers
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new MessagingUserResponse(
                user.Id,
                user.DisplayName))
            .ToArray();

        return (items, totalCount);
    }

    public async Task<(
        IReadOnlyList<MessageResponse> Items,
        int TotalCount)> GetMessagesAsync(
            Guid currentUserId,
            Guid conversationId,
            int page,
            int pageSize,
            CancellationToken cancellationToken)
    {
        await EnsureEligibleUserAsync(
            currentUserId,
            cancellationToken);

        await EnsureParticipantAsync(
            currentUserId,
            conversationId,
            cancellationToken);

        ValidatePagination(page, pageSize);

        var (items, totalCount) =
            await messageRepository.ListByConversationAsync(
                conversationId,
                page,
                pageSize,
                cancellationToken);

        return (
            items.Select(ToMessageResponse).ToList(),
            totalCount);
    }

    public async Task<MessageResponse> SendMessageAsync(
        Guid currentUserId,
        Guid conversationId,
        SendMessageInput input,
        CancellationToken cancellationToken)
    {
        await EnsureEligibleUserAsync(
            currentUserId,
            cancellationToken);

        var conversation = await EnsureParticipantAsync(
            currentUserId,
            conversationId,
            cancellationToken);

        var recipientId = conversation.UserOneId == currentUserId
            ? conversation.UserTwoId
            : conversation.UserOneId;

        await EnsureEligibleUserAsync(
            recipientId,
            cancellationToken);

        var content = ValidateMessageContent(input.Content);

        var message = await messageRepository.AddAsync(
            conversationId,
            currentUserId,
            content,
            cancellationToken);

        var response = ToMessageResponse(message);

        await messageNotifier.NotifyMessageReceivedAsync(
            recipientId,
            response,
            CancellationToken.None);

        return response;
    }

    public async Task<long> MarkAsReadAsync(
        Guid currentUserId,
        Guid conversationId,
        MarkAsReadInput input,
        CancellationToken cancellationToken)
    {
        await EnsureEligibleUserAsync(
            currentUserId,
            cancellationToken);

        await EnsureParticipantAsync(
            currentUserId,
            conversationId,
            cancellationToken);

        var lastReadSequence =
            await conversationRepository.MarkAsReadAsync(
                conversationId,
                currentUserId,
                input.LastReadSequence,
                cancellationToken);

        await messageNotifier.NotifyReadStateUpdatedAsync(
            currentUserId,
            conversationId,
            lastReadSequence,
            CancellationToken.None);

        return lastReadSequence;
    }

    private static void ValidatePagination(
        int page,
        int pageSize)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (pageSize < 1 || pageSize > MaxPageSize)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize));
        }

        if ((long)(page - 1) * pageSize > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }
    }

    private static string ValidateMessageContent(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException(
                "The message cannot be empty.");
        }

        if (content.Length > MaxMessageLength)
        {
            throw new ArgumentException(
                $"The message cannot exceed {MaxMessageLength} characters.");
        }

        return content.Trim();
    }

    private async Task<AppUser> EnsureEligibleUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await appUserRepository.GetByIdAsync(
            userId,
            cancellationToken);

        if (user is null)
        {
            throw new UserNotFoundException(
                "The user was not found.");
        }

        if (!IsEligibleUser(user))
        {
            throw new MessagingAccessDeniedException(
                "The user is not eligible for messaging.");
        }

        return user;
    }

    private static bool IsEligibleUser(AppUser user) =>
        user.IsActive && user.Roles.Any(role =>
            role.Name == UserRoleNames.Director ||
            role.Name == UserRoleNames.SalesAdvisor ||
            role.Name == UserRoleNames.MechanicPreparer);

    private async Task<Conversation> EnsureParticipantAsync(
        Guid currentUserId,
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var conversation =
            await conversationRepository.GetByIdAsync(
                conversationId,
                cancellationToken);

        if (conversation is null ||
            (conversation.UserOneId != currentUserId &&
             conversation.UserTwoId != currentUserId))
        {
            throw new ConversationNotFoundException(
                "The conversation was not found.");
        }

        return conversation;
    }

    private static MessageResponse ToMessageResponse(
        Message message) =>
        new(
            message.Id,
            message.ConversationId,
            message.SenderId,
            message.Content,
            message.CreatedAt,
            message.SequenceNumber);

    private async Task<ConversationResponse> ToConversationResponseAsync(
        Conversation conversation,
        Guid currentUserId,
        CancellationToken cancellationToken)
    {
        var recipientId = conversation.UserOneId == currentUserId
            ? conversation.UserTwoId
            : conversation.UserOneId;

        var recipient = await appUserRepository.GetByIdAsync(
            recipientId,
            cancellationToken)
            ?? throw new UserNotFoundException(
                "The recipient was not found.");

        var lastMessage = await messageRepository.GetLastMessageAsync(
            conversation.Id,
            cancellationToken);

        var readState = await conversationRepository.GetReadStateAsync(
            conversation.Id,
            currentUserId,
            cancellationToken);

        var lastReadSequence = readState?.LastReadSequence ?? 0;

        var unreadCount = await messageRepository.CountUnreadAsync(
            conversation.Id,
            currentUserId,
            lastReadSequence,
            cancellationToken);

        return new ConversationResponse(
            conversation.Id,
            recipientId,
            recipient.DisplayName,
            conversation.CreatedAt,
            lastMessage is null
                ? null
                : ToMessageResponse(lastMessage),
            lastReadSequence,
            unreadCount);
    }
}
