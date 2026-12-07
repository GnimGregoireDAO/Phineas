using Phineas.Application.Messaging;
using Phineas.Application.Users.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;

namespace Phineas.Application.Calling;

internal sealed class CallService(
    ICallRepository callRepository,
    IConversationRepository conversationRepository,
    IAppUserRepository appUserRepository,
    ICallNotifier callNotifier,
    ICallInvitationRateLimiter rateLimiter,
    CallingOptions options,
    TimeProvider timeProvider) : ICallService
{
    private const int MaxPageSize = 100;
    private const int MaxConcurrencyAttempts = 3;
    private const int ExpirationBatchSize = 100;

    private static void ValidateEndpoint(Guid endpointId)
    {
        if (endpointId == Guid.Empty)
        {
            throw new ArgumentException(
                "The endpoint identifier cannot be empty.",
                nameof(endpointId));
        }
    }

    private static void EnsureEndpointOwner(
        CallSession call,
        Guid currentUserId,
        Guid endpointId)
    {
        if (!call.IsEndpointOwner(currentUserId, endpointId))
        {
            throw new CallConflictException(
                "The call is controlled by another client instance.");
        }
    }

    public async Task<CallResponse> InitiateAsync(
        Guid currentUserId,
        InitiateCallInput input,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        ValidateEndpoint(input.EndpointId);

        if (input.ConversationId == Guid.Empty)
        {
            throw new ArgumentException(
                "The conversation identifier cannot be empty.");
        }

        if (!Enum.IsDefined(input.Type))
        {
            throw new ArgumentOutOfRangeException(
                nameof(input.Type));
        }

        await EnsureEligibleUserAsync(
            currentUserId,
            cancellationToken);

        var conversation = await EnsureParticipantAsync(
            currentUserId,
            input.ConversationId,
            cancellationToken);

        var recipientId = GetOtherParticipant(
            conversation,
            currentUserId);

        await EnsureEligibleUserAsync(
            recipientId,
            cancellationToken);

        var rateLimitResult = await rateLimiter.TryAcquireAsync(
            currentUserId,
            cancellationToken);

        if (!rateLimitResult.IsAllowed)
        {
            throw new CallRateLimitedException(
                rateLimitResult.RetryAfter ??
                options.RateLimiting.Window);
        }

        var now = timeProvider.GetUtcNow();

        var call = CallSession.Create(
            conversation.Id,
            currentUserId,
            recipientId,
            input.Type,
            input.EndpointId,
            now,
            options.RingingTimeout);

        var wasCreated = await callRepository.TryCreateAsync(
            call,
            cancellationToken);

        if (!wasCreated)
        {
            throw new CallConflictException(
                "One of the participants is already in a call.");
        }

        var response = ToCallResponse(call);

        await callNotifier.NotifyIncomingCallAsync(
            recipientId,
            response,
            CancellationToken.None);

        await callNotifier.NotifyCallUpdatedAsync(
            currentUserId,
            response,
            CancellationToken.None);

        return response;
    }

    public async Task<CallResponse> GetByIdAsync(
        Guid currentUserId,
        Guid callId,
        CancellationToken cancellationToken)
    {
        await EnsureEligibleUserAsync(
            currentUserId,
            cancellationToken);

        var call = await EnsureCallParticipantAsync(
            currentUserId,
            callId,
            cancellationToken);

        return ToCallResponse(call);
    }

    public async Task<CallSignalingContext> AuthorizeSignalingAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        int generation,
        CancellationToken cancellationToken)
    {
        ValidateEndpoint(endpointId);

        if (generation <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(generation));
        }

        await EnsureEligibleUserAsync(
            currentUserId,
            cancellationToken);

        var call = await EnsureCallParticipantAsync(
            currentUserId,
            callId,
            cancellationToken);

        if (call.Status is not (
            CallStatus.Connecting or
            CallStatus.Active or
            CallStatus.Reconnecting))
        {
            throw new CallConflictException(
                "Signaling is not allowed in the current call state.");
        }

        EnsureEndpointOwner(
            call,
            currentUserId,
            endpointId);

        var isCaller = call.CallerId == currentUserId;

        var otherUserId = isCaller
            ? call.RecipientId
            : call.CallerId;

        await EnsureEligibleUserAsync(
            otherUserId,
            cancellationToken);

        var now = timeProvider.GetUtcNow();

        if ((call.ConnectionExpiresAt is { } connectionExpiry &&
             now >= connectionExpiry) ||
            (call.ReconnectionExpiresAt is { } reconnectionExpiry &&
             now >= reconnectionExpiry) ||
            (call.GetHeartbeatExpiresAt(
                options.HeartbeatTimeout) is { } heartbeatExpiry &&
             now >= heartbeatExpiry))
        {
            throw new CallExpiredException();
        }

        if (generation != call.MediaConnectionGeneration)
        {
            throw new CallConflictException(
                "Invalid media connection generation.");
        }

        var currentEndpointHash = isCaller
            ? call.CallerEndpointHash
            : call.RecipientEndpointHash;

        var otherEndpointHash = isCaller
            ? call.RecipientEndpointHash
            : call.CallerEndpointHash;

        if (currentEndpointHash is null ||
            otherEndpointHash is null)
        {
            throw new CallConflictException(
                "The call endpoints are not registered.");
        }

        return new CallSignalingContext(
            call.Id,
            currentUserId,
            otherUserId,
            currentEndpointHash,
            otherEndpointHash,
            call.MediaConnectionGeneration);
    }

    public async Task<CallResponse?> GetCurrentCallAsync(
        Guid currentUserId,
        CancellationToken cancellationToken)
    {
        await EnsureEligibleUserAsync(
            currentUserId,
            cancellationToken);

        var call = await callRepository.GetCurrentCallAsync(
            currentUserId,
            cancellationToken);

        if (call is null || call.IsTerminal())
        {
            return null;
        }

        if (!call.IsParticipant(currentUserId))
        {
            throw new CallNotFoundException();
        }

        var conversation = await EnsureParticipantAsync(
            currentUserId,
            call.ConversationId,
            cancellationToken);

        if (!MatchesConversation(call, conversation))
        {
            throw new CallNotFoundException();
        }

        return ToCallResponse(call);
    }

    public Task<CallResponse> AcceptAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        CancellationToken cancellationToken)
    {
        ValidateEndpoint(endpointId);

        return TransitionAsync(
            currentUserId,
            callId,
            CallStatus.Connecting,
            call => call.RecipientId == currentUserId,
            (call, now) => call.Accept(
                currentUserId,
                endpointId,
                now,
                options.ConnectionTimeout),
            cancellationToken,
            endpointId);
    }

    public Task<CallResponse> DeclineAsync(
        Guid currentUserId,
        Guid callId,
        CancellationToken cancellationToken)
    {
        return TransitionAsync(
            currentUserId,
            callId,
            CallStatus.Declined,
            call => call.RecipientId == currentUserId,
            (call, now) => call.Decline(
                currentUserId,
                now),
            cancellationToken);
    }

    public Task<CallResponse> CancelAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        CancellationToken cancellationToken)
    {
        ValidateEndpoint(endpointId);

        return TransitionAsync(
            currentUserId,
            callId,
            CallStatus.Cancelled,
            call => call.CallerId == currentUserId,
            (call, now) => call.Cancel(
                currentUserId,
                now),
            cancellationToken,
            endpointId);
    }

    public Task<CallResponse> ConfirmMediaConnectionAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        int generation,
        CancellationToken cancellationToken)
    {
        return ExecuteMediaOperationAsync(
            currentUserId,
            callId,
            endpointId,
            generation,
            (call, now) => call.ConfirmMediaConnection(
                currentUserId,
                generation,
                now),
            cancellationToken);
    }

    public Task<CallResponse> RecordHeartbeatAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        int generation,
        CancellationToken cancellationToken)
    {
        return ExecuteMediaOperationAsync(
            currentUserId,
            callId,
            endpointId,
            generation,
            (call, now) => call.RecordHeartbeat(
                currentUserId,
                generation,
                now),
            cancellationToken,
            notifyParticipants: false);
    }

    public Task<CallResponse> StartReconnectionAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        int generation,
        CancellationToken cancellationToken)
    {
        return ExecuteMediaOperationAsync(
            currentUserId,
            callId,
            endpointId,
            generation,
            (call, now) => call.ReportMediaDisconnected(
                currentUserId,
                generation,
                now,
                options.ReconnectionTimeout),
            cancellationToken);
    }

    public Task<CallResponse> ReportMediaFailureAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        int generation,
        CancellationToken cancellationToken)
    {
        return ExecuteMediaOperationAsync(
            currentUserId,
            callId,
            endpointId,
            generation,
            (call, now) =>
            {
                if (call.Status is not (
                    CallStatus.Connecting or
                    CallStatus.Reconnecting))
                {
                    throw new InvalidOperationException(
                        "The call is not establishing a media connection.");
                }

                call.Fail(
                    CallTerminationReason.MediaConnectionFailed,
                    now);

                return true;
            },
            cancellationToken);
    }

    public async Task<CallResponse> EndAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        CancellationToken cancellationToken)
    {
        ValidateEndpoint(endpointId);

        for (var attempt = 0;
             attempt < MaxConcurrencyAttempts;
             attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await EnsureEligibleUserAsync(
                currentUserId,
                cancellationToken);

            var call = await EnsureCallParticipantAsync(
                currentUserId,
                callId,
                cancellationToken);

            if (call.IsTerminal())
            {
                return ToCallResponse(call);
            }

            EnsureEndpointOwner(
                call,
                currentUserId,
                endpointId);

            var now = timeProvider.GetUtcNow();

            if (TryApplyExpiration(call, now))
            {
                if (!await callRepository.TryUpdateAsync(
                    call,
                    cancellationToken))
                {
                    continue;
                }

                await NotifyExpirationAsync(call);

                return ToCallResponse(call);
            }

            if (call.Status == CallStatus.Ringing)
            {
                throw new CallConflictException(
                    "A ringing call must be cancelled or declined.");
            }

            try
            {
                call.End(currentUserId, now);
            }
            catch (InvalidOperationException exception)
            {
                throw new CallConflictException(
                    exception.Message);
            }

            if (!await callRepository.TryUpdateAsync(
                call,
                cancellationToken))
            {
                continue;
            }

            await NotifyParticipantsAsync(call);

            return ToCallResponse(call);
        }

        throw new CallConflictException(
            "The call was modified concurrently.");
    }

    public async Task<int> ExpireCallsAsync(
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        var callIds =
            await callRepository.ListExpiredCallIdsAsync(
                now,
                options.HeartbeatTimeout,
                ExpirationBatchSize,
                cancellationToken);

        var expiredCount = 0;

        foreach (var callId in callIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var wasExpired = await TryExpireCallAsync(
                callId,
                cancellationToken);

            if (wasExpired)
            {
                expiredCount++;
            }
        }

        return expiredCount;
    }

    public async Task<(
        IReadOnlyList<CallHistoryResponse> Items,
        int TotalCount)> GetHistoryAsync(
            Guid currentUserId,
            Guid conversationId,
            int page,
            int pageSize,
            CancellationToken cancellationToken)
    {
        ValidatePagination(page, pageSize);

        await EnsureEligibleUserAsync(
            currentUserId,
            cancellationToken);

        await EnsureParticipantAsync(
            currentUserId,
            conversationId,
            cancellationToken);

        var (items, totalCount) =
            await callRepository.ListByConversationAsync(
                conversationId,
                page,
                pageSize,
                cancellationToken);

        var responses = items
            .Select(call => ToHistoryResponse(
                call,
                currentUserId))
            .ToArray();

        return (responses, totalCount);
    }

    public async Task<CallResponse> MarkMissedCallAsReadAsync(
        Guid currentUserId,
        Guid callId,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0;
             attempt < MaxConcurrencyAttempts;
             attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await EnsureEligibleUserAsync(
                currentUserId,
                cancellationToken);

            var call = await EnsureCallParticipantAsync(
                currentUserId,
                callId,
                cancellationToken);

            if (call.RecipientId != currentUserId)
            {
                throw new CallAccessDeniedException();
            }

            if (call.Status != CallStatus.Missed)
            {
                throw new CallConflictException(
                    "The call is not a missed call.");
            }

            if (call.MissedCallReadAt.HasValue)
            {
                return ToCallResponse(call);
            }

            var now = timeProvider.GetUtcNow();

            call.MarkMissedCallAsRead(
                currentUserId,
                now);

            var wasUpdated =
                await callRepository.TryUpdateAsync(
                    call,
                    cancellationToken);

            if (!wasUpdated)
            {
                continue;
            }

            await callNotifier.NotifyMissedCallReadAsync(
                currentUserId,
                call.Id,
                CancellationToken.None);

            return ToCallResponse(call);
        }

        throw new CallConflictException(
            "The call was modified concurrently.");
    }

    public async Task<int> CountUnreadMissedCallsAsync(
        Guid currentUserId,
        CancellationToken cancellationToken)
    {
        await EnsureEligibleUserAsync(
            currentUserId,
            cancellationToken);

        return await callRepository.CountUnreadMissedCallsAsync(
            currentUserId,
            cancellationToken);
    }

    private async Task NotifyParticipantsAsync(
        CallSession call)
    {
        var response = ToCallResponse(call);

        await callNotifier.NotifyCallUpdatedAsync(
            call.CallerId,
            response,
            CancellationToken.None);

        await callNotifier.NotifyCallUpdatedAsync(
            call.RecipientId,
            response,
            CancellationToken.None);
    }

    private async Task<CallResponse> ExecuteMediaOperationAsync(
        Guid currentUserId,
        Guid callId,
        Guid endpointId,
        int generation,
        Func<CallSession, DateTimeOffset, bool> operation,
        CancellationToken cancellationToken,
        bool notifyParticipants = true)
    {
        ValidateEndpoint(endpointId);

        if (generation <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(generation));
        }

        for (var attempt = 0;
             attempt < MaxConcurrencyAttempts;
             attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await EnsureEligibleUserAsync(
                currentUserId,
                cancellationToken);

            var call = await EnsureCallParticipantAsync(
                currentUserId,
                callId,
                cancellationToken);

            if (!call.IsTerminal())
            {
                EnsureEndpointOwner(
                    call,
                    currentUserId,
                    endpointId);
            }

            var otherUserId =
                call.CallerId == currentUserId
                    ? call.RecipientId
                    : call.CallerId;

            await EnsureEligibleUserAsync(
                otherUserId,
                cancellationToken);

            var now = timeProvider.GetUtcNow();

            if (TryApplyExpiration(call, now))
            {
                var expirationSaved =
                    await callRepository.TryUpdateAsync(
                        call,
                        cancellationToken);

                if (!expirationSaved)
                {
                    continue;
                }

                await NotifyExpirationAsync(call);

                throw new CallExpiredException();
            }

            if (call.Status == CallStatus.Missed ||
                call.TerminationReason is
                    CallTerminationReason.ConnectionTimeout or
                    CallTerminationReason.ReconnectionTimeout or
                    CallTerminationReason.HeartbeatTimeout)
            {
                throw new CallExpiredException();
            }

            if (call.IsTerminal())
            {
                throw new CallConflictException(
                    "The call has already ended.");
            }

            if (generation != call.MediaConnectionGeneration)
            {
                throw new CallConflictException(
                    "Invalid media connection generation.");
            }

            bool wasModified;

            try
            {
                wasModified = operation(call, now);
            }
            catch (InvalidOperationException exception)
            {
                throw new CallConflictException(
                    exception.Message);
            }

            if (!wasModified)
            {
                return ToCallResponse(call);
            }

            var wasUpdated =
                await callRepository.TryUpdateAsync(
                    call,
                    cancellationToken);

            if (!wasUpdated)
            {
                continue;
            }

            if (notifyParticipants)
            {
                await NotifyParticipantsAsync(call);
            }

            return ToCallResponse(call);
        }

        throw new CallConflictException(
            "The call was modified concurrently.");
    }

    private async Task<bool> TryExpireCallAsync(
        Guid callId,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0;
             attempt < MaxConcurrencyAttempts;
             attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var call = await callRepository.GetByIdAsync(
                callId,
                cancellationToken);

            if (call is null || call.IsTerminal())
            {
                return false;
            }

            var now = timeProvider.GetUtcNow();

            if (!TryApplyExpiration(call, now))
            {
                return false;
            }

            var wasUpdated =
                await callRepository.TryUpdateAsync(
                    call,
                    cancellationToken);

            if (!wasUpdated)
            {
                continue;
            }

            await NotifyExpirationAsync(call);

            return true;
        }

        return false;
    }

    private async Task<CallResponse> TransitionAsync(
        Guid currentUserId,
        Guid callId,
        CallStatus targetStatus,
        Func<CallSession, bool> isAuthorized,
        Action<CallSession, DateTimeOffset> transition,
        CancellationToken cancellationToken,
        Guid? endpointId = null)
    {
        for (var attempt = 0;
             attempt < MaxConcurrencyAttempts;
             attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await EnsureEligibleUserAsync(
                currentUserId,
                cancellationToken);

            var call = await EnsureCallParticipantAsync(
                currentUserId,
                callId,
                cancellationToken);

            if (!isAuthorized(call))
            {
                throw new CallAccessDeniedException();
            }

            if (endpointId.HasValue && !call.IsTerminal())
            {
                var isFirstAcceptance =
                    targetStatus == CallStatus.Connecting &&
                    call.Status == CallStatus.Ringing;

                if (!isFirstAcceptance)
                {
                    EnsureEndpointOwner(
                        call,
                        currentUserId,
                        endpointId.Value);
                }
            }

            var now = timeProvider.GetUtcNow();

            if (TryApplyExpiration(call, now))
            {
                var expirationSaved =
                    await callRepository.TryUpdateAsync(
                        call,
                        cancellationToken);

                if (!expirationSaved)
                {
                    continue;
                }

                await NotifyExpirationAsync(call);

                throw new CallExpiredException();
            }

            if (call.Status == targetStatus)
            {
                return ToCallResponse(call);
            }

            if (call.Status == CallStatus.Missed ||
                call.TerminationReason is
                    CallTerminationReason.ConnectionTimeout or
                    CallTerminationReason.ReconnectionTimeout or
                    CallTerminationReason.HeartbeatTimeout)
            {
                throw new CallExpiredException();
            }

            if (call.IsTerminal())
            {
                throw new CallConflictException(
                    "The call has already ended.");
            }

            if (targetStatus == CallStatus.Connecting)
            {
                var otherUserId =
                    call.CallerId == currentUserId
                        ? call.RecipientId
                        : call.CallerId;

                await EnsureEligibleUserAsync(
                    otherUserId,
                    cancellationToken);

                now = timeProvider.GetUtcNow();

                if (TryApplyExpiration(call, now))
                {
                    if (!await callRepository.TryUpdateAsync(
                        call,
                        cancellationToken))
                    {
                        continue;
                    }

                    await NotifyExpirationAsync(call);

                    throw new CallExpiredException();
                }
            }

            try
            {
                transition(call, now);
            }
            catch (InvalidOperationException exception)
            {
                throw new CallConflictException(
                    exception.Message);
            }

            var wasUpdated =
                await callRepository.TryUpdateAsync(
                    call,
                    cancellationToken);

            if (!wasUpdated)
            {
                continue;
            }

            await NotifyParticipantsAsync(call);

            return ToCallResponse(call);
        }

        throw new CallConflictException(
            "The call was modified concurrently.");
    }

    private bool TryApplyExpiration(
        CallSession call,
        DateTimeOffset now)
    {
        switch (call.Status)
        {
            case CallStatus.Ringing
                when now >= call.RingingExpiresAt:

                call.MarkAsMissed(now);

                return true;

            case CallStatus.Connecting
                when call.ConnectionExpiresAt is { } connectionExpiry
                     && now >= connectionExpiry:

                call.ExpireConnection(now);

                return true;

            case CallStatus.Reconnecting
                when call.ReconnectionExpiresAt is { } reconnectionExpiry
                     && now >= reconnectionExpiry:

                call.ExpireReconnection(now);

                return true;

            case CallStatus.Active
                when call.GetHeartbeatExpiresAt(
                    options.HeartbeatTimeout) is { } heartbeatExpiry
                     && now >= heartbeatExpiry:

                call.ExpireHeartbeat(
                    now,
                    options.HeartbeatTimeout);

                return true;

            default:
                return false;
        }
    }

    private async Task NotifyExpirationAsync(
        CallSession call)
    {
        await NotifyParticipantsAsync(call);

        if (call.Status == CallStatus.Missed)
        {
            await callNotifier.NotifyMissedCallAsync(
                call.RecipientId,
                ToCallResponse(call),
                CancellationToken.None);
        }
    }

    private async Task<AppUser> EnsureEligibleUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await appUserRepository.GetByIdAsync(
            userId,
            cancellationToken);

        if (user is null || !IsEligibleUser(user))
        {
            throw new CallAccessDeniedException();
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

    private async Task<CallSession> EnsureCallParticipantAsync(
        Guid currentUserId,
        Guid callId,
        CancellationToken cancellationToken)
    {
        var call = await callRepository.GetByIdAsync(
            callId,
            cancellationToken);

        if (call is null ||
            !call.IsParticipant(currentUserId))
        {
            throw new CallNotFoundException();
        }

        var conversation = await EnsureParticipantAsync(
            currentUserId,
            call.ConversationId,
            cancellationToken);

        if (!MatchesConversation(call, conversation))
        {
            throw new CallNotFoundException();
        }

        return call;
    }

    private static bool MatchesConversation(
        CallSession call,
        Conversation conversation)
    {
        return
            (call.CallerId == conversation.UserOneId &&
             call.RecipientId == conversation.UserTwoId)
            ||
            (call.CallerId == conversation.UserTwoId &&
             call.RecipientId == conversation.UserOneId);
    }

    private static Guid GetOtherParticipant(
        Conversation conversation,
        Guid currentUserId)
    {
        return conversation.UserOneId == currentUserId
            ? conversation.UserTwoId
            : conversation.UserOneId;
    }

    private static void ValidatePagination(
        int page,
        int pageSize)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(page));
        }

        if (pageSize < 1 || pageSize > MaxPageSize)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageSize));
        }

        if ((long)(page - 1) * pageSize > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(page));
        }
    }

    private CallResponse ToCallResponse(CallSession call)
    {
        return new CallResponse(
            call.Id,
            call.ConversationId,
            call.CallerId,
            call.RecipientId,
            call.Type,
            call.Status,
            call.TerminationReason,
            call.CreatedAt,
            call.RingingExpiresAt,
            call.AcceptedAt,
            call.ConnectedAt,
            call.CallerMediaConnected,
            call.RecipientMediaConnected,
            call.MediaConnectionGeneration,
            call.EndedAt,
            call.ConnectionExpiresAt,
            call.ReconnectionExpiresAt,
            call.MissedCallReadAt,
            call.DurationSeconds,
            timeProvider.GetUtcNow());
    }

    private static CallHistoryResponse ToHistoryResponse(
        CallSession call,
        Guid currentUserId)
    {
        return new CallHistoryResponse(
            call.Id,
            call.ConversationId,
            call.CallerId,
            call.RecipientId,
            call.Type,
            call.Status,
            call.TerminationReason,
            call.CreatedAt,
            call.ConnectedAt,
            call.EndedAt,
            call.DurationSeconds,
            call.Status == CallStatus.Missed &&
            call.RecipientId == currentUserId &&
            call.MissedCallReadAt is null);
    }
}
