using System.Net;
using Microsoft.EntityFrameworkCore;
using FluentAssertions;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class ConversationsEndpointsTests(
    PhineasApiFactory factory)
{
    private const string ConversationsUrl =
        "/api/v1/conversations";

    private readonly HttpClient client =
        factory.CreateClient();

    private static HttpRequestMessage Request(
        HttpMethod method,
        string url,
        AppUser user) =>
        new HttpRequestMessage(method, url)
            .AsUser(user.ClerkUserId, user.Email);

    private async Task<(AppUser Sender, AppUser Recipient, AppUser Outsider)>
        SeedUsersAsync()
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
            Request(HttpMethod.Post, ConversationsUrl, sender)
                .WithJson(new
                {
                    recipientId = recipient.Id
                }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = await JsonResponse.ReadAsync(response);

        return document.RootElement
            .GetProperty("id")
            .GetGuid();
    }

    [PostgresFact]
    public async Task List_WithoutIdentity_IsUnauthorized()
    {
        await factory.ResetDataAsync();

        var response = await client.GetAsync(ConversationsUrl);

        response.StatusCode.Should()
            .Be(HttpStatusCode.Unauthorized);
    }

    [PostgresFact]
    public async Task List_WithoutRole_IsForbidden()
    {
        await factory.ResetDataAsync();

        await factory.SeedUserAsync(
            "clerk_bootstrap",
            "director@test.local",
            UserRoleNames.Director);

        var user = await factory.SeedUserAsync(
            "clerk_no_role",
            "norole@test.local",
            null);

        await using (var db = factory.CreateDbContext())
        {
            var storedUser = await db.AppUsers
                .Include(user => user.Roles)
                .SingleAsync(u => u.Id == user.Id);

            storedUser.Roles.Should().BeEmpty();
        }

        var response = await client.SendAsync(
            Request(HttpMethod.Get, ConversationsUrl, user));

        response.StatusCode.Should()
            .Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Create_WithReversedParticipants_ReturnsSameConversation()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, _) = await SeedUsersAsync();

        var firstId = await CreateConversationAsync(
            sender,
            recipient);

        var secondId = await CreateConversationAsync(
            recipient,
            sender);

        secondId.Should().Be(firstId);

        await using var db = factory.CreateDbContext();

        var count = await db.Conversations.CountAsync();

        count.Should().Be(1);
    }

    [PostgresFact]
    public async Task Create_Concurrently_CreatesOnlyOneConversation()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, _) = await SeedUsersAsync();

        var conversationIds = await Task.WhenAll(
            CreateConversationAsync(sender, recipient),
            CreateConversationAsync(recipient, sender));

        conversationIds.Distinct()
            .Should().ContainSingle();

        await using var db = factory.CreateDbContext();

        var count = await db.Conversations.CountAsync();

        count.Should().Be(1);
    }

    [PostgresFact]
    public async Task Create_WithSelf_IsBadRequest()
    {
        await factory.ResetDataAsync();

        var (sender, _, _) = await SeedUsersAsync();

        var response = await client.SendAsync(
            Request(HttpMethod.Post, ConversationsUrl, sender)
                .WithJson(new
                {
                    recipientId = sender.Id
                }));

        response.StatusCode.Should()
            .Be(HttpStatusCode.BadRequest);
    }

    [PostgresFact]
    public async Task Create_WithInactiveRecipient_IsForbidden()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, _) = await SeedUsersAsync();

        await using (var db = factory.CreateDbContext())
        {
            var user = await db.AppUsers.SingleAsync(
                user => user.Id == recipient.Id);

            user.IsActive = false;

            await db.SaveChangesAsync();
        }

        var response = await client.SendAsync(
            Request(HttpMethod.Post, ConversationsUrl, sender)
                .WithJson(new
                {
                    recipientId = recipient.Id
                }));

        response.StatusCode.Should()
            .Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task GetConversation_AsOutsider_IsNotFound()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, outsider) =
            await SeedUsersAsync();

        var id = await CreateConversationAsync(
            sender,
            recipient);

        var response = await client.SendAsync(
            Request(
                HttpMethod.Get,
                $"{ConversationsUrl}/{id}",
                outsider));

        response.StatusCode.Should()
            .Be(HttpStatusCode.NotFound);
    }

    [PostgresFact]
    public async Task GetMessages_AsOutsider_IsNotFound()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, outsider) =
            await SeedUsersAsync();

        var id = await CreateConversationAsync(
            sender,
            recipient);

        var response = await client.SendAsync(
            Request(
                HttpMethod.Get,
                $"{ConversationsUrl}/{id}/messages",
                outsider));

        response.StatusCode.Should()
            .Be(HttpStatusCode.NotFound);
    }
    [PostgresFact]
    public async Task SendMessage_AsOutsider_IsNotFound()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, outsider) =
            await SeedUsersAsync();

        var id = await CreateConversationAsync(
            sender,
            recipient);

        var response = await client.SendAsync(
            Request(
                HttpMethod.Post,
                $"{ConversationsUrl}/{id}/messages",
                outsider)
            .WithJson(new
            {
                content = "Unauthorized message"
            }));

        response.StatusCode.Should()
            .Be(HttpStatusCode.NotFound);

        await using var db = factory.CreateDbContext();

        var count = await db.Messages.CountAsync();

        count.Should().Be(0);
    }


    [PostgresFact]
    public async Task MarkAsRead_AsOutsider_IsNotFound()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, outsider) =
            await SeedUsersAsync();

        var id = await CreateConversationAsync(
            sender,
            recipient);

        var response = await client.SendAsync(
            Request(
                HttpMethod.Put,
                $"{ConversationsUrl}/{id}/read",
                outsider)
            .WithJson(new
            {
                lastReadSequence = 0
            }));

        response.StatusCode.Should()
            .Be(HttpStatusCode.NotFound);
    }
    [PostgresFact]
    public async Task SendMessage_PersistsMessage_AndRecipientCanReadIt()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, _) = await SeedUsersAsync();

        var id = await CreateConversationAsync(
            sender,
            recipient);

        var url = $"{ConversationsUrl}/{id}/messages";

        var sent = await client.SendAsync(
            Request(HttpMethod.Post, url, sender)
                .WithJson(new
                {
                    content = "Bonjour, le véhicule est prêt."
                }));

        sent.StatusCode.Should().Be(HttpStatusCode.Created);

        using var sentBody = await JsonResponse.ReadAsync(sent);

        var messageId = sentBody.RootElement
            .GetProperty("id")
            .GetGuid();

        sentBody.RootElement
            .GetProperty("senderId")
            .GetGuid()
            .Should().Be(sender.Id);

        sentBody.RootElement
            .GetProperty("sequenceNumber")
            .GetInt64()
            .Should().Be(1);

        // Vérifier la persistance dans PostgreSQL.
        await using (var db = factory.CreateDbContext())
        {
            var stored = await db.Messages.SingleAsync(
                message => message.Id == messageId);

            stored.Content.Should()
                .Be("Bonjour, le véhicule est prêt.");

            stored.SenderId.Should().Be(sender.Id);
            stored.ConversationId.Should().Be(id);
        }

        // Récupérer le message avec une nouvelle requête.
        var history = await client.SendAsync(
            Request(HttpMethod.Get, url, recipient));

        history.StatusCode.Should().Be(HttpStatusCode.OK);

        using var historyBody =
            await JsonResponse.ReadAsync(history);

        var messages = historyBody.RootElement
            .GetProperty("items")
            .EnumerateArray()
            .ToArray();

        messages.Should().ContainSingle();

        messages[0].GetProperty("id")
            .GetGuid()
            .Should().Be(messageId);

        messages[0].GetProperty("content")
            .GetString()
            .Should().Be("Bonjour, le véhicule est prêt.");
    }
    [PostgresFact]
    public async Task SendMessage_WithEmptyContent_IsBadRequest()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, _) = await SeedUsersAsync();

        var id = await CreateConversationAsync(
            sender,
            recipient);

        var response = await client.SendAsync(
            Request(
                HttpMethod.Post,
                $"{ConversationsUrl}/{id}/messages",
                sender)
            .WithJson(new
            {
                content = "   "
            }));

        response.StatusCode.Should()
            .Be(HttpStatusCode.BadRequest);
    }
    [PostgresFact]
    public async Task SendMessage_WithOversizedContent_IsBadRequest()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, _) = await SeedUsersAsync();

        var id = await CreateConversationAsync(
            sender,
            recipient);

        var response = await client.SendAsync(
            Request(
                HttpMethod.Post,
                $"{ConversationsUrl}/{id}/messages",
                sender)
            .WithJson(new
            {
                content = new string('a', 4001)
            }));

        response.StatusCode.Should()
            .Be(HttpStatusCode.BadRequest);
    }
    [PostgresFact]
    public async Task MarkAsRead_UpdatesUnreadCount()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, _) = await SeedUsersAsync();

        var id = await CreateConversationAsync(
            sender,
            recipient);

        var url = $"{ConversationsUrl}/{id}";

        var sent = await client.SendAsync(
            Request(
                HttpMethod.Post,
                $"{url}/messages",
                sender)
            .WithJson(new
            {
                content = "New message"
            }));

        sent.StatusCode.Should().Be(HttpStatusCode.Created);

        var before = await client.SendAsync(
            Request(HttpMethod.Get, url, recipient));

        before.StatusCode.Should().Be(HttpStatusCode.OK);

        using var beforeBody =
            await JsonResponse.ReadAsync(before);

        beforeBody.RootElement
            .GetProperty("unreadCount")
            .GetInt32()
            .Should().Be(1);

        var marked = await client.SendAsync(
            Request(
                HttpMethod.Put,
                $"{url}/read",
                recipient)
            .WithJson(new
            {
                lastReadSequence = 1
            }));

        marked.StatusCode.Should().Be(HttpStatusCode.OK);

        var after = await client.SendAsync(
            Request(HttpMethod.Get, url, recipient));

        after.StatusCode.Should().Be(HttpStatusCode.OK);

        using var afterBody =
            await JsonResponse.ReadAsync(after);

        afterBody.RootElement
            .GetProperty("unreadCount")
            .GetInt32()
            .Should().Be(0);

        afterBody.RootElement
            .GetProperty("lastReadSequence")
            .GetInt64()
            .Should().Be(1);

        await using var db = factory.CreateDbContext();

        var readState = await db.ConversationReadStates
            .SingleAsync(state =>
                state.ConversationId == id &&
                state.UserId == recipient.Id);

        readState.LastReadSequence.Should().Be(1);
    }

    [PostgresFact]
    public async Task List_UnreadCount_WithoutReadState_IsCorrect()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, _) = await SeedUsersAsync();

        var id = await CreateConversationAsync(
            sender,
            recipient);

        var url = $"{ConversationsUrl}/{id}/messages";

        for (var i = 1; i <= 2; i++)
        {
            var sent = await client.SendAsync(
                Request(HttpMethod.Post, url, sender)
                    .WithJson(new
                    {
                        content = $"Message {i}"
                    }));

            sent.StatusCode.Should()
                .Be(HttpStatusCode.Created);
        }

        await using (var db = factory.CreateDbContext())
        {
            var exists = await db.ConversationReadStates
                .AnyAsync(state =>
                    state.ConversationId == id &&
                    state.UserId == recipient.Id);

            exists.Should().BeFalse();
        }

        var response = await client.SendAsync(
            Request(
                HttpMethod.Get,
                ConversationsUrl,
                recipient));

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var document =
            await JsonResponse.ReadAsync(response);

        var items = document.RootElement
            .GetProperty("items")
            .EnumerateArray()
            .ToArray();

        items.Should().ContainSingle();

        var conversation = items[0];

        conversation.GetProperty("id")
            .GetGuid()
            .Should().Be(id);

        conversation.GetProperty("lastReadSequence")
            .GetInt64()
            .Should().Be(0);

        conversation.GetProperty("unreadCount")
            .GetInt32()
            .Should().Be(2);

        conversation.GetProperty("lastMessage")
            .GetProperty("content")
            .GetString()
            .Should().Be("Message 2");
    }

    [PostgresFact]
    public async Task List_OwnMessages_AreNotCountedAsUnread()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, _) = await SeedUsersAsync();

        var id = await CreateConversationAsync(
            sender,
            recipient);

        var sent = await client.SendAsync(
            Request(
                HttpMethod.Post,
                $"{ConversationsUrl}/{id}/messages",
                sender)
            .WithJson(new
            {
                content = "My own message"
            }));

        sent.StatusCode.Should()
            .Be(HttpStatusCode.Created);

        var response = await client.SendAsync(
            Request(
                HttpMethod.Get,
                ConversationsUrl,
                sender));

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var document =
            await JsonResponse.ReadAsync(response);

        var items = document.RootElement
            .GetProperty("items")
            .EnumerateArray()
            .ToArray();

        items.Should().ContainSingle();

        items[0].GetProperty("unreadCount")
            .GetInt32()
            .Should().Be(0);
    }

    [PostgresFact]
    public async Task SendMessage_Concurrently_AssignsUniqueSequences()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, _) = await SeedUsersAsync();

        var id = await CreateConversationAsync(
            sender,
            recipient);

        var url = $"{ConversationsUrl}/{id}/messages";

        var requests = Enumerable.Range(1, 10)
            .Select(index =>
                client.SendAsync(
                    Request(
                        HttpMethod.Post,
                        url,
                        index % 2 == 0 ? sender : recipient)
                    .WithJson(new
                    {
                        content = $"Message {index}"
                    })))
            .ToArray();

        var responses = await Task.WhenAll(requests);

        foreach (var response in responses)
        {
            response.StatusCode.Should()
                .Be(HttpStatusCode.Created);
        }

        await using var db = factory.CreateDbContext();

        var messages = await db.Messages
            .Where(message => message.ConversationId == id)
            .OrderBy(message => message.SequenceNumber)
            .ToListAsync();

        messages.Should().HaveCount(10);

        messages.Select(message => message.SequenceNumber)
            .Should().Equal(
                Enumerable.Range(1, 10)
                    .Select(number => (long)number));

        var conversation = await db.Conversations
            .SingleAsync(conversation => conversation.Id == id);

        conversation.LastMessageSequence.Should().Be(10);
    }

    [PostgresFact]
    public async Task MarkAsRead_OlderSequence_DoesNotMoveCursorBack()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, _) = await SeedUsersAsync();

        var id = await CreateConversationAsync(
            sender,
            recipient);

        var url = $"{ConversationsUrl}/{id}";

        for (var i = 1; i <= 5; i++)
        {
            var sent = await client.SendAsync(
                Request(
                    HttpMethod.Post,
                    $"{url}/messages",
                    sender)
                .WithJson(new
                {
                    content = $"Message {i}"
                }));

            sent.StatusCode.Should()
                .Be(HttpStatusCode.Created);
        }

        var firstRead = await client.SendAsync(
            Request(
                HttpMethod.Put,
                $"{url}/read",
                recipient)
            .WithJson(new
            {
                lastReadSequence = 4
            }));

        firstRead.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        var olderRead = await client.SendAsync(
            Request(
                HttpMethod.Put,
                $"{url}/read",
                recipient)
            .WithJson(new
            {
                lastReadSequence = 2
            }));

        olderRead.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var body = await JsonResponse.ReadAsync(olderRead);

        body.RootElement
            .GetProperty("lastReadSequence")
            .GetInt64()
            .Should().Be(4);

        await using var db = factory.CreateDbContext();

        var state = await db.ConversationReadStates
            .SingleAsync(state =>
                state.ConversationId == id &&
                state.UserId == recipient.Id);

        state.LastReadSequence.Should().Be(4);

        var response = await client.SendAsync(
            Request(HttpMethod.Get, url, recipient));

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        using var conversation =
            await JsonResponse.ReadAsync(response);

        conversation.RootElement
            .GetProperty("unreadCount")
            .GetInt32()
            .Should().Be(1);
    }

    [PostgresFact]
    public async Task SendMessage_ClientSuppliedSenderId_IsIgnored()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, outsider) =
            await SeedUsersAsync();

        var id = await CreateConversationAsync(
            sender,
            recipient);

        var response = await client.SendAsync(
            Request(
                HttpMethod.Post,
                $"{ConversationsUrl}/{id}/messages",
                sender)
            .WithJson(new
            {
                content = "Identity spoofing test",
                senderId = outsider.Id
            }));

        response.StatusCode.Should()
            .Be(HttpStatusCode.Created);

        using var body =
            await JsonResponse.ReadAsync(response);

        body.RootElement
            .GetProperty("senderId")
            .GetGuid()
            .Should().Be(sender.Id);

        await using var db = factory.CreateDbContext();

        var message = await db.Messages.SingleAsync();

        message.SenderId.Should().Be(sender.Id);
        message.SenderId.Should().NotBe(outsider.Id);
    }

    [PostgresFact]
    public async Task GetMessages_Pagination_ReturnsCorrectOrder()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, _) = await SeedUsersAsync();

        var id = await CreateConversationAsync(
            sender,
            recipient);

        var url = $"{ConversationsUrl}/{id}/messages";

        for (var i = 1; i <= 7; i++)
        {
            var sent = await client.SendAsync(
                Request(HttpMethod.Post, url, sender)
                    .WithJson(new
                    {
                        content = $"Message {i}"
                    }));

            sent.StatusCode.Should()
                .Be(HttpStatusCode.Created);
        }

        long[][] expectedPages =
        [
            [7, 6, 5],
            [4, 3, 2],
            [1]
        ];

        for (var page = 1; page <= 3; page++)
        {
            var response = await client.SendAsync(
                Request(
                    HttpMethod.Get,
                    $"{url}?page={page}&pageSize=3",
                    recipient));

            response.StatusCode.Should()
                .Be(HttpStatusCode.OK);

            using var body =
                await JsonResponse.ReadAsync(response);

            var root = body.RootElement;

            root.GetProperty("totalCount")
                .GetInt32()
                .Should().Be(7);

            root.GetProperty("page")
                .GetInt32()
                .Should().Be(page);

            root.GetProperty("pageSize")
                .GetInt32()
                .Should().Be(3);

            var sequences = root
                .GetProperty("items")
                .EnumerateArray()
                .Select(item =>
                    item.GetProperty("sequenceNumber")
                        .GetInt64())
                .ToArray();

            sequences.Should().Equal(
                expectedPages[page - 1]);
        }
    }

    [PostgresFact]
    public async Task List_Pagination_ReturnsOnlyUserConversations()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, outsider) =
            await SeedUsersAsync();

        var firstId = await CreateConversationAsync(
            sender,
            recipient);

        var secondId = await CreateConversationAsync(
            sender,
            outsider);

        var privateId = await CreateConversationAsync(
            recipient,
            outsider);

        var receivedIds = new List<Guid>();

        for (var page = 1; page <= 2; page++)
        {
            var response = await client.SendAsync(
                Request(
                    HttpMethod.Get,
                    $"{ConversationsUrl}?page={page}&pageSize=1",
                    sender));

            response.StatusCode.Should()
                .Be(HttpStatusCode.OK);

            using var body =
                await JsonResponse.ReadAsync(response);

            var root = body.RootElement;

            root.GetProperty("totalCount")
                .GetInt32()
                .Should().Be(2);

            root.GetProperty("page")
                .GetInt32()
                .Should().Be(page);

            root.GetProperty("pageSize")
                .GetInt32()
                .Should().Be(1);

            var items = root
                .GetProperty("items")
                .EnumerateArray()
                .ToArray();

            items.Should().ContainSingle();

            receivedIds.Add(
                items[0].GetProperty("id").GetGuid());
        }

        receivedIds.Should().BeEquivalentTo(
            new[] { firstId, secondId });

        receivedIds.Should().NotContain(privateId);
    }

    [PostgresFact]
    public async Task List_InvalidPagination_IsBadRequest()
    {
        await factory.ResetDataAsync();

        var (sender, _, _) = await SeedUsersAsync();

        string[] invalidQueries =
        [
            "page=0&pageSize=20",
            "page=-1&pageSize=20",
            "page=1&pageSize=0",
            "page=1&pageSize=101",
            "page=2147483647&pageSize=100"
        ];

        foreach (var query in invalidQueries)
        {
            var response = await client.SendAsync(
                Request(
                    HttpMethod.Get,
                    $"{ConversationsUrl}?{query}",
                    sender));

            response.StatusCode.Should()
                .Be(HttpStatusCode.BadRequest);
        }
    }

    [PostgresFact]
    public async Task SendMessage_RateLimit_ReturnsTooManyRequests()
    {
        await factory.ResetDataAsync();

        var (sender, recipient, _) =
            await SeedUsersAsync();

        var id = await CreateConversationAsync(
            sender,
            recipient);

        var url = $"{ConversationsUrl}/{id}/messages";

        for (var i = 1; i <= 30; i++)
        {
            var response = await client.SendAsync(
                Request(HttpMethod.Post, url, sender)
                    .WithJson(new
                    {
                        content = $"Message {i}"
                    }));

            response.StatusCode.Should()
                .Be(HttpStatusCode.Created);
        }

        var rejected = await client.SendAsync(
            Request(HttpMethod.Post, url, sender)
                .WithJson(new
                {
                    content = "Message 31"
                }));

        rejected.StatusCode.Should()
            .Be(HttpStatusCode.TooManyRequests);

        var recipientResponse = await client.SendAsync(
            Request(HttpMethod.Post, url, recipient)
                .WithJson(new
                {
                    content = "Recipient message"
                }));

        recipientResponse.StatusCode.Should()
            .Be(HttpStatusCode.Created);

        await using var db = factory.CreateDbContext();

        var senderCount = await db.Messages.CountAsync(
            message =>
                message.ConversationId == id &&
                message.SenderId == sender.Id);

        senderCount.Should().Be(30);

        var totalCount = await db.Messages.CountAsync(
            message => message.ConversationId == id);

        totalCount.Should().Be(31);
    }
}
