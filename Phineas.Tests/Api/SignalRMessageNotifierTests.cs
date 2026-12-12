using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Phineas.Api.Hubs;
using Phineas.Application.Messaging;

namespace Phineas.Tests.Api;

public sealed class SignalRMessageNotifierTests
{
    private readonly Mock<IClientProxy> proxy = new();
    private readonly Mock<IHubClients> clients = new();
    private readonly Mock<IHubContext<MessagingHub>> hub = new();

    private readonly Guid recipientId = Guid.NewGuid();
    private readonly Guid conversationId = Guid.NewGuid();
    private readonly Guid senderId = Guid.NewGuid();

    public SignalRMessageNotifierTests()
    {
        clients
            .Setup(mock => mock.Group(
                $"messaging:user:{recipientId:D}"))
            .Returns(proxy.Object);

        hub
            .Setup(mock => mock.Clients)
            .Returns(clients.Object);
    }

    private SignalRMessageNotifier CreateNotifier() =>
        new(
            hub.Object,
            NullLogger<SignalRMessageNotifier>.Instance);

    private MessageResponse CreateMessage() =>
        new(
            Guid.NewGuid(),
            conversationId,
            senderId,
            "Private message",
            DateTimeOffset.UtcNow,
            1);

    [Fact]
    public async Task NotifyMessageReceivedAsync_TargetsOnlyRecipient()
    {
        var message = CreateMessage();

        proxy
            .Setup(mock => mock.SendCoreAsync(
                "MessageReceived",
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await CreateNotifier().NotifyMessageReceivedAsync(
            recipientId,
            message,
            CancellationToken.None);

        clients.Verify(
            mock => mock.Group(
                $"messaging:user:{recipientId:D}"),
            Times.Once);

        clients.Verify(
            mock => mock.Group(It.IsAny<string>()),
            Times.Once);

        clients.VerifyGet(
            mock => mock.All,
            Times.Never);

        proxy.Verify(
            mock => mock.SendCoreAsync(
                "MessageReceived",
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task NotifyMessageReceivedAsync_PublishesMinimalPayload()
    {
        object?[]? published = null;

        proxy
            .Setup(mock => mock.SendCoreAsync(
                "MessageReceived",
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, object?[], CancellationToken>(
                (_, args, _) => published = args)
            .Returns(Task.CompletedTask);

        var message = CreateMessage();

        await CreateNotifier().NotifyMessageReceivedAsync(
            recipientId,
            message,
            CancellationToken.None);

        published.Should().NotBeNull();
        published!.Should().ContainSingle();

        var payload = published[0]!;
        var type = payload.GetType();

        type.GetProperties()
            .Select(property => property.Name)
            .OrderBy(name => name)
            .Should().Equal(
                "ConversationId",
                "MessageId",
                "SequenceNumber");

        type.GetProperty("MessageId")!
            .GetValue(payload)
            .Should().Be(message.Id);

        type.GetProperty("ConversationId")!
            .GetValue(payload)
            .Should().Be(message.ConversationId);

        type.GetProperty("SequenceNumber")!
            .GetValue(payload)
            .Should().Be(message.SequenceNumber);
    }
    [Fact]
    public async Task NotifyConversationCreatedAsync_TargetsOnlyRecipient()
    {
        proxy
            .Setup(mock => mock.SendCoreAsync(
                "ConversationCreated",
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await CreateNotifier().NotifyConversationCreatedAsync(
            recipientId,
            conversationId,
            CancellationToken.None);

        clients.Verify(
            mock => mock.Group(
                $"messaging:user:{recipientId:D}"),
            Times.Once);

        clients.VerifyGet(
            mock => mock.All,
            Times.Never);

        proxy.Verify(
            mock => mock.SendCoreAsync(
                "ConversationCreated",
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
    [Fact]
    public async Task NotifyReadStateUpdatedAsync_TargetsOnlyCurrentUser()
    {
        const long lastReadSequence = 5;

        object?[]? published = null;

        proxy
            .Setup(mock => mock.SendCoreAsync(
                "ReadStateUpdated",
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, object?[], CancellationToken>(
                (_, args, _) => published = args)
            .Returns(Task.CompletedTask);

        await CreateNotifier().NotifyReadStateUpdatedAsync(
            recipientId,
            conversationId,
            lastReadSequence,
            CancellationToken.None);

        clients.Verify(
            mock => mock.Group(
                $"messaging:user:{recipientId:D}"),
            Times.Once);

        clients.VerifyGet(
            mock => mock.All,
            Times.Never);

        published.Should().NotBeNull();
        published!.Should().ContainSingle();

        var payload = published![0]!;
        var type = payload.GetType();

        type.GetProperty("ConversationId")!
            .GetValue(payload)
            .Should().Be(conversationId);

        type.GetProperty("LastReadSequence")!
            .GetValue(payload)
            .Should().Be(lastReadSequence);
    }
    [Fact]
    public async Task NotifyMessageReceivedAsync_WhenSignalRFails_DoesNotThrow()
    {
        proxy
            .Setup(mock => mock.SendCoreAsync(
                "MessageReceived",
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(
                new InvalidOperationException(
                    "SignalR unavailable"));

        var message = CreateMessage();

        Func<Task> action = () =>
            CreateNotifier().NotifyMessageReceivedAsync(
                recipientId,
                message,
                CancellationToken.None);

        await action.Should().NotThrowAsync();

        proxy.Verify(
            mock => mock.SendCoreAsync(
                "MessageReceived",
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
