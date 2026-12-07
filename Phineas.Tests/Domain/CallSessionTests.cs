using FluentAssertions;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;

namespace Phineas.Tests.Domain;

public sealed class CallSessionTests
{
    private static readonly Guid ConversationId = Guid.NewGuid();
    private static readonly Guid CallerId = Guid.NewGuid();
    private static readonly Guid RecipientId = Guid.NewGuid();
    private static readonly Guid CallerEndpointId = Guid.NewGuid();
    private static readonly Guid RecipientEndpointId = Guid.NewGuid();
    private static readonly DateTimeOffset Now =
        new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    private static readonly TimeSpan RingingTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ReconnectionTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan HeartbeatTimeout = TimeSpan.FromSeconds(60);

    [Fact]
    public void Create_ValidInput_CreatesRingingCall()
    {
        var call = CreateCall();

        call.Status.Should().Be(CallStatus.Ringing);
        call.CreatedAt.Should().Be(Now);
        call.RingingExpiresAt.Should().Be(Now.Add(RingingTimeout));
        call.CallerLastHeartbeatAt.Should().BeNull();
        call.RecipientLastHeartbeatAt.Should().BeNull();
    }

    [Fact]
    public void ConfirmMediaConnection_BothParticipants_ActivatesCallAndInitializesHeartbeats()
    {
        var call = CreateConnectingCall();
        var generation = call.MediaConnectionGeneration;

        call.ConfirmMediaConnection(CallerId, generation, Now.AddSeconds(8));
        call.ConfirmMediaConnection(RecipientId, generation, Now.AddSeconds(10));

        call.Status.Should().Be(CallStatus.Active);
        call.ConnectedAt.Should().Be(Now.AddSeconds(10));
        call.CallerLastHeartbeatAt.Should().Be(Now.AddSeconds(10));
        call.RecipientLastHeartbeatAt.Should().Be(Now.AddSeconds(10));
    }

    [Fact]
    public void RecordHeartbeat_UpdatesOnlyTheCallingParticipant()
    {
        var call = CreateActiveCall();

        call.RecordHeartbeat(
            CallerId,
            call.MediaConnectionGeneration,
            Now.AddSeconds(20)).Should().BeTrue();

        call.CallerLastHeartbeatAt.Should().Be(Now.AddSeconds(20));
        call.RecipientLastHeartbeatAt.Should().Be(Now.AddSeconds(10));
    }

    [Fact]
    public void RecordHeartbeat_OlderTimestamp_ReturnsFalse()
    {
        var call = CreateActiveCall();

        call.RecordHeartbeat(CallerId, call.MediaConnectionGeneration, Now.AddSeconds(20));
        call.RecordHeartbeat(CallerId, call.MediaConnectionGeneration, Now.AddSeconds(15))
            .Should().BeFalse();

        call.CallerLastHeartbeatAt.Should().Be(Now.AddSeconds(20));
    }

    [Fact]
    public void GetHeartbeatExpiresAt_UsesOldestHeartbeat()
    {
        var call = CreateActiveCall();

        call.RecordHeartbeat(CallerId, call.MediaConnectionGeneration, Now.AddSeconds(40));

        call.GetHeartbeatExpiresAt(HeartbeatTimeout)
            .Should().Be(Now.AddSeconds(70));
    }

    [Fact]
    public void ExpireHeartbeat_AtDeadline_FailsUsingHeartbeatDeadline()
    {
        var call = CreateActiveCall();

        call.ExpireHeartbeat(Now.AddSeconds(70), HeartbeatTimeout);

        call.Status.Should().Be(CallStatus.Failed);
        call.TerminationReason.Should().Be(CallTerminationReason.HeartbeatTimeout);
        call.EndedAt.Should().Be(Now.AddSeconds(70));
        call.DurationSeconds.Should().Be(60);
        call.CallerLastHeartbeatAt.Should().BeNull();
        call.RecipientLastHeartbeatAt.Should().BeNull();
    }

    [Fact]
    public void ReportMediaDisconnected_ActiveCall_StartsReconnection()
    {
        var call = CreateActiveCall();
        var generation = call.MediaConnectionGeneration;

        call.ReportMediaDisconnected(
            CallerId, generation, Now.AddSeconds(20), ReconnectionTimeout)
            .Should().BeTrue();

        call.Status.Should().Be(CallStatus.Reconnecting);
        call.MediaConnectionGeneration.Should().Be(generation + 1);
        call.CallerLastHeartbeatAt.Should().BeNull();
        call.RecipientLastHeartbeatAt.Should().BeNull();
    }

    [Fact]
    public void ReportMediaDisconnected_ConnectingCall_InvalidatesPartialConfirmation()
    {
        var call = CreateConnectingCall();
        var generation = call.MediaConnectionGeneration;

        call.ConfirmMediaConnection(CallerId, generation, Now.AddSeconds(8));
        call.ReportMediaDisconnected(
            CallerId, generation, Now.AddSeconds(9), ReconnectionTimeout)
            .Should().BeTrue();

        call.Status.Should().Be(CallStatus.Connecting);
        call.MediaConnectionGeneration.Should().Be(generation + 1);
        call.CallerMediaConnected.Should().BeFalse();
        call.RecipientMediaConnected.Should().BeFalse();
    }

    [Fact]
    public void Accept_Recipient_StartsConnecting()
    {
        var call = CreateConnectingCall();

        call.Status.Should().Be(CallStatus.Connecting);
        call.AcceptedAt.Should().Be(Now.AddSeconds(5));
        call.ConnectionExpiresAt.Should().Be(Now.AddSeconds(35));
        call.ConnectedAt.Should().BeNull();
    }

    [Fact]
    public void Accept_ExpiredInvitation_Throws()
    {
        var call = CreateCall();

        Action act = () => call.Accept(
            RecipientId,
            RecipientEndpointId,
            Now.AddSeconds(30),
            ConnectionTimeout);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Accept_Caller_Throws()
    {
        var call = CreateCall();

        Action act = () => call.Accept(
            CallerId,
            CallerEndpointId,
            Now.AddSeconds(5),
            ConnectionTimeout);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Decline_Recipient_TerminatesCall()
    {
        var call = CreateCall();
        call.Decline(RecipientId, Now.AddSeconds(5));

        call.Status.Should().Be(CallStatus.Declined);
        call.TerminationReason.Should().Be(CallTerminationReason.Declined);
        call.IsTerminal().Should().BeTrue();
        call.DurationSeconds.Should().Be(0);
    }

    [Fact]
    public void Cancel_Caller_TerminatesCall()
    {
        var call = CreateCall();
        call.Cancel(CallerId, Now.AddSeconds(5));

        call.Status.Should().Be(CallStatus.Cancelled);
        call.TerminationReason.Should().Be(CallTerminationReason.Cancelled);
        call.IsTerminal().Should().BeTrue();
    }

    [Fact]
    public void MarkAsMissed_ExpiredInvitation_UsesDeadline()
    {
        var call = CreateCall();
        call.MarkAsMissed(Now.AddSeconds(45));

        call.Status.Should().Be(CallStatus.Missed);
        call.TerminationReason.Should().Be(CallTerminationReason.RingingTimeout);
        call.EndedAt.Should().Be(Now.AddSeconds(30));
        call.DurationSeconds.Should().Be(0);
    }

    [Fact]
    public void ConfirmMediaConnection_ObsoleteGeneration_Throws()
    {
        var call = CreateConnectingCall();

        Action act = () => call.ConfirmMediaConnection(
            CallerId,
            call.MediaConnectionGeneration - 1,
            Now.AddSeconds(8));

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ConfirmMediaConnection_DuplicateConfirmation_ReturnsFalse()
    {
        var call = CreateConnectingCall();
        var generation = call.MediaConnectionGeneration;

        call.ConfirmMediaConnection(CallerId, generation, Now.AddSeconds(8))
            .Should().BeTrue();
        call.ConfirmMediaConnection(CallerId, generation, Now.AddSeconds(9))
            .Should().BeFalse();

        call.Status.Should().Be(CallStatus.Connecting);
    }

    [Fact]
    public void ExpireConnection_DeadlineReached_FailsCall()
    {
        var call = CreateConnectingCall();
        call.ExpireConnection(Now.AddSeconds(40));

        call.Status.Should().Be(CallStatus.Failed);
        call.TerminationReason.Should().Be(CallTerminationReason.ConnectionTimeout);
        call.EndedAt.Should().Be(Now.AddSeconds(35));
        call.DurationSeconds.Should().Be(0);
    }

    [Fact]
    public void ConfirmMediaConnection_Reconnection_RestoresActiveCall()
    {
        var call = CreateActiveCall();
        call.StartReconnection(Now.AddSeconds(20), ReconnectionTimeout);
        var generation = call.MediaConnectionGeneration;

        call.ConfirmMediaConnection(CallerId, generation, Now.AddSeconds(25));
        call.ConfirmMediaConnection(RecipientId, generation, Now.AddSeconds(26));

        call.Status.Should().Be(CallStatus.Active);
        call.ConnectedAt.Should().Be(Now.AddSeconds(10));
        call.ReconnectionExpiresAt.Should().BeNull();
        call.CallerLastHeartbeatAt.Should().Be(Now.AddSeconds(26));
        call.RecipientLastHeartbeatAt.Should().Be(Now.AddSeconds(26));
    }

    [Fact]
    public void ExpireReconnection_DeadlineReached_FailsCall()
    {
        var call = CreateActiveCall();
        call.StartReconnection(Now.AddSeconds(20), ReconnectionTimeout);
        call.ExpireReconnection(Now.AddSeconds(55));

        call.Status.Should().Be(CallStatus.Failed);
        call.TerminationReason.Should().Be(CallTerminationReason.ReconnectionTimeout);
        call.EndedAt.Should().Be(Now.AddSeconds(50));
        call.DurationSeconds.Should().Be(40);
    }

    [Fact]
    public void RecordHeartbeat_ObsoleteGeneration_Throws()
    {
        var call = CreateActiveCall();

        Action act = () => call.RecordHeartbeat(
            CallerId,
            call.MediaConnectionGeneration - 1,
            Now.AddSeconds(20));

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void RecordHeartbeat_ExternalUser_Throws()
    {
        var call = CreateActiveCall();

        Action act = () => call.RecordHeartbeat(
            Guid.NewGuid(),
            call.MediaConnectionGeneration,
            Now.AddSeconds(20));

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ExpireHeartbeat_BeforeDeadline_Throws()
    {
        var call = CreateActiveCall();

        Action act = () => call.ExpireHeartbeat(
            Now.AddSeconds(69),
            HeartbeatTimeout);

        act.Should().Throw<InvalidOperationException>();
        call.Status.Should().Be(CallStatus.Active);
    }

    [Fact]
    public void IsEndpointOwner_ValidEndpoints_ReturnsTrue()
    {
        var call = CreateConnectingCall();

        call.IsEndpointOwner(CallerId, CallerEndpointId).Should().BeTrue();
        call.IsEndpointOwner(RecipientId, RecipientEndpointId).Should().BeTrue();
    }

    [Fact]
    public void IsEndpointOwner_WrongEndpoint_ReturnsFalse()
    {
        var call = CreateConnectingCall();

        call.IsEndpointOwner(CallerId, RecipientEndpointId).Should().BeFalse();
        call.IsEndpointOwner(RecipientId, CallerEndpointId).Should().BeFalse();
    }

    [Fact]
    public void End_ActiveCall_CalculatesDurationAndCleansState()
    {
        var call = CreateActiveCall();
        call.End(CallerId, Now.AddSeconds(40));

        call.Status.Should().Be(CallStatus.Completed);
        call.TerminationReason.Should().Be(CallTerminationReason.HangUp);
        call.DurationSeconds.Should().Be(30);
        call.EndedAt.Should().Be(Now.AddSeconds(40));
        call.CallerEndpointHash.Should().BeNull();
        call.RecipientEndpointHash.Should().BeNull();
        call.CallerLastHeartbeatAt.Should().BeNull();
        call.RecipientLastHeartbeatAt.Should().BeNull();
        call.CallerMediaConnected.Should().BeFalse();
        call.RecipientMediaConnected.Should().BeFalse();
    }

    [Fact]
    public void End_AlreadyCompleted_PreservesHistory()
    {
        var call = CreateActiveCall();
        call.End(CallerId, Now.AddSeconds(40));
        call.End(RecipientId, Now.AddSeconds(50));

        call.EndedAt.Should().Be(Now.AddSeconds(40));
        call.DurationSeconds.Should().Be(30);
    }

    [Fact]
    public void MarkMissedCallAsRead_Recipient_RecordsTimestamp()
    {
        var call = CreateCall();
        call.MarkAsMissed(Now.AddSeconds(30));
        call.MarkMissedCallAsRead(RecipientId, Now.AddSeconds(40));

        call.MissedCallReadAt.Should().Be(Now.AddSeconds(40));
    }

    [Fact]
    public void MarkMissedCallAsRead_AlreadyRead_PreservesTimestamp()
    {
        var call = CreateCall();
        call.MarkAsMissed(Now.AddSeconds(30));
        call.MarkMissedCallAsRead(RecipientId, Now.AddSeconds(40));
        call.MarkMissedCallAsRead(RecipientId, Now.AddSeconds(50));

        call.MissedCallReadAt.Should().Be(Now.AddSeconds(40));
    }

    private static CallSession CreateCall()
    {
        return CallSession.Create(
            ConversationId,
            CallerId,
            RecipientId,
            CallType.Audio,
            CallerEndpointId,
            Now,
            RingingTimeout);
    }

    private static CallSession CreateConnectingCall()
    {
        var call = CreateCall();
        call.Accept(
            RecipientId,
            RecipientEndpointId,
            Now.AddSeconds(5),
            ConnectionTimeout);
        return call;
    }

    private static CallSession CreateActiveCall()
    {
        var call = CreateConnectingCall();
        var generation = call.MediaConnectionGeneration;
        call.ConfirmMediaConnection(CallerId, generation, Now.AddSeconds(8));
        call.ConfirmMediaConnection(RecipientId, generation, Now.AddSeconds(10));
        return call;
    }
}