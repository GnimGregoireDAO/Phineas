using FluentAssertions;
using Moq;
using Phineas.Application.Calling;
using Phineas.Application.Messaging;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;

namespace Phineas.Tests.Application.Calling;

public sealed class CallAuthorizationTests
{
    private readonly CallTestContext context = new();
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Fact]
    public async Task InitiateAsync_UnknownUser_ThrowsAccessDenied()
    {
        var userId = Guid.NewGuid();
        context.Users.Setup(r => r.GetByIdAsync(userId, Ct))
            .ReturnsAsync((AppUser?)null);

        var act = () => context.Service.InitiateAsync(
            userId, context.CreateInput(), Ct);

        await act.Should().ThrowAsync<CallAccessDeniedException>();
        VerifyNoMutation();
    }

    [Fact]
    public async Task InitiateAsync_InactiveCaller_ThrowsAccessDenied()
    {
        context.Caller.IsActive = false;
        var act = () => context.Service.InitiateAsync(
            context.Caller.Id, context.CreateInput(), Ct);
        await act.Should().ThrowAsync<CallAccessDeniedException>();
        VerifyNoMutation();
    }

    [Fact]
    public async Task InitiateAsync_InactiveRecipient_ThrowsAccessDenied()
    {
        context.Recipient.IsActive = false;
        var act = () => context.Service.InitiateAsync(
            context.Caller.Id, context.CreateInput(), Ct);
        await act.Should().ThrowAsync<CallAccessDeniedException>();
        VerifyNoMutation();
    }

    [Fact]
    public async Task InitiateAsync_UserWithoutRole_ThrowsAccessDenied()
    {
        context.Caller.Roles.Clear();
        var act = () => context.Service.InitiateAsync(
            context.Caller.Id, context.CreateInput(), Ct);
        await act.Should().ThrowAsync<CallAccessDeniedException>();
        VerifyNoMutation();
    }

    [Fact]
    public async Task InitiateAsync_ExternalUser_ThrowsNotFound()
    {
        var act = () => context.Service.InitiateAsync(
            context.ExternalUser.Id, context.CreateInput(), Ct);
        await act.Should().ThrowAsync<ConversationNotFoundException>();
        VerifyNoMutation();
    }

    [Fact]
    public async Task GetByIdAsync_ExternalUser_ThrowsNotFound()
    {
        var call = context.CreateRingingCall();
        var act = () => context.Service.GetByIdAsync(
            context.ExternalUser.Id, call.Id, Ct);
        await act.Should().ThrowAsync<CallNotFoundException>();
        VerifyNoMutation();
    }

    [Fact]
    public async Task AcceptAsync_Caller_ThrowsAccessDenied()
    {
        var call = context.CreateRingingCall();
        var act = () => context.Service.AcceptAsync(
            context.Caller.Id, call.Id, context.CallerEndpointId, Ct);
        await act.Should().ThrowAsync<CallAccessDeniedException>();
        call.Status.Should().Be(CallStatus.Ringing);
        VerifyNoMutation();
    }

    [Fact]
    public async Task DeclineAsync_Caller_ThrowsAccessDenied()
    {
        var call = context.CreateRingingCall();
        var act = () => context.Service.DeclineAsync(
            context.Caller.Id, call.Id, Ct);
        await act.Should().ThrowAsync<CallAccessDeniedException>();
        call.Status.Should().Be(CallStatus.Ringing);
        VerifyNoMutation();
    }

    [Fact]
    public async Task CancelAsync_Recipient_ThrowsAccessDenied()
    {
        var call = context.CreateRingingCall();
        var act = () => context.Service.CancelAsync(
            context.Recipient.Id, call.Id,
            context.RecipientEndpointId, Ct);
        await act.Should().ThrowAsync<CallAccessDeniedException>();
        call.Status.Should().Be(CallStatus.Ringing);
        VerifyNoMutation();
    }

    [Fact]
    public async Task EndAsync_WrongEndpoint_ThrowsConflict()
    {
        var call = context.CreateActiveCall();
        var act = () => context.Service.EndAsync(
            context.Caller.Id, call.Id, Guid.NewGuid(), Ct);
        await act.Should().ThrowAsync<CallConflictException>();
        call.Status.Should().Be(CallStatus.Active);
        VerifyNoMutation();
    }

    [Fact]
    public async Task AuthorizeSignalingAsync_ExternalUser_ThrowsNotFound()
    {
        var call = context.CreateConnectingCall();
        var act = () => context.Service.AuthorizeSignalingAsync(
            context.ExternalUser.Id, call.Id, Guid.NewGuid(),
            call.MediaConnectionGeneration, Ct);
        await act.Should().ThrowAsync<CallNotFoundException>();
        VerifyNoMutation();
    }

    [Fact]
    public async Task AuthorizeSignalingAsync_WrongEndpoint_ThrowsConflict()
    {
        var call = context.CreateConnectingCall();
        var act = () => context.Service.AuthorizeSignalingAsync(
            context.Caller.Id, call.Id, context.RecipientEndpointId,
            call.MediaConnectionGeneration, Ct);
        await act.Should().ThrowAsync<CallConflictException>();
        VerifyNoMutation();
    }

    [Fact]
    public async Task AuthorizeSignalingAsync_RingingCall_ThrowsConflict()
    {
        var call = context.CreateRingingCall();
        var act = () => context.Service.AuthorizeSignalingAsync(
            context.Caller.Id, call.Id, context.CallerEndpointId, 1, Ct);
        await act.Should().ThrowAsync<CallConflictException>();
        VerifyNoMutation();
    }

    [Fact]
    public async Task AuthorizeSignalingAsync_HeartbeatExpired_ThrowsExpired()
    {
        var call = context.CreateActiveCall();
        context.Clock.Advance(context.Options.HeartbeatTimeout);
        var act = () => context.Service.AuthorizeSignalingAsync(
            context.Caller.Id, call.Id, context.CallerEndpointId,
            call.MediaConnectionGeneration, Ct);
        await act.Should().ThrowAsync<CallExpiredException>();
        VerifyNoMutation();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AuthorizeSignalingAsync_ValidParticipant_ReturnsContext(bool isCaller)
    {
        var call = context.CreateConnectingCall();
        var userId = isCaller ? context.Caller.Id : context.Recipient.Id;
        var endpointId = isCaller ? context.CallerEndpointId : context.RecipientEndpointId;

        var result = await context.Service.AuthorizeSignalingAsync(
            userId, call.Id, endpointId,
            call.MediaConnectionGeneration, Ct);

        result.CallId.Should().Be(call.Id);
        result.CurrentUserId.Should().Be(userId);
        result.Generation.Should().Be(call.MediaConnectionGeneration);
        VerifyNoMutation();
    }

    [Fact]
    public async Task InitiateAsync_UnsupportedRole_ThrowsAccessDenied()
    {
        context.Caller.Roles.Clear();
        context.Caller.Roles.Add(new Role { Name = "UnsupportedRole" });

        var act = () => context.Service.InitiateAsync(
            context.Caller.Id, context.CreateInput(), Ct);

        await act.Should().ThrowAsync<CallAccessDeniedException>();
        VerifyNoMutation();
    }

    [Fact]
    public async Task GetHistoryAsync_ExternalUser_ThrowsNotFound()
    {
        var act = () => context.Service.GetHistoryAsync(
            context.ExternalUser.Id, context.Conversation.Id, 1, 20, Ct);

        await act.Should().ThrowAsync<ConversationNotFoundException>();
        context.Repository.Verify(r => r.ListByConversationAsync(
            It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Never);
        VerifyNoMutation();
    }

    [Fact]
    public async Task EndAsync_ExternalUser_ThrowsNotFound()
    {
        var call = context.CreateActiveCall();
        var act = () => context.Service.EndAsync(
            context.ExternalUser.Id, call.Id, Guid.NewGuid(), Ct);

        await act.Should().ThrowAsync<CallNotFoundException>();
        call.Status.Should().Be(CallStatus.Active);
        VerifyNoMutation();
    }

    [Fact]
    public async Task MarkMissedCallAsReadAsync_Caller_ThrowsAccessDenied()
    {
        var call = context.CreateMissedCall();
        var act = () => context.Service.MarkMissedCallAsReadAsync(
            context.Caller.Id, call.Id, Ct);

        await act.Should().ThrowAsync<CallAccessDeniedException>();
        call.MissedCallReadAt.Should().BeNull();
        VerifyNoMutation();
    }

    [Fact]
    public async Task AuthorizeSignalingAsync_TerminalCall_ThrowsConflict()
    {
        var call = context.CreateMissedCall();
        var act = () => context.Service.AuthorizeSignalingAsync(
            context.Caller.Id, call.Id, context.CallerEndpointId, 1, Ct);

        await act.Should().ThrowAsync<CallConflictException>();
        VerifyNoMutation();
    }

    [Fact]
    public async Task AuthorizeSignalingAsync_InactiveOtherParticipant_ThrowsAccessDenied()
    {
        var call = context.CreateConnectingCall();
        context.Recipient.IsActive = false;
        var act = () => context.Service.AuthorizeSignalingAsync(
            context.Caller.Id, call.Id, context.CallerEndpointId,
            call.MediaConnectionGeneration, Ct);

        await act.Should().ThrowAsync<CallAccessDeniedException>();
        VerifyNoMutation();
    }

    [Fact]
    public async Task AuthorizeSignalingAsync_ObsoleteGeneration_ThrowsConflict()
    {
        var call = context.CreateActiveCall();
        var previousGeneration = call.MediaConnectionGeneration;
        context.Clock.Advance(TimeSpan.FromSeconds(10));
        call.ReportMediaDisconnected(
            context.Caller.Id, previousGeneration, context.Clock.GetUtcNow(),
            context.Options.ReconnectionTimeout);
        call.MediaConnectionGeneration.Should().BeGreaterThan(previousGeneration);

        var act = () => context.Service.AuthorizeSignalingAsync(
            context.Caller.Id, call.Id, context.CallerEndpointId,
            previousGeneration, Ct);

        await act.Should().ThrowAsync<CallConflictException>();
        VerifyNoMutation();
    }

    [Fact]
    public async Task AuthorizeSignalingAsync_ConnectionExpired_ThrowsExpired()
    {
        var call = context.CreateConnectingCall();
        context.Clock.Advance(context.Options.ConnectionTimeout);
        var act = () => context.Service.AuthorizeSignalingAsync(
            context.Caller.Id, call.Id, context.CallerEndpointId,
            call.MediaConnectionGeneration, Ct);

        await act.Should().ThrowAsync<CallExpiredException>();
        VerifyNoMutation();
    }

    [Fact]
    public async Task AuthorizeSignalingAsync_ReconnectionExpired_ThrowsExpired()
    {
        var call = context.CreateActiveCall();
        context.Clock.Advance(TimeSpan.FromSeconds(10));
        call.ReportMediaDisconnected(
            context.Caller.Id, call.MediaConnectionGeneration,
            context.Clock.GetUtcNow(), context.Options.ReconnectionTimeout);
        context.Clock.Advance(context.Options.ReconnectionTimeout);

        var act = () => context.Service.AuthorizeSignalingAsync(
            context.Caller.Id, call.Id, context.CallerEndpointId,
            call.MediaConnectionGeneration, Ct);

        await act.Should().ThrowAsync<CallExpiredException>();
        VerifyNoMutation();
    }

    private void VerifyNoMutation()
    {
        context.Repository.Verify(r => r.TryCreateAsync(
            It.IsAny<CallSession>(), It.IsAny<CancellationToken>()), Times.Never);
        context.Repository.Verify(r => r.TryUpdateAsync(
            It.IsAny<CallSession>(), It.IsAny<CancellationToken>()), Times.Never);
        context.RateLimiter.Verify(r => r.TryAcquireAsync(
            It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        context.Notifier.VerifyNoOtherCalls();
    }
}