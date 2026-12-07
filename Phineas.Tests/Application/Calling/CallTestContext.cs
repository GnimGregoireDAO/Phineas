using Moq;
using Phineas.Application.Calling;
using Phineas.Application.Messaging;
using Phineas.Application.Users.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Tests.Support;

namespace Phineas.Tests.Application.Calling;

internal sealed class CallTestContext
{
    public static readonly DateTimeOffset Now =
        new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    public Mock<ICallRepository> Repository { get; } = new();
    public Mock<IConversationRepository> Conversations { get; } = new();
    public Mock<IAppUserRepository> Users { get; } = new();
    public Mock<ICallNotifier> Notifier { get; } = new();
    public Mock<ICallInvitationRateLimiter> RateLimiter { get; } = new();
    public CallingOptions Options { get; } = new();
    public ManualTimeProvider Clock { get; } = new(Now);

    public AppUser Caller { get; } =
        CreateUser("caller", UserRoleNames.Director);
    public AppUser Recipient { get; } =
        CreateUser("recipient", UserRoleNames.SalesAdvisor);
    public AppUser ExternalUser { get; } =
        CreateUser("external", UserRoleNames.MechanicPreparer);

    public Guid CallerEndpointId { get; } = Guid.NewGuid();
    public Guid RecipientEndpointId { get; } = Guid.NewGuid();
    public Conversation Conversation { get; }
    public CallService Service { get; }

    public CallTestContext()
    {
        Conversation = new Conversation
        {
            UserOneId = Caller.Id,
            UserOne = Caller,
            UserTwoId = Recipient.Id,
            UserTwo = Recipient,
            CreatedAt = Now
        };

        RegisterUser(Caller);
        RegisterUser(Recipient);
        RegisterUser(ExternalUser);

        Conversations
            .Setup(r => r.GetByIdAsync(
                Conversation.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Conversation);

        RateLimiter
            .Setup(r => r.TryAcquireAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CallInvitationRateLimitResult(true, null));

        Repository
            .Setup(r => r.TryCreateAsync(
                It.IsAny<CallSession>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        Repository
            .Setup(r => r.TryUpdateAsync(
                It.IsAny<CallSession>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Notifier
            .Setup(n => n.NotifyIncomingCallAsync(
                It.IsAny<Guid>(),
                It.IsAny<CallResponse>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Notifier
            .Setup(n => n.NotifyCallUpdatedAsync(
                It.IsAny<Guid>(),
                It.IsAny<CallResponse>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Notifier
            .Setup(n => n.NotifyMissedCallAsync(
                It.IsAny<Guid>(),
                It.IsAny<CallResponse>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Notifier
            .Setup(n => n.NotifyMissedCallReadAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        Service = new CallService(
            Repository.Object,
            Conversations.Object,
            Users.Object,
            Notifier.Object,
            RateLimiter.Object,
            Options,
            Clock);
    }

    public InitiateCallInput CreateInput(CallType type = CallType.Audio)
    {
        return new InitiateCallInput(
            Conversation.Id,
            type,
            CallerEndpointId);
    }

    public CallSession CreateRingingCall(CallType type = CallType.Audio)
    {
        var call = CallSession.Create(
            Conversation.Id,
            Caller.Id,
            Recipient.Id,
            type,
            CallerEndpointId,
            Clock.GetUtcNow(),
            Options.RingingTimeout);

        RegisterCall(call);
        return call;
    }

    public CallSession CreateConnectingCall()
    {
        var call = CreateRingingCall();
        Clock.Advance(TimeSpan.FromSeconds(5));
        call.Accept(
            Recipient.Id,
            RecipientEndpointId,
            Clock.GetUtcNow(),
            Options.ConnectionTimeout);
        return call;
    }

    public CallSession CreateActiveCall()
    {
        var call = CreateConnectingCall();
        Clock.Advance(TimeSpan.FromSeconds(3));
        call.ConfirmMediaConnection(
            Caller.Id,
            call.MediaConnectionGeneration,
            Clock.GetUtcNow());
        Clock.Advance(TimeSpan.FromSeconds(2));
        call.ConfirmMediaConnection(
            Recipient.Id,
            call.MediaConnectionGeneration,
            Clock.GetUtcNow());
        return call;
    }

    public CallSession CreateMissedCall()
    {
        var call = CreateRingingCall();
        Clock.Advance(Options.RingingTimeout);
        call.MarkAsMissed(Clock.GetUtcNow());
        return call;
    }

    public void RegisterCall(CallSession call)
    {
        Repository
            .Setup(r => r.GetByIdAsync(
                call.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(call);
    }

    public void RegisterUser(AppUser user)
    {
        Users
            .Setup(r => r.GetByIdAsync(
                user.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
    }

    private static AppUser CreateUser(string name, string role)
    {
        return new AppUser
        {
            ClerkUserId = $"test_{name}",
            Email = $"{name}@example.com",
            DisplayName = name,
            IsActive = true,
            Roles = new HashSet<Role>
            {
                new Role { Name = role }
            }
        };
    }
}