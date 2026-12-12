using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Moq;
using Phineas.Api.Hubs;
using Phineas.Application.Calling;
using Phineas.Domain.Enums;

namespace Phineas.Tests.Api;

public sealed class SignalRCallNotifierTests
{
    private readonly Mock<IClientProxy> proxy = new();
    private readonly Mock<IHubClients> clients = new();
    private readonly Mock<IHubContext<CallingHub>> hub = new();
    private readonly RecordingLogger logger = new();
    private readonly Guid callerId = Guid.NewGuid();
    private readonly Guid recipientId = Guid.NewGuid();
    private JsonElement published;
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    public SignalRCallNotifierTests()
    {
        hub.Setup(x => x.Clients).Returns(clients.Object);
        clients.Setup(x => x.Group(It.IsAny<string>())).Returns(proxy.Object);
        proxy.Setup(x => x.SendCoreAsync(It.IsAny<string>(), It.IsAny<object?[]>(), It.IsAny<CancellationToken>()))
            .Callback<string, object?[], CancellationToken>((_, args, _) =>
            {
                args.Should().ContainSingle();
                published = ((JsonElement)args[0]!).Clone();
            }).Returns(Task.CompletedTask);
    }

    private SignalRCallNotifier CreateNotifier() => new(hub.Object, logger);

    private CallResponse CreateCall(CallStatus status = CallStatus.Ringing) => new(
        Guid.NewGuid(), Guid.NewGuid(), callerId, recipientId, CallType.Audio, status,
        status == CallStatus.Missed ? CallTerminationReason.RingingTimeout : null,
        Now, Now.AddSeconds(30), null, null, false, false, 0,
        status == CallStatus.Missed ? Now.AddSeconds(30) : null,
        null, null, null, 0, status == CallStatus.Missed ? Now.AddSeconds(30) : Now);

    private void VerifyTarget(Guid userId, string eventName)
    {
        clients.Verify(
            x => x.Group($"calling:user:{userId:D}"),
            Times.Once);

        clients.Verify(
            x => x.Group(It.IsAny<string>()),
            Times.Once);

        clients.VerifyGet(x => x.All, Times.Never);

        proxy.Verify(
            x => x.SendCoreAsync(
                eventName,
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        proxy.VerifyNoOtherCalls();
        clients.VerifyNoOtherCalls();
    }

    private void VerifyCall(CallResponse call)
    {
        published.GetProperty("id").GetGuid().Should().Be(call.Id);
        published.GetProperty("conversationId").GetGuid().Should().Be(call.ConversationId);
        published.GetProperty("callerId").GetGuid().Should().Be(call.CallerId);
        published.GetProperty("recipientId").GetGuid().Should().Be(call.RecipientId);
        published.GetProperty("status").GetString().Should().Be(call.Status.ToString());
        published.GetProperty("type").GetString().Should().Be(call.Type.ToString());
    }

    [Fact]
    public async Task IncomingCall_TargetsOnlyRecipient()
    {
        await CreateNotifier().NotifyIncomingCallAsync(recipientId, CreateCall(), CancellationToken.None);
        VerifyTarget(recipientId, "IncomingCall");
    }

    [Fact]
    public async Task IncomingCall_PublishesCallPayload()
    {
        var call = CreateCall();
        await CreateNotifier().NotifyIncomingCallAsync(recipientId, call, CancellationToken.None);
        VerifyCall(call);
        published.GetProperty("ringingExpiresAt").GetDateTimeOffset().Should().Be(call.RingingExpiresAt);
    }

    [Fact]
    public async Task CallUpdated_TargetsOnlySpecifiedUser()
    {
        await CreateNotifier().NotifyCallUpdatedAsync(callerId, CreateCall(), CancellationToken.None);
        VerifyTarget(callerId, "CallUpdated");
    }

    [Fact]
    public async Task CallUpdated_PublishesMediaState()
    {
        var call = CreateCall() with { Status = CallStatus.Active, AcceptedAt = Now.AddSeconds(1), ConnectedAt = Now.AddSeconds(2), CallerMediaConnected = true, RecipientMediaConnected = true, MediaConnectionGeneration = 1, ServerTime = Now.AddSeconds(2) };
        await CreateNotifier().NotifyCallUpdatedAsync(recipientId, call, CancellationToken.None);
        VerifyCall(call);
        published.GetProperty("callerMediaConnected").GetBoolean().Should().BeTrue();
        published.GetProperty("recipientMediaConnected").GetBoolean().Should().BeTrue();
        published.GetProperty("mediaConnectionGeneration").GetInt32().Should().Be(1);
        published.GetProperty("connectedAt").GetDateTimeOffset().Should().Be(call.ConnectedAt!.Value);
    }

    [Fact]
    public async Task MissedCall_TargetsOnlyRecipient()
    {
        await CreateNotifier().NotifyMissedCallAsync(recipientId, CreateCall(CallStatus.Missed), CancellationToken.None);
        VerifyTarget(recipientId, "MissedCall");
    }

    [Fact]
    public async Task MissedCall_PublishesTerminationReason()
    {
        var call = CreateCall(CallStatus.Missed);
        await CreateNotifier().NotifyMissedCallAsync(recipientId, call, CancellationToken.None);
        VerifyCall(call);
        published.GetProperty("terminationReason").GetString().Should().Be("RingingTimeout");
        published.GetProperty("endedAt").GetDateTimeOffset().Should().Be(call.EndedAt!.Value);
        published.GetProperty("durationSeconds").GetInt64().Should().Be(0);
    }

    [Fact]
    public async Task MissedCallRead_TargetsOnlySpecifiedUser()
    {
        await CreateNotifier().NotifyMissedCallReadAsync(recipientId, Guid.NewGuid(), CancellationToken.None);
        VerifyTarget(recipientId, "MissedCallRead");
    }

    [Fact]
    public async Task MissedCallRead_PublishesOnlyCallId()
    {
        var id = Guid.NewGuid();
        await CreateNotifier().NotifyMissedCallReadAsync(recipientId, id, CancellationToken.None);
        published.EnumerateObject().Select(x => x.Name).Should().Equal("callId");
        published.GetProperty("callId").GetGuid().Should().Be(id);
    }

    [Fact]
    public async Task CallPayload_ContainsOnlyApprovedMetadata()
    {
        await CreateNotifier().NotifyIncomingCallAsync(recipientId, CreateCall(), CancellationToken.None);
        published.EnumerateObject().Select(x => x.Name).Should().BeEquivalentTo(new[]
        {
            "id", "conversationId", "callerId", "recipientId", "type", "status", "terminationReason",
            "createdAt", "ringingExpiresAt", "acceptedAt", "connectedAt", "callerMediaConnected",
            "recipientMediaConnected", "mediaConnectionGeneration", "endedAt", "connectionExpiresAt",
            "reconnectionExpiresAt", "missedCallReadAt", "durationSeconds", "serverTime"
        });
    }

    [Fact]
    public async Task SignalRFailure_LogsOnlySafeErrorMetadata()
    {
        const string secret = "private-sdp-test-marker";
        proxy.Setup(x => x.SendCoreAsync(It.IsAny<string>(), It.IsAny<object?[]>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException(secret));
        await CreateNotifier().NotifyIncomingCallAsync(recipientId, CreateCall(), CancellationToken.None);
        logger.Entries.Should().ContainSingle();
        var entry = logger.Entries.Single();
        entry.Level.Should().Be(LogLevel.Warning);
        entry.Message.Should().Contain("IncomingCall").And.Contain("InvalidOperationException").And.NotContain(secret);
        entry.Exception.Should().BeNull();
    }

    [Fact]
    public async Task SignalRFailure_DoesNotPropagate()
    {
        proxy.Setup(x => x.SendCoreAsync(It.IsAny<string>(), It.IsAny<object?[]>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SignalR unavailable"));
        var notifier = CreateNotifier();
        Func<Task> action = () => notifier.NotifyCallUpdatedAsync(callerId, CreateCall(), CancellationToken.None);
        await action.Should().NotThrowAsync();
        VerifyTarget(callerId, "CallUpdated");
    }

    [Fact]
    public async Task CancelledNotification_DoesNotPropagate()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        CancellationToken observed = default;
        proxy.Setup(x => x.SendCoreAsync(It.IsAny<string>(), It.IsAny<object?[]>(), It.IsAny<CancellationToken>()))
            .Returns((string _, object?[] _, CancellationToken token) =>
            {
                observed = token;
                return Task.FromCanceled(token);
            });
        Func<Task> action = () => CreateNotifier().NotifyMissedCallReadAsync(recipientId, Guid.NewGuid(), cancellation.Token);
        await action.Should().NotThrowAsync();
        observed.IsCancellationRequested.Should().BeTrue();
        VerifyTarget(recipientId, "MissedCallRead");
    }
    private sealed class RecordingLogger : ILogger<SignalRCallNotifier>
    {
        public List<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, formatter(state, exception), exception));
        }
    }
}
