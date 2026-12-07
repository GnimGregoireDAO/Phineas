using FluentAssertions;
using Moq;
using Phineas.Application.Calling;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;

namespace Phineas.Tests.Application.Calling;

public sealed class CallHeartbeatTests
{
    private readonly CallTestContext context = new();
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RecordHeartbeatAsync_UpdatesOnlyCurrentParticipant(bool isCaller)
    {
        var call = context.CreateActiveCall();
        var initialHeartbeat = context.Clock.GetUtcNow();
        var userId = isCaller ? context.Caller.Id : context.Recipient.Id;
        var endpointId = isCaller ? context.CallerEndpointId : context.RecipientEndpointId;
        context.Clock.Advance(TimeSpan.FromSeconds(10));

        var response = await context.Service.RecordHeartbeatAsync(
            userId, call.Id, endpointId,
            call.MediaConnectionGeneration, Ct);

        response.Status.Should().Be(CallStatus.Active);
        call.CallerLastHeartbeatAt.Should().Be(
            isCaller ? context.Clock.GetUtcNow() : initialHeartbeat);
        call.RecipientLastHeartbeatAt.Should().Be(
            isCaller ? initialHeartbeat : context.Clock.GetUtcNow());
        context.Repository.Verify(r => r.TryUpdateAsync(call, Ct), Times.Once);
        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RecordHeartbeatAsync_SameTimestamp_DoesNotUpdate()
    {
        var call = context.CreateActiveCall();

        var response = await context.Service.RecordHeartbeatAsync(
            context.Caller.Id, call.Id, context.CallerEndpointId,
            call.MediaConnectionGeneration, Ct);

        response.Status.Should().Be(CallStatus.Active);
        VerifyNoUpdate();
        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RecordHeartbeatAsync_ObsoleteGeneration_ThrowsConflict()
    {
        var call = context.CreateActiveCall();
        context.Clock.Advance(TimeSpan.FromSeconds(10));

        var act = () => context.Service.RecordHeartbeatAsync(
            context.Caller.Id, call.Id, context.CallerEndpointId,
            call.MediaConnectionGeneration + 1, Ct);

        await act.Should().ThrowAsync<CallConflictException>();
        VerifyNoUpdate();
        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RecordHeartbeatAsync_WrongEndpoint_ThrowsConflict()
    {
        var call = context.CreateActiveCall();
        context.Clock.Advance(TimeSpan.FromSeconds(10));

        var act = () => context.Service.RecordHeartbeatAsync(
            context.Caller.Id, call.Id, Guid.NewGuid(),
            call.MediaConnectionGeneration, Ct);

        await act.Should().ThrowAsync<CallConflictException>();
        VerifyNoUpdate();
        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RecordHeartbeatAsync_AtDeadline_ThrowsExpired()
    {
        var call = context.CreateActiveCall();
        var deadline = call.GetHeartbeatExpiresAt(context.Options.HeartbeatTimeout);
        context.Clock.Advance(context.Options.HeartbeatTimeout);

        var act = () => context.Service.RecordHeartbeatAsync(
            context.Caller.Id, call.Id, context.CallerEndpointId,
            call.MediaConnectionGeneration, Ct);

        await act.Should().ThrowAsync<CallExpiredException>();
        call.Status.Should().Be(CallStatus.Failed);
        call.TerminationReason.Should().Be(CallTerminationReason.HeartbeatTimeout);
        call.EndedAt.Should().Be(deadline);
        context.Repository.Verify(r => r.TryUpdateAsync(call, Ct), Times.Once);
        VerifyParticipantNotifications(call.Id);
    }

    [Fact]
    public async Task ExpireCallsAsync_OnlyCallerSendsHeartbeat_ExpiresCall()
    {
        var call = context.CreateActiveCall();
        var deadline = call.GetHeartbeatExpiresAt(context.Options.HeartbeatTimeout);

        for (var i = 0; i < 5; i++)
        {
            context.Clock.Advance(TimeSpan.FromSeconds(10));
            await context.Service.RecordHeartbeatAsync(
                context.Caller.Id, call.Id, context.CallerEndpointId,
                call.MediaConnectionGeneration, Ct);
        }

        context.Clock.Advance(TimeSpan.FromSeconds(10));
        RegisterCandidates(call);
        var count = await context.Service.ExpireCallsAsync(Ct);

        count.Should().Be(1);
        call.Status.Should().Be(CallStatus.Failed);
        call.TerminationReason.Should().Be(CallTerminationReason.HeartbeatTimeout);
        call.EndedAt.Should().Be(deadline);
        context.Repository.Verify(r => r.TryUpdateAsync(call, Ct), Times.Exactly(6));
        VerifyParticipantNotifications(call.Id);
    }

    [Fact]
    public async Task ExpireCallsAsync_BothUsersSendHeartbeats_KeepsCallActive()
    {
        var call = context.CreateActiveCall();

        for (var i = 0; i < 7; i++)
        {
            context.Clock.Advance(TimeSpan.FromSeconds(10));
            await context.Service.RecordHeartbeatAsync(
                context.Caller.Id, call.Id, context.CallerEndpointId,
                call.MediaConnectionGeneration, Ct);
            await context.Service.RecordHeartbeatAsync(
                context.Recipient.Id, call.Id, context.RecipientEndpointId,
                call.MediaConnectionGeneration, Ct);
        }

        RegisterCandidates(call);
        var count = await context.Service.ExpireCallsAsync(Ct);

        count.Should().Be(0);
        call.Status.Should().Be(CallStatus.Active);
        call.CallerLastHeartbeatAt.Should().Be(context.Clock.GetUtcNow());
        call.RecipientLastHeartbeatAt.Should().Be(context.Clock.GetUtcNow());
        context.Repository.Verify(r => r.TryUpdateAsync(call, Ct), Times.Exactly(14));
        context.Notifier.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ConfirmMediaConnectionAsync_AfterReconnection_ResetsHeartbeats()
    {
        var call = context.CreateActiveCall();
        var originalConnectedAt = call.ConnectedAt;
        context.Clock.Advance(TimeSpan.FromSeconds(10));

        await context.Service.StartReconnectionAsync(
            context.Caller.Id, call.Id, context.CallerEndpointId,
            call.MediaConnectionGeneration, Ct);

        call.Status.Should().Be(CallStatus.Reconnecting);
        call.CallerLastHeartbeatAt.Should().BeNull();
        call.RecipientLastHeartbeatAt.Should().BeNull();
        var generation = call.MediaConnectionGeneration;

        context.Clock.Advance(TimeSpan.FromSeconds(5));
        await context.Service.ConfirmMediaConnectionAsync(
            context.Caller.Id, call.Id, context.CallerEndpointId, generation, Ct);
        context.Clock.Advance(TimeSpan.FromSeconds(5));
        var response = await context.Service.ConfirmMediaConnectionAsync(
            context.Recipient.Id, call.Id, context.RecipientEndpointId, generation, Ct);

        response.Status.Should().Be(CallStatus.Active);
        call.ConnectedAt.Should().Be(originalConnectedAt);
        call.CallerLastHeartbeatAt.Should().Be(context.Clock.GetUtcNow());
        call.RecipientLastHeartbeatAt.Should().Be(context.Clock.GetUtcNow());
        call.ReconnectionExpiresAt.Should().BeNull();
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
            context.Caller.Id, It.Is<CallResponse>(r => r.Id == callId), Ct), Times.Once);
        context.Notifier.Verify(n => n.NotifyCallUpdatedAsync(
            context.Recipient.Id, It.Is<CallResponse>(r => r.Id == callId), Ct), Times.Once);
        context.Notifier.VerifyNoOtherCalls();
    }
}