using FluentAssertions;
using Moq;
using Phineas.Application.Calling;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;

namespace Phineas.Tests.Application.Calling;

public sealed class CallServiceTests
{
    private readonly CallTestContext context = new();
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Theory]
    [InlineData(CallType.Audio)]
    [InlineData(CallType.Video)]
    public async Task InitiateAsync_ValidInput_CreatesCall(CallType type)
    {
        var response = await context.Service.InitiateAsync(
            context.Caller.Id,
            context.CreateInput(type),
            Ct);

        response.Type.Should().Be(type);
        response.Status.Should().Be(CallStatus.Ringing);
        response.CallerId.Should().Be(context.Caller.Id);
        response.RecipientId.Should().Be(context.Recipient.Id);
        context.Notifier.Verify(n => n.NotifyIncomingCallAsync(
            context.Recipient.Id,
            It.Is<CallResponse>(r => r.Id == response.Id),
            CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task AcceptAsync_Recipient_StartsConnecting()
    {
        var call = context.CreateRingingCall();
        context.Clock.Advance(TimeSpan.FromSeconds(5));

        var response = await context.Service.AcceptAsync(
            context.Recipient.Id,
            call.Id,
            context.RecipientEndpointId,
            Ct);

        response.Status.Should().Be(CallStatus.Connecting);
        response.AcceptedAt.Should().Be(context.Clock.GetUtcNow());
        context.Repository.Verify(r => r.TryUpdateAsync(call, Ct), Times.Once);
    }

    [Fact]
    public async Task ConfirmMediaConnectionAsync_BothUsers_ActivatesCall()
    {
        var call = context.CreateConnectingCall();
        var generation = call.MediaConnectionGeneration;

        context.Clock.Advance(TimeSpan.FromSeconds(3));
        var first = await context.Service.ConfirmMediaConnectionAsync(
            context.Caller.Id, call.Id, context.CallerEndpointId,
            generation, Ct);

        first.Status.Should().Be(CallStatus.Connecting);

        context.Clock.Advance(TimeSpan.FromSeconds(2));
        var second = await context.Service.ConfirmMediaConnectionAsync(
            context.Recipient.Id, call.Id, context.RecipientEndpointId,
            generation, Ct);

        second.Status.Should().Be(CallStatus.Active);
        call.CallerLastHeartbeatAt.Should().Be(context.Clock.GetUtcNow());
        call.RecipientLastHeartbeatAt.Should().Be(context.Clock.GetUtcNow());
    }

    [Fact]
    public async Task RecordHeartbeatAsync_DoesNotNotifyParticipants()
    {
        var call = context.CreateActiveCall();
        context.Clock.Advance(TimeSpan.FromSeconds(10));

        var response = await context.Service.RecordHeartbeatAsync(
            context.Caller.Id,
            call.Id,
            context.CallerEndpointId,
            call.MediaConnectionGeneration,
            Ct);

        call.CallerLastHeartbeatAt.Should().Be(context.Clock.GetUtcNow());
        context.Notifier.Verify(n => n.NotifyCallUpdatedAsync(
            It.IsAny<Guid>(),
            It.IsAny<CallResponse>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task StartReconnectionAsync_ActiveCall_StartsReconnection()
    {
        var call = context.CreateActiveCall();
        var generation = call.MediaConnectionGeneration;
        context.Clock.Advance(TimeSpan.FromSeconds(10));

        var response = await context.Service.StartReconnectionAsync(
            context.Caller.Id,
            call.Id,
            context.CallerEndpointId,
            generation,
            Ct);

        response.Status.Should().Be(CallStatus.Reconnecting);
        call.CallerLastHeartbeatAt.Should().BeNull();
        call.RecipientLastHeartbeatAt.Should().BeNull();
    }

    [Fact]
    public async Task EndAsync_ActiveCall_CompletesCall()
    {
        var call = context.CreateActiveCall();
        context.Clock.Advance(TimeSpan.FromSeconds(25));

        var response = await context.Service.EndAsync(
            context.Caller.Id,
            call.Id,
            context.CallerEndpointId,
            Ct);

        response.Status.Should().Be(CallStatus.Completed);
        response.DurationSeconds.Should().Be(25);
        response.TerminationReason.Should().Be(CallTerminationReason.HangUp);
    }

    [Fact]
    public async Task ReportMediaFailureAsync_ConnectingCall_FailsCall()
    {
        var call = context.CreateConnectingCall();
        context.Clock.Advance(TimeSpan.FromSeconds(5));

        var response = await context.Service.ReportMediaFailureAsync(
            context.Caller.Id,
            call.Id,
            context.CallerEndpointId,
            call.MediaConnectionGeneration,
            Ct);

        response.Status.Should().Be(CallStatus.Failed);
        response.TerminationReason.Should().Be(
            CallTerminationReason.MediaConnectionFailed);
    }

    [Fact]
    public async Task GetCurrentCallAsync_NoCall_ReturnsNull()
    {
        context.Repository.Setup(r => r.GetCurrentCallAsync(
            context.Caller.Id, Ct)).ReturnsAsync((CallSession?)null);

        var response = await context.Service.GetCurrentCallAsync(
            context.Caller.Id, Ct);

        response.Should().BeNull();
    }

    [Fact]
    public async Task CountUnreadMissedCallsAsync_ReturnsCount()
    {
        context.Repository.Setup(r => r.CountUnreadMissedCallsAsync(
            context.Recipient.Id, Ct)).ReturnsAsync(3);

        var count = await context.Service.CountUnreadMissedCallsAsync(
            context.Recipient.Id, Ct);

        count.Should().Be(3);
    }

    [Fact]
    public async Task InitiateAsync_Success_NotifiesParticipants()
    {
        var response = await context.Service.InitiateAsync(
            context.Caller.Id,
            context.CreateInput(),
            Ct);

        context.Notifier.Verify(n => n.NotifyIncomingCallAsync(
            context.Recipient.Id,
            It.Is<CallResponse>(r => r.Id == response.Id),
            Ct), Times.Once);

        context.Notifier.Verify(n => n.NotifyCallUpdatedAsync(
            context.Caller.Id,
            It.Is<CallResponse>(r => r.Id == response.Id),
            Ct), Times.Once);

        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task InitiateAsync_ParticipantBusy_ThrowsConflict()
    {
        context.Repository.Setup(r => r.TryCreateAsync(
            It.IsAny<CallSession>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var act = () => context.Service.InitiateAsync(
            context.Caller.Id, context.CreateInput(), Ct);

        await act.Should().ThrowAsync<CallConflictException>();
        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task InitiateAsync_RateLimited_Throws()
    {
        context.RateLimiter.Setup(r => r.TryAcquireAsync(
            context.Caller.Id,
            Ct)).ReturnsAsync(new CallInvitationRateLimitResult(
                false, TimeSpan.FromSeconds(20)));

        var act = () => context.Service.InitiateAsync(
            context.Caller.Id, context.CreateInput(), Ct);

        await act.Should().ThrowAsync<CallRateLimitedException>();
        context.Repository.Verify(r => r.TryCreateAsync(
            It.IsAny<CallSession>(),
            It.IsAny<CancellationToken>()), Times.Never);
        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AcceptAsync_SameEndpoint_IsIdempotent()
    {
        var call = context.CreateConnectingCall();
        var acceptedAt = call.AcceptedAt;

        var response = await context.Service.AcceptAsync(
            context.Recipient.Id, call.Id,
            context.RecipientEndpointId, Ct);

        response.Status.Should().Be(CallStatus.Connecting);
        response.AcceptedAt.Should().Be(acceptedAt);
        VerifyNoUpdate();
        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AcceptAsync_AnotherEndpoint_ThrowsConflict()
    {
        var call = context.CreateConnectingCall();

        var act = () => context.Service.AcceptAsync(
            context.Recipient.Id, call.Id, Guid.NewGuid(), Ct);

        await act.Should().ThrowAsync<CallConflictException>();
        VerifyNoUpdate();
        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DeclineAsync_Recipient_DeclinesCall()
    {
        var call = context.CreateRingingCall();
        context.Clock.Advance(TimeSpan.FromSeconds(5));

        var response = await context.Service.DeclineAsync(
            context.Recipient.Id, call.Id, Ct);

        response.Status.Should().Be(CallStatus.Declined);
        response.TerminationReason.Should().Be(CallTerminationReason.Declined);
        context.Repository.Verify(r => r.TryUpdateAsync(call, Ct), Times.Once);
        VerifyParticipantNotifications(call.Id);
    }

    [Fact]
    public async Task CancelAsync_Caller_CancelsCall()
    {
        var call = context.CreateRingingCall();
        context.Clock.Advance(TimeSpan.FromSeconds(5));

        var response = await context.Service.CancelAsync(
            context.Caller.Id, call.Id, context.CallerEndpointId, Ct);

        response.Status.Should().Be(CallStatus.Cancelled);
        response.TerminationReason.Should().Be(CallTerminationReason.Cancelled);
        context.Repository.Verify(r => r.TryUpdateAsync(call, Ct), Times.Once);
        VerifyParticipantNotifications(call.Id);
    }

    [Fact]
    public async Task EndAsync_AlreadyCompleted_IsIdempotent()
    {
        var call = context.CreateActiveCall();
        context.Clock.Advance(TimeSpan.FromSeconds(20));
        call.End(context.Caller.Id, context.Clock.GetUtcNow());
        var endedAt = call.EndedAt;
        context.Clock.Advance(TimeSpan.FromSeconds(10));

        var response = await context.Service.EndAsync(
            context.Recipient.Id, call.Id,
            context.RecipientEndpointId, Ct);

        response.Status.Should().Be(CallStatus.Completed);
        response.EndedAt.Should().Be(endedAt);
        response.DurationSeconds.Should().Be(20);
        VerifyNoUpdate();
        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetByIdAsync_Participant_ReturnsCall()
    {
        var call = context.CreateRingingCall();

        var response = await context.Service.GetByIdAsync(
            context.Caller.Id, call.Id, Ct);

        response.Id.Should().Be(call.Id);
        response.Status.Should().Be(CallStatus.Ringing);
        VerifyNoUpdate();
    }

    [Fact]
    public async Task GetCurrentCallAsync_ExistingCall_ReturnsCall()
    {
        var call = context.CreateActiveCall();
        context.Repository.Setup(r => r.GetCurrentCallAsync(
            context.Caller.Id, Ct)).ReturnsAsync(call);

        var response = await context.Service.GetCurrentCallAsync(
            context.Caller.Id, Ct);

        response.Should().NotBeNull();
        response!.Id.Should().Be(call.Id);
        response.Status.Should().Be(CallStatus.Active);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GetHistoryAsync_MissedCall_MapsUnreadState(
        bool isRecipient)
    {
        var call = context.CreateMissedCall();
        var userId = isRecipient ? context.Recipient.Id : context.Caller.Id;
        IReadOnlyList<CallSession> calls = new[] { call };

        context.Repository.Setup(r => r.ListByConversationAsync(
            context.Conversation.Id, 1, 20, Ct))
            .ReturnsAsync((calls, 1));

        var result = await context.Service.GetHistoryAsync(
            userId, context.Conversation.Id, 1, 20, Ct);

        result.TotalCount.Should().Be(1);
        result.Items.Should().ContainSingle();
        result.Items.Single().IsMissedCallUnread.Should().Be(isRecipient);
    }

    [Fact]
    public async Task MarkMissedCallAsReadAsync_Recipient_MarksRead()
    {
        var call = context.CreateMissedCall();
        context.Clock.Advance(TimeSpan.FromSeconds(10));

        var response = await context.Service.MarkMissedCallAsReadAsync(
            context.Recipient.Id, call.Id, Ct);

        response.MissedCallReadAt.Should().Be(context.Clock.GetUtcNow());
        context.Repository.Verify(r => r.TryUpdateAsync(call, Ct), Times.Once);
        context.Notifier.Verify(n => n.NotifyMissedCallReadAsync(
            context.Recipient.Id, call.Id, Ct), Times.Once);
        context.Notifier.VerifyNoOtherCalls();
    }

    private void VerifyNoUpdate()
    {
        context.Repository.Verify(r => r.TryUpdateAsync(
            It.IsAny<CallSession>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    private void VerifyParticipantNotifications(Guid callId)
    {
        context.Notifier.Verify(n => n.NotifyCallUpdatedAsync(
            context.Caller.Id,
            It.Is<CallResponse>(r => r.Id == callId),
            Ct), Times.Once);
        context.Notifier.Verify(n => n.NotifyCallUpdatedAsync(
            context.Recipient.Id,
            It.Is<CallResponse>(r => r.Id == callId),
            Ct), Times.Once);
        context.Notifier.VerifyNoOtherCalls();
    }
}