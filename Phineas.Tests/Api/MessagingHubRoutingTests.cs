using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Phineas.Application.Messaging;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class MessagingHubRoutingTests(
    PhineasApiFactory factory)
{
    private const string ConversationsUrl =
        "/api/v1/conversations";

    private readonly HttpClient client =
        factory.CreateClient();

    private HubConnection CreateConnection(AppUser user)
    {
        return new HubConnectionBuilder()
            .WithUrl(
                new Uri(client.BaseAddress!, "/hubs/messaging"),
                options =>
                {
                    options.Transports =
                        HttpTransportType.LongPolling;

                    options.HttpMessageHandlerFactory =
                        _ => factory.Server.CreateHandler();

                    options.Headers[TestAuthHandler.SubjectHeader] =
                        user.ClerkUserId;

                    options.Headers[TestAuthHandler.EmailHeader] =
                        user.Email;

                    options.Headers[TestAuthHandler.NameHeader] =
                        user.DisplayName;
                })
            .Build();
    }

    private static HttpRequestMessage Request(
        HttpMethod method,
        string url,
        AppUser user) =>
        new HttpRequestMessage(method, url)
            .AsUser(user.ClerkUserId, user.Email);

    private async Task<(
        AppUser Sender,
        AppUser Recipient,
        AppUser Outsider)> SeedUsersAsync()
    {
        var sender = await factory.SeedUserAsync(
            "clerk_sender",
            "sender@test.local",
            UserRoleNames.Director);

        var recipient = await factory.SeedUserAsync(
            "clerk_recipient",
            "recipient@test.local",
            UserRoleNames.SalesAdvisor);

        var outsider = await factory.SeedUserAsync(
            "clerk_outsider",
            "outsider@test.local",
            UserRoleNames.MechanicPreparer);

        return (sender, recipient, outsider);
    }

    private async Task<Guid> CreateConversationAsync(
        AppUser sender,
        AppUser recipient)
    {
        var response = await client.SendAsync(
            Request(
                HttpMethod.Post,
                ConversationsUrl,
                sender)
            .WithJson(new
            {
                recipientId = recipient.Id
            }));

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var document =
            await JsonResponse.ReadAsync(response);

        return document.RootElement
            .GetProperty("id")
            .GetGuid();
    }

    private async Task<Guid> SendMessageAsync(
        AppUser sender,
        Guid conversationId,
        string content)
    {
        var response = await client.SendAsync(
            Request(
                HttpMethod.Post,
                $"{ConversationsUrl}/{conversationId}/messages",
                sender)
            .WithJson(new
            {
                content
            }));

        response.StatusCode.Should()
            .Be(HttpStatusCode.Created);

        using var document =
            await JsonResponse.ReadAsync(response);

        return document.RootElement
            .GetProperty("id")
            .GetGuid();
    }

    private static TaskCompletionSource<JsonElement>
        CreateEventReceiver(
            HubConnection connection,
            string eventName)
    {
        var receiver =
            new TaskCompletionSource<JsonElement>(
                TaskCreationOptions.RunContinuationsAsynchronously);

        connection.On<JsonElement>(
            eventName,
            payload =>
            {
                receiver.TrySetResult(payload.Clone());
            });

        return receiver;
    }

    private async Task WaitForGroupRegistrationAsync(
        AppUser user,
        HubConnection connection)
    {
        var receiver = CreateEventReceiver(
            connection,
            "ConversationCreated");

        await using var scope =
            factory.Services.CreateAsyncScope();

        var notifier = scope.ServiceProvider
            .GetRequiredService<IMessageNotifier>();

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(10));

        var probeId = Guid.NewGuid();

        while (!receiver.Task.IsCompleted)
        {
            timeout.Token.ThrowIfCancellationRequested();

            await notifier.NotifyConversationCreatedAsync(
                user.Id,
                probeId,
                timeout.Token);

            await Task.WhenAny(
                receiver.Task,
                Task.Delay(100, timeout.Token));
        }

        var payload = await receiver.Task;

        payload.GetProperty("conversationId")
            .GetGuid()
            .Should().Be(probeId);
    }

    [PostgresFact]
    public async Task ConversationCreated_TargetsOnlyRecipient()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, outsider) =
            await SeedUsersAsync();

        await using var senderConnection =
            CreateConnection(sender);

        await using var recipientConnection =
            CreateConnection(recipient);

        await using var outsiderConnection =
            CreateConnection(outsider);

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(20));

        await Task.WhenAll(
            senderConnection.StartAsync(timeout.Token),
            recipientConnection.StartAsync(timeout.Token),
            outsiderConnection.StartAsync(timeout.Token));

        await WaitForGroupRegistrationAsync(
            sender, senderConnection);

        await WaitForGroupRegistrationAsync(
            recipient, recipientConnection);

        await WaitForGroupRegistrationAsync(
            outsider, outsiderConnection);

        var senderEvent = CreateEventReceiver(
            senderConnection,
            "ConversationCreated");

        var recipientEvent = CreateEventReceiver(
            recipientConnection,
            "ConversationCreated");

        var outsiderEvent = CreateEventReceiver(
            outsiderConnection,
            "ConversationCreated");

        var conversationId =
            await CreateConversationAsync(sender, recipient);

        var payload = await recipientEvent.Task
            .WaitAsync(TimeSpan.FromSeconds(10));

        payload.GetProperty("conversationId")
            .GetGuid()
            .Should().Be(conversationId);

        var observationWindow =
            Task.Delay(TimeSpan.FromSeconds(1));

        var completed = await Task.WhenAny(
            senderEvent.Task,
            outsiderEvent.Task,
            observationWindow);

        completed.Should().BeSameAs(observationWindow);

        senderEvent.Task.IsCompleted.Should().BeFalse();
        outsiderEvent.Task.IsCompleted.Should().BeFalse();
    }

    [PostgresFact]
    public async Task ConversationCreated_ExistingConversation_DoesNotNotify()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, _) =
            await SeedUsersAsync();

        var firstId =
            await CreateConversationAsync(sender, recipient);

        await using var senderConnection =
            CreateConnection(sender);

        await using var recipientConnection =
            CreateConnection(recipient);

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(20));

        await Task.WhenAll(
            senderConnection.StartAsync(timeout.Token),
            recipientConnection.StartAsync(timeout.Token));

        await WaitForGroupRegistrationAsync(
            sender, senderConnection);

        await WaitForGroupRegistrationAsync(
            recipient, recipientConnection);

        var senderEvent = CreateEventReceiver(
            senderConnection,
            "ConversationCreated");

        var recipientEvent = CreateEventReceiver(
            recipientConnection,
            "ConversationCreated");

        var secondId =
            await CreateConversationAsync(sender, recipient);

        var thirdId =
            await CreateConversationAsync(recipient, sender);

        secondId.Should().Be(firstId);
        thirdId.Should().Be(firstId);

        var observationWindow =
            Task.Delay(TimeSpan.FromSeconds(1));

        var completed = await Task.WhenAny(
            senderEvent.Task,
            recipientEvent.Task,
            observationWindow);

        completed.Should().BeSameAs(observationWindow);

        senderEvent.Task.IsCompleted.Should().BeFalse();
        recipientEvent.Task.IsCompleted.Should().BeFalse();

        await using var db = factory.CreateDbContext();

        var count = await db.Conversations.CountAsync();

        count.Should().Be(1);
    }

    [PostgresFact]
    public async Task ConversationCreated_ConcurrentRequests_NotifiesOnlyOnce()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, outsider) =
            await SeedUsersAsync();

        await using var senderConnection =
            CreateConnection(sender);

        await using var recipientConnection =
            CreateConnection(recipient);

        await using var outsiderConnection =
            CreateConnection(outsider);

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(30));

        await Task.WhenAll(
            senderConnection.StartAsync(timeout.Token),
            recipientConnection.StartAsync(timeout.Token),
            outsiderConnection.StartAsync(timeout.Token));

        await WaitForGroupRegistrationAsync(
            sender, senderConnection);

        await WaitForGroupRegistrationAsync(
            recipient, recipientConnection);

        await WaitForGroupRegistrationAsync(
            outsider, outsiderConnection);

        var notifications =
            new ConcurrentQueue<(Guid UserId, Guid ConversationId)>();

        var firstNotification =
            new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

        void RegisterReceiver(
            HubConnection connection,
            Guid userId)
        {
            connection.On<JsonElement>(
                "ConversationCreated",
                payload =>
                {
                    var conversationId = payload
                        .GetProperty("conversationId")
                        .GetGuid();

                    notifications.Enqueue(
                        (userId, conversationId));

                    firstNotification.TrySetResult(true);
                });
        }

        RegisterReceiver(senderConnection, sender.Id);
        RegisterReceiver(recipientConnection, recipient.Id);
        RegisterReceiver(outsiderConnection, outsider.Id);

        var conversationIds = await Task.WhenAll(
            CreateConversationAsync(sender, recipient),
            CreateConversationAsync(recipient, sender));

        conversationIds.Distinct()
            .Should().ContainSingle();

        var conversationId = conversationIds[0];

        await firstNotification.Task
            .WaitAsync(TimeSpan.FromSeconds(10));

        await Task.Delay(TimeSpan.FromSeconds(1));

        var received = notifications
            .Where(notification =>
                notification.ConversationId == conversationId)
            .ToArray();

        received.Should().ContainSingle();

        new[] { sender.Id, recipient.Id }
            .Should().Contain(received[0].UserId);

        received[0].UserId.Should().NotBe(outsider.Id);

        await using var db = factory.CreateDbContext();

        var count = await db.Conversations.CountAsync();

        count.Should().Be(1);
    }

    [PostgresFact]
    public async Task MessageReceived_TargetsOnlyRecipient()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, outsider) =
            await SeedUsersAsync();

        var conversationId =
            await CreateConversationAsync(sender, recipient);

        await using var senderConnection =
            CreateConnection(sender);

        await using var recipientConnection =
            CreateConnection(recipient);

        await using var outsiderConnection =
            CreateConnection(outsider);

        var senderEvent = CreateEventReceiver(
            senderConnection,
            "MessageReceived");

        var recipientEvent = CreateEventReceiver(
            recipientConnection,
            "MessageReceived");

        var outsiderEvent = CreateEventReceiver(
            outsiderConnection,
            "MessageReceived");

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(20));

        await Task.WhenAll(
            senderConnection.StartAsync(timeout.Token),
            recipientConnection.StartAsync(timeout.Token),
            outsiderConnection.StartAsync(timeout.Token));

        await WaitForGroupRegistrationAsync(
            sender, senderConnection);

        await WaitForGroupRegistrationAsync(
            recipient, recipientConnection);

        await WaitForGroupRegistrationAsync(
            outsider, outsiderConnection);

        var messageId = await SendMessageAsync(
            sender,
            conversationId,
            "Bonjour, le véhicule est prêt.");

        var payload = await recipientEvent.Task
            .WaitAsync(TimeSpan.FromSeconds(10));

        payload.GetProperty("messageId")
            .GetGuid()
            .Should().Be(messageId);

        payload.GetProperty("conversationId")
            .GetGuid()
            .Should().Be(conversationId);

        payload.GetProperty("sequenceNumber")
            .GetInt64()
            .Should().Be(1);

        var properties = payload
            .EnumerateObject()
            .Select(property => property.Name)
            .ToArray();

        properties.Should().BeEquivalentTo(
            new[]
            {
                "messageId",
                "conversationId",
                "sequenceNumber"
            });

        var observationWindow =
            Task.Delay(TimeSpan.FromSeconds(1));

        var completed = await Task.WhenAny(
            senderEvent.Task,
            outsiderEvent.Task,
            observationWindow);

        completed.Should().BeSameAs(observationWindow);

        senderEvent.Task.IsCompleted.Should().BeFalse();
        outsiderEvent.Task.IsCompleted.Should().BeFalse();

        await using var db = factory.CreateDbContext();

        var storedMessage = await db.Messages
            .SingleAsync(message => message.Id == messageId);

        storedMessage.SenderId.Should().Be(sender.Id);

        storedMessage.Content.Should()
            .Be("Bonjour, le véhicule est prêt.");
    }

    [PostgresFact]
    public async Task Client_CannotJoinArbitraryGroup()
    {
        await factory.ResetDataAsync();

        var (_, recipient, outsider) =
            await SeedUsersAsync();

        await using var connection =
            CreateConnection(outsider);

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(20));

        await connection.StartAsync(timeout.Token);

        await WaitForGroupRegistrationAsync(
            outsider, connection);

        Func<Task> attempt = () =>
            connection.InvokeAsync(
                "JoinGroup",
                $"messaging:user:{recipient.Id:D}",
                timeout.Token);

        await attempt.Should()
            .ThrowAsync<Microsoft.AspNetCore.SignalR.HubException>();
    }

    [PostgresFact]
    public async Task Reconnect_MissedMessagesRemainAvailable()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, _) =
            await SeedUsersAsync();

        var conversationId =
            await CreateConversationAsync(sender, recipient);

        await using var connection =
            CreateConnection(recipient);

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(30));

        await connection.StartAsync(timeout.Token);

        await WaitForGroupRegistrationAsync(
            recipient, connection);

        await connection.StopAsync(timeout.Token);

        var firstMessageId = await SendMessageAsync(
            sender,
            conversationId,
            "Premier message hors connexion.");

        var secondMessageId = await SendMessageAsync(
            sender,
            conversationId,
            "Deuxième message hors connexion.");

        await connection.StartAsync(timeout.Token);

        await WaitForGroupRegistrationAsync(
            recipient, connection);

        var response = await client.SendAsync(
            Request(
                HttpMethod.Get,
                $"{ConversationsUrl}/{conversationId}/messages",
                recipient));

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var document =
            await JsonResponse.ReadAsync(response);

        var ids = document.RootElement
            .GetProperty("items")
            .EnumerateArray()
            .Select(item =>
                item.GetProperty("id").GetGuid())
            .ToArray();

        ids.Should().Contain(firstMessageId);
        ids.Should().Contain(secondMessageId);

        var conversationResponse = await client.SendAsync(
            Request(
                HttpMethod.Get,
                $"{ConversationsUrl}/{conversationId}",
                recipient));

        conversationResponse.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var conversationDocument =
            await JsonResponse.ReadAsync(conversationResponse);

        conversationDocument.RootElement
            .GetProperty("unreadCount")
            .GetInt32()
            .Should().Be(2);

        var readResponse = await client.SendAsync(
            Request(
                HttpMethod.Put,
                $"{ConversationsUrl}/{conversationId}/read",
                recipient)
            .WithJson(new
            {
                lastReadSequence = 2
            }));

        readResponse.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        var updatedResponse = await client.SendAsync(
            Request(
                HttpMethod.Get,
                $"{ConversationsUrl}/{conversationId}",
                recipient));

        updatedResponse.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var updatedDocument =
            await JsonResponse.ReadAsync(updatedResponse);

        updatedDocument.RootElement
            .GetProperty("unreadCount")
            .GetInt32()
            .Should().Be(0);

        var receiver = CreateEventReceiver(
            connection,
            "MessageReceived");

        var thirdMessageId = await SendMessageAsync(
            sender,
            conversationId,
            "Message après reconnexion.");

        var payload = await receiver.Task
            .WaitAsync(TimeSpan.FromSeconds(10));

        payload.GetProperty("messageId")
            .GetGuid()
            .Should().Be(thirdMessageId);

        payload.GetProperty("sequenceNumber")
            .GetInt64()
            .Should().Be(3);
    }
}
