using FluentAssertions;
using Moq;
using Phineas.Application.Calling;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;

namespace Phineas.Tests.Application.Calling;

public sealed class CallExpirationTests
{
    private readonly CallTestContext context = new();
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Fact]
    public async Task ExpireCallsAsync_RingingBeforeDeadline_DoesNotExpire()
    {
        var call = context.CreateRingingCall();
        context.Clock.Advance(context.Options.RingingTimeout - TimeSpan.FromSeconds(1));
        RegisterCandidates(call);

        var count = await context.Service.ExpireCallsAsync(Ct);

        count.Should().Be(0);
        call.Status.Should().Be(CallStatus.Ringing);
        VerifyNoUpdate();
        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExpireCallsAsync_RingingDeadline_MarksMissed()
    {
        var call = context.CreateRingingCall();
        var deadline = call.RingingExpiresAt;
        context.Clock.Advance(context.Options.RingingTimeout);
        RegisterCandidates(call);

        var count = await context.Service.ExpireCallsAsync(Ct);

        count.Should().Be(1);
        call.Status.Should().Be(CallStatus.Missed);
        call.TerminationReason.Should().Be(CallTerminationReason.RingingTimeout);
        call.EndedAt.Should().Be(deadline);
        call.DurationSeconds.Should().Be(0);
        context.Repository.Verify(r => r.TryUpdateAsync(call, Ct), Times.Once);
        VerifyParticipantNotifications(call.Id);
        context.Notifier.Verify(n => n.NotifyMissedCallAsync(
            context.Recipient.Id,
            It.Is<CallResponse>(r => r.Id == call.Id),
            Ct), Times.Once);
    }

    [Fact]
    public async Task ExpireCallsAsync_ConnectingDeadline_FailsCall()
    {
        var call = context.CreateConnectingCall();
        var deadline = call.ConnectionExpiresAt;
        context.Clock.Advance(context.Options.ConnectionTimeout);
        RegisterCandidates(call);

        var count = await context.Service.ExpireCallsAsync(Ct);

        count.Should().Be(1);
        call.Status.Should().Be(CallStatus.Failed);
        call.TerminationReason.Should().Be(CallTerminationReason.ConnectionTimeout);
        call.EndedAt.Should().Be(deadline);
        context.Repository.Verify(r => r.TryUpdateAsync(call, Ct), Times.Once);
        VerifyParticipantNotifications(call.Id);
    }

    [Fact]
    public async Task ExpireCallsAsync_HeartbeatDeadline_FailsCall()
    {
        var call = context.CreateActiveCall();
        var deadline = call.GetHeartbeatExpiresAt(context.Options.HeartbeatTimeout);
        context.Clock.Advance(context.Options.HeartbeatTimeout);
        RegisterCandidates(call);

        var count = await context.Service.ExpireCallsAsync(Ct);

        count.Should().Be(1);
        call.Status.Should().Be(CallStatus.Failed);
        call.TerminationReason.Should().Be(CallTerminationReason.HeartbeatTimeout);
        call.EndedAt.Should().Be(deadline);
        call.DurationSeconds.Should().Be(60);
        call.CallerLastHeartbeatAt.Should().BeNull();
        call.RecipientLastHeartbeatAt.Should().BeNull();
    }

    [Fact]
    public async Task ExpireCallsAsync_RepeatedExecution_ExpiresOnlyOnce()
    {
        var call = context.CreateRingingCall();
        context.Clock.Advance(context.Options.RingingTimeout);
        RegisterCandidates(call);

        var first = await context.Service.ExpireCallsAsync(Ct);
        RegisterCandidates(call);
        var second = await context.Service.ExpireCallsAsync(Ct);

        first.Should().Be(1);
        second.Should().Be(0);
        context.Repository.Verify(r => r.TryUpdateAsync(call, Ct), Times.Once);

        VerifyParticipantNotifications(call.Id);

        context.Notifier.Verify(n => n.NotifyMissedCallAsync(
            context.Recipient.Id,
            It.Is<CallResponse>(r => r.Id == call.Id),
            Ct), Times.Once);

        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AcceptAsync_AtRingingDeadline_ThrowsExpired()
    {
        var call = context.CreateRingingCall();
        context.Clock.Advance(context.Options.RingingTimeout);

        var act = () => context.Service.AcceptAsync(
            context.Recipient.Id, call.Id,
            context.RecipientEndpointId, Ct);

        await act.Should().ThrowAsync<CallExpiredException>();
        call.Status.Should().Be(CallStatus.Missed);
    }

    [Fact]
    public async Task ExpireCallsAsync_NoCandidates_ReturnsZero()
    {
        RegisterCandidates();

        var count = await context.Service.ExpireCallsAsync(Ct);

        count.Should().Be(0);
        VerifyNoUpdate();
        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExpireCallsAsync_UnknownCall_SkipsCandidate()
    {
        var unknownId = Guid.NewGuid();
        context.Repository.Setup(r => r.ListExpiredCallIdsAsync(
            It.IsAny<DateTimeOffset>(), context.Options.HeartbeatTimeout,
            100, Ct)).ReturnsAsync((IReadOnlyList<Guid>)new[] { unknownId });
        context.Repository.Setup(r => r.GetByIdAsync(unknownId, Ct))
            .ReturnsAsync((CallSession?)null);

        var count = await context.Service.ExpireCallsAsync(Ct);

        count.Should().Be(0);
        VerifyNoUpdate();
        context.Notifier.VerifyNoOtherCalls();
    }

    private void RegisterCandidates(params CallSession[] calls)
    {
        IReadOnlyList<Guid> ids = calls.Select(call => call.Id).ToArray();
        context.Repository.Setup(r => r.ListExpiredCallIdsAsync(
            It.IsAny<DateTimeOffset>(), context.Options.HeartbeatTimeout,
            100, Ct)).ReturnsAsync(ids);
    }

    private void VerifyNoUpdate()
    {
        context.Repository.Verify(r => r.TryUpdateAsync(
            It.IsAny<CallSession>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private void VerifyParticipantNotifications(Guid callId)
    {
        context.Notifier.Verify(n => n.NotifyCallUpdatedAsync(
            context.Caller.Id,
            It.Is<CallResponse>(r => r.Id == callId), Ct), Times.Once);
        context.Notifier.Verify(n => n.NotifyCallUpdatedAsync(
            context.Recipient.Id,
            It.Is<CallResponse>(r => r.Id == callId), Ct), Times.Once);
    }

    [Fact]
    public async Task ExpireCallsAsync_RingingAfterDeadline_UsesOriginalDeadline()
    {
        var call = context.CreateRingingCall();
        var deadline = call.RingingExpiresAt;
        context.Clock.Advance(context.Options.RingingTimeout + TimeSpan.FromSeconds(15));
        RegisterCandidates(call);

        var count = await context.Service.ExpireCallsAsync(Ct);

        count.Should().Be(1);
        call.Status.Should().Be(CallStatus.Missed);
        call.TerminationReason.Should().Be(CallTerminationReason.RingingTimeout);
        call.EndedAt.Should().Be(deadline);
        call.DurationSeconds.Should().Be(0);
        context.Repository.Verify(r => r.TryUpdateAsync(call, Ct), Times.Once);
        VerifyParticipantNotifications(call.Id);
        context.Notifier.Verify(n => n.NotifyMissedCallAsync(
            context.Recipient.Id,
            It.Is<CallResponse>(r => r.Id == call.Id), Ct), Times.Once);
        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExpireCallsAsync_ReconnectionDeadline_FailsCall()
    {
        var call = context.CreateActiveCall();
        context.Clock.Advance(TimeSpan.FromSeconds(10));
        call.ReportMediaDisconnected(
            context.Caller.Id,
            call.MediaConnectionGeneration,
            context.Clock.GetUtcNow(),
            context.Options.ReconnectionTimeout);
        var deadline = call.ReconnectionExpiresAt;
        context.Clock.Advance(context.Options.ReconnectionTimeout);
        RegisterCandidates(call);

        var count = await context.Service.ExpireCallsAsync(Ct);

        count.Should().Be(1);
        call.Status.Should().Be(CallStatus.Failed);
        call.TerminationReason.Should().Be(CallTerminationReason.ReconnectionTimeout);
        call.EndedAt.Should().Be(deadline);
        call.DurationSeconds.Should().Be(40);
        context.Repository.Verify(r => r.TryUpdateAsync(call, Ct), Times.Once);
        VerifyParticipantNotifications(call.Id);
        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExpireCallsAsync_AlreadyMissed_DoesNotNotifyAgain()
    {
        var call = context.CreateMissedCall();
        var endedAt = call.EndedAt;
        RegisterCandidates(call);

        var count = await context.Service.ExpireCallsAsync(Ct);

        count.Should().Be(0);
        call.Status.Should().Be(CallStatus.Missed);
        call.EndedAt.Should().Be(endedAt);
        VerifyNoUpdate();
        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ConfirmMediaConnectionAsync_AtDeadline_ThrowsExpired()
    {
        var call = context.CreateConnectingCall();
        context.Clock.Advance(context.Options.ConnectionTimeout);

        var act = () => context.Service.ConfirmMediaConnectionAsync(
            context.Caller.Id,
            call.Id,
            context.CallerEndpointId,
            call.MediaConnectionGeneration,
            Ct);

        await act.Should().ThrowAsync<CallExpiredException>();
        call.Status.Should().Be(CallStatus.Failed);
        call.TerminationReason.Should().Be(CallTerminationReason.ConnectionTimeout);
        context.Repository.Verify(r => r.TryUpdateAsync(call, Ct), Times.Once);
        VerifyParticipantNotifications(call.Id);
        context.Notifier.VerifyNoOtherCalls();
    }
}