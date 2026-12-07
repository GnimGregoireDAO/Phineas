using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Infrastructure.Persistence;
using Phineas.Infrastructure.Persistence.Repositories;
using Phineas.Tests.Support;

namespace Phineas.Tests.Infrastructure;

[Collection("postgres")]
public sealed class CallRepositoryTests(PostgresDatabaseFixture fixture)
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly DateTimeOffset Now =
        new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan RingingTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan HeartbeatTimeout = TimeSpan.FromSeconds(60);

    [PostgresFact]
    public async Task TryCreateAsync_ValidCall_PersistsCallAndReservations()
    {
        await using var db = fixture.CreateContext();
        var (conversation, caller, recipient) = await SeedConversationAsync(db);
        var call = CreateCall(conversation.Id, caller.Id, recipient.Id);

        (await new CallRepository(db).TryCreateAsync(call, Ct)).Should().BeTrue();

        await using var verification = fixture.CreateContext();
        var saved = await verification.CallSessions.AsNoTracking()
            .SingleAsync(c => c.Id == call.Id, Ct);
        saved.Status.Should().Be(CallStatus.Ringing);
        saved.CreatedAt.Should().Be(Now);
        saved.RingingExpiresAt.Should().Be(Now.Add(RingingTimeout));
        (await verification.ActiveCallReservations.CountAsync(
            r => r.CallSessionId == call.Id, Ct)).Should().Be(2);
    }

    [PostgresFact]
    public async Task TryUpdateAsync_ConnectedCall_PersistsHeartbeats()
    {
        await using var db = fixture.CreateContext();
        var (conversation, caller, recipient) = await SeedConversationAsync(db);
        var call = CreateCall(conversation.Id, caller.Id, recipient.Id);
        var repository = new CallRepository(db);

        (await repository.TryCreateAsync(call, Ct)).Should().BeTrue();
        ActivateCall(call);
        (await repository.TryUpdateAsync(call, Ct)).Should().BeTrue();

        var heartbeatAt = Now.AddSeconds(20);
        call.RecordHeartbeat(caller.Id, call.MediaConnectionGeneration, heartbeatAt)
            .Should().BeTrue();
        (await repository.TryUpdateAsync(call, Ct)).Should().BeTrue();

        await using var verification = fixture.CreateContext();
        var saved = await verification.CallSessions.SingleAsync(
            c => c.Id == call.Id, Ct);
        saved.Status.Should().Be(CallStatus.Active);
        saved.CallerLastHeartbeatAt.Should().Be(heartbeatAt);
        saved.RecipientLastHeartbeatAt.Should().Be(Now.AddSeconds(10));
        saved.GetHeartbeatExpiresAt(HeartbeatTimeout)
            .Should().Be(Now.AddSeconds(70));
    }

    [PostgresFact]
    public async Task TryUpdateAsync_TerminalCall_ReleasesReservations()
    {
        await using var db = fixture.CreateContext();
        var (conversation, caller, recipient) = await SeedConversationAsync(db);
        var call = CreateCall(conversation.Id, caller.Id, recipient.Id);
        var repository = new CallRepository(db);

        (await repository.TryCreateAsync(call, Ct)).Should().BeTrue();
        ActivateCall(call);
        (await repository.TryUpdateAsync(call, Ct)).Should().BeTrue();
        call.End(caller.Id, Now.AddSeconds(40));
        (await repository.TryUpdateAsync(call, Ct)).Should().BeTrue();

        await using var verification = fixture.CreateContext();
        var saved = await verification.CallSessions.SingleAsync(c => c.Id == call.Id, Ct);
        saved.Status.Should().Be(CallStatus.Completed);
        saved.TerminationReason.Should().Be(CallTerminationReason.HangUp);
        saved.DurationSeconds.Should().Be(30L);
        saved.EndedAt.Should().Be(Now.AddSeconds(40));
        saved.CallerLastHeartbeatAt.Should().BeNull();
        saved.RecipientLastHeartbeatAt.Should().BeNull();
        saved.CallerEndpointHash.Should().BeNull();
        saved.RecipientEndpointHash.Should().BeNull();
        (await verification.ActiveCallReservations.CountAsync(
            r => r.CallSessionId == call.Id, Ct)).Should().Be(0);
        var readerRepository = new CallRepository(verification);
        (await readerRepository.GetCurrentCallAsync(caller.Id, Ct)).Should().BeNull();
        (await readerRepository.GetCurrentCallAsync(recipient.Id, Ct)).Should().BeNull();

        var nextCall = CallSession.Create(
            conversation.Id,
            caller.Id,
            recipient.Id,
            CallType.Audio,
            Guid.NewGuid(),
            Now.AddSeconds(45),
            RingingTimeout);
        (await readerRepository.TryCreateAsync(nextCall, Ct)).Should().BeTrue();
    }

    [PostgresFact]
    public async Task TryCreateAsync_ValidCall_ReservesCorrectParticipants()
    {
        await using var db = fixture.CreateContext();
        var (conversation, caller, recipient) = await SeedConversationAsync(db);
        var call = CreateCall(conversation.Id, caller.Id, recipient.Id);
        (await new CallRepository(db).TryCreateAsync(call, Ct)).Should().BeTrue();
        await using var verification = fixture.CreateContext();
        var reservations = await verification.ActiveCallReservations.AsNoTracking()
            .Where(r => r.CallSessionId == call.Id).ToListAsync(Ct);
        reservations.Should().HaveCount(2);
        reservations.Select(r => r.UserId).Should().BeEquivalentTo(new[] { caller.Id, recipient.Id });
    }

    [PostgresFact]
    public async Task GetByIdAsync_ExistingCall_ReturnsCall()
    {
        await using var db = fixture.CreateContext();
        var (conversation, caller, recipient) = await SeedConversationAsync(db);
        var call = CreateCall(conversation.Id, caller.Id, recipient.Id);
        (await new CallRepository(db).TryCreateAsync(call, Ct)).Should().BeTrue();
        await using var reader = fixture.CreateContext();
        var result = await new CallRepository(reader).GetByIdAsync(call.Id, Ct);
        result.Should().NotBeNull();
        result!.ConversationId.Should().Be(conversation.Id);
        result.CallerId.Should().Be(caller.Id);
        result.RecipientId.Should().Be(recipient.Id);
        reader.Entry(result).State.Should().Be(EntityState.Unchanged);
    }

    [PostgresFact]
    public async Task GetByIdAsync_UnknownCall_ReturnsNull()
    {
        await using var db = fixture.CreateContext();
        (await new CallRepository(db).GetByIdAsync(Guid.NewGuid(), Ct)).Should().BeNull();
    }

    [PostgresFact]
    public async Task GetCurrentCallAsync_CallerAndRecipient_ReturnCall()
    {
        await using var db = fixture.CreateContext();
        var (conversation, caller, recipient) = await SeedConversationAsync(db);
        var call = CreateCall(conversation.Id, caller.Id, recipient.Id);
        (await new CallRepository(db).TryCreateAsync(call, Ct)).Should().BeTrue();
        var repository = new CallRepository(db);
        (await repository.GetCurrentCallAsync(caller.Id, Ct))!.Id.Should().Be(call.Id);
        (await repository.GetCurrentCallAsync(recipient.Id, Ct))!.Id.Should().Be(call.Id);
    }

    [PostgresFact]
    public async Task GetCurrentCallAsync_UserWithoutCall_ReturnsNull()
    {
        await using var db = fixture.CreateContext();
        var (_, caller, _) = await SeedConversationAsync(db);
        (await new CallRepository(db).GetCurrentCallAsync(caller.Id, Ct)).Should().BeNull();
    }

    [PostgresFact]
    public async Task TryCreateAsync_BusyCaller_ReturnsFalse()
    {
        await using var db = fixture.CreateContext();
        var (conversation, caller, recipient) = await SeedConversationAsync(db);
        var thirdUser = CreateUser();
        db.AppUsers.Add(thirdUser);
        var secondConversation = CreateConversation(caller.Id, thirdUser.Id);
        db.Conversations.Add(secondConversation);
        await db.SaveChangesAsync(Ct);

        var repository = new CallRepository(db);
        var firstCall = CreateCall(conversation.Id, caller.Id, recipient.Id);
        var secondCall = CreateCall(secondConversation.Id, caller.Id, thirdUser.Id);

        (await repository.TryCreateAsync(firstCall, Ct)).Should().BeTrue();
        (await repository.TryCreateAsync(secondCall, Ct)).Should().BeFalse();

        await using var verification = fixture.CreateContext();
        (await verification.CallSessions.AnyAsync(c => c.Id == secondCall.Id, Ct))
            .Should().BeFalse();
        (await verification.ActiveCallReservations.AnyAsync(
            r => r.UserId == thirdUser.Id, Ct)).Should().BeFalse();
    }

    [PostgresFact]
    public async Task TryCreateAsync_BusyRecipient_ReturnsFalse()
    {
        await using var db = fixture.CreateContext();
        var (conversation, caller, recipient) = await SeedConversationAsync(db);
        var thirdUser = CreateUser();
        db.AppUsers.Add(thirdUser);
        var secondConversation = CreateConversation(thirdUser.Id, recipient.Id);
        db.Conversations.Add(secondConversation);
        await db.SaveChangesAsync(Ct);

        var repository = new CallRepository(db);
        var firstCall = CreateCall(conversation.Id, caller.Id, recipient.Id);
        var secondCall = CreateCall(secondConversation.Id, thirdUser.Id, recipient.Id);

        (await repository.TryCreateAsync(firstCall, Ct)).Should().BeTrue();
        (await repository.TryCreateAsync(secondCall, Ct)).Should().BeFalse();

        await using var verification = fixture.CreateContext();
        (await verification.CallSessions.AnyAsync(c => c.Id == secondCall.Id, Ct))
            .Should().BeFalse();
        (await verification.ActiveCallReservations.AnyAsync(
            r => r.UserId == thirdUser.Id, Ct)).Should().BeFalse();
    }

    [PostgresFact]
    public async Task TryCreateAsync_ReservationConflict_RollsBackCreation()
    {
        await using var db = fixture.CreateContext();
        var users = new[] { CreateUser(), CreateUser(), CreateUser() }
            .OrderBy(u => u.Id).ToArray();
        var freeUser = users[0];
        var busyUser = users[1];
        var otherUser = users[2];
        db.AppUsers.AddRange(users);

        var firstConversation = CreateConversation(busyUser.Id, otherUser.Id);
        var secondConversation = CreateConversation(freeUser.Id, busyUser.Id);
        db.Conversations.AddRange(firstConversation, secondConversation);
        await db.SaveChangesAsync(Ct);

        var repository = new CallRepository(db);
        var firstCall = CreateCall(firstConversation.Id, busyUser.Id, otherUser.Id);
        var rejectedCall = CreateCall(secondConversation.Id, freeUser.Id, busyUser.Id);

        (await repository.TryCreateAsync(firstCall, Ct)).Should().BeTrue();
        (await repository.TryCreateAsync(rejectedCall, Ct)).Should().BeFalse();

        await using var verification = fixture.CreateContext();
        (await verification.CallSessions.AnyAsync(c => c.Id == rejectedCall.Id, Ct))
            .Should().BeFalse();
        (await verification.ActiveCallReservations.AnyAsync(
            r => r.UserId == freeUser.Id, Ct)).Should().BeFalse();
        var reservations = await verification.ActiveCallReservations
            .Where(r => r.CallSessionId == firstCall.Id).ToListAsync(Ct);
        reservations.Should().HaveCount(2);
        reservations.Select(r => r.UserId).Should()
            .BeEquivalentTo(new[] { busyUser.Id, otherUser.Id });
        db.Entry(rejectedCall).State.Should().Be(EntityState.Detached);
    }

    [PostgresFact]
    public async Task TryUpdateAsync_AcceptedCall_PersistsConnectionState()
    {
        await using var db = fixture.CreateContext();
        var (conversation, caller, recipient) = await SeedConversationAsync(db);
        var call = CreateCall(conversation.Id, caller.Id, recipient.Id);
        var repository = new CallRepository(db);

        (await repository.TryCreateAsync(call, Ct)).Should().BeTrue();
        var acceptedAt = Now.AddSeconds(5);
        var recipientEndpointId = Guid.NewGuid();
        call.Accept(recipient.Id, recipientEndpointId, acceptedAt, ConnectionTimeout);
        (await repository.TryUpdateAsync(call, Ct)).Should().BeTrue();

        await using var verification = fixture.CreateContext();
        var saved = await verification.CallSessions.SingleAsync(c => c.Id == call.Id, Ct);
        saved.Status.Should().Be(CallStatus.Connecting);
        saved.AcceptedAt.Should().Be(acceptedAt);
        saved.ConnectionExpiresAt.Should().Be(acceptedAt.Add(ConnectionTimeout));
        saved.MediaConnectionGeneration.Should().Be(call.MediaConnectionGeneration);
        saved.IsEndpointOwner(recipient.Id, recipientEndpointId).Should().BeTrue();
        (await verification.ActiveCallReservations.CountAsync(
            r => r.CallSessionId == call.Id, Ct)).Should().Be(2);
    }

    [PostgresFact]
    public async Task TryUpdateAsync_ConnectedCall_PersistsMediaState()
    {
        await using var db = fixture.CreateContext();
        var (conversation, caller, recipient) = await SeedConversationAsync(db);
        var call = CreateCall(conversation.Id, caller.Id, recipient.Id);
        var repository = new CallRepository(db);

        (await repository.TryCreateAsync(call, Ct)).Should().BeTrue();
        ActivateCall(call);
        (await repository.TryUpdateAsync(call, Ct)).Should().BeTrue();

        await using var verification = fixture.CreateContext();
        var saved = await verification.CallSessions.SingleAsync(c => c.Id == call.Id, Ct);
        saved.Status.Should().Be(CallStatus.Active);
        saved.CallerMediaConnected.Should().BeTrue();
        saved.RecipientMediaConnected.Should().BeTrue();
        saved.ConnectedAt.Should().Be(Now.AddSeconds(10));
        saved.ConnectionExpiresAt.Should().BeNull();
        saved.CallerLastHeartbeatAt.Should().Be(saved.ConnectedAt);
        saved.RecipientLastHeartbeatAt.Should().Be(saved.ConnectedAt);
    }

    [PostgresFact]
    public async Task CountUnreadMissedCallsAsync_CountsOnlyUnreadIncomingCalls()
    {
        await using var db = fixture.CreateContext();
        var (conversation, caller, recipient) = await SeedConversationAsync(db);
        var repository = new CallRepository(db);

        await CreateMissedCallAsync(db, conversation.Id, caller.Id, recipient.Id, Now);
        await CreateMissedCallAsync(db, conversation.Id, caller.Id, recipient.Id, Now.AddMinutes(1));
        var readCall = await CreateMissedCallAsync(
            db, conversation.Id, caller.Id, recipient.Id, Now.AddMinutes(2));
        readCall.MarkMissedCallAsRead(recipient.Id, Now.AddMinutes(3));
        (await repository.TryUpdateAsync(readCall, Ct)).Should().BeTrue();

        await CreateMissedCallAsync(db, conversation.Id, recipient.Id, caller.Id, Now.AddMinutes(4));
        var ongoing = CreateCall(conversation.Id, caller.Id, recipient.Id, Now.AddMinutes(5));
        (await repository.TryCreateAsync(ongoing, Ct)).Should().BeTrue();

        (await repository.CountUnreadMissedCallsAsync(recipient.Id, Ct)).Should().Be(2);
        (await repository.CountUnreadMissedCallsAsync(caller.Id, Ct)).Should().Be(1);
        (await repository.CountUnreadMissedCallsAsync(Guid.NewGuid(), Ct)).Should().Be(0);
    }

    [PostgresFact]
    public async Task TryUpdateAsync_MissedCallRead_PersistsReadTimestamp()
    {
        await using var db = fixture.CreateContext();
        var (conversation, caller, recipient) = await SeedConversationAsync(db);
        var repository = new CallRepository(db);
        var call = await CreateMissedCallAsync(db, conversation.Id, caller.Id, recipient.Id, Now);
        (await repository.CountUnreadMissedCallsAsync(recipient.Id, Ct)).Should().Be(1);
        var readAt = Now.AddMinutes(1);
        call.MarkMissedCallAsRead(recipient.Id, readAt);
        (await repository.TryUpdateAsync(call, Ct)).Should().BeTrue();

        await using var verification = fixture.CreateContext();
        var reader = new CallRepository(verification);
        var saved = await reader.GetByIdAsync(call.Id, Ct);
        saved.Should().NotBeNull();
        saved!.Status.Should().Be(CallStatus.Missed);
        saved.MissedCallReadAt.Should().Be(readAt);
        saved.TerminationReason.Should().Be(CallTerminationReason.RingingTimeout);
        (await reader.CountUnreadMissedCallsAsync(recipient.Id, Ct)).Should().Be(0);
        (await verification.ActiveCallReservations.CountAsync(
            r => r.CallSessionId == call.Id, Ct)).Should().Be(0);
    }


    [PostgresFact]
    public async Task ListByConversationAsync_ReturnsTerminalCalls()
    {
        await using var db = fixture.CreateContext();
        var (conversation, caller, recipient) = await SeedConversationAsync(db);
        var missed = await CreateMissedCallAsync(db, conversation.Id, caller.Id, recipient.Id, Now);
        var repository = new CallRepository(db);
        var completed = CreateCall(conversation.Id, caller.Id, recipient.Id, Now.AddMinutes(1));
        (await repository.TryCreateAsync(completed, Ct)).Should().BeTrue();
        ActivateCall(completed);
        (await repository.TryUpdateAsync(completed, Ct)).Should().BeTrue();
        completed.End(caller.Id, completed.CreatedAt.AddSeconds(40));
        (await repository.TryUpdateAsync(completed, Ct)).Should().BeTrue();
        var (other, a, b) = await SeedConversationAsync(db);
        await CreateMissedCallAsync(db, other.Id, a.Id, b.Id, Now);
        var (items, totalCount) = await repository.ListByConversationAsync(conversation.Id, 1, 20, Ct);
        totalCount.Should().Be(2);
        items.Select(c => c.Id).Should().BeEquivalentTo(new[] { missed.Id, completed.Id });
    }

    [PostgresFact]
    public async Task ListByConversationAsync_ExcludesOngoingCalls()
    {
        await using var db = fixture.CreateContext();
        var (conversation, caller, recipient) = await SeedConversationAsync(db);
        var missed = await CreateMissedCallAsync(db, conversation.Id, caller.Id, recipient.Id, Now);
        var repository = new CallRepository(db);
        var ongoing = CreateCall(conversation.Id, caller.Id, recipient.Id, Now.AddMinutes(1));
        (await repository.TryCreateAsync(ongoing, Ct)).Should().BeTrue();
        var (items, totalCount) = await repository.ListByConversationAsync(conversation.Id, 1, 20, Ct);
        totalCount.Should().Be(1);
        items.Should().ContainSingle().Which.Id.Should().Be(missed.Id);
    }

    [PostgresFact]
    public async Task ListByConversationAsync_ReturnsOrderedPages()
    {
        await using var db = fixture.CreateContext();
        var (conversation, caller, recipient) = await SeedConversationAsync(db);
        var calls = new List<CallSession>();
        for (var i = 0; i < 5; i++)
            calls.Add(await CreateMissedCallAsync(db, conversation.Id, caller.Id, recipient.Id, Now.AddMinutes(i)));
        var repository = new CallRepository(db);
        for (var page = 1; page <= 4; page++)
        {
            var (items, totalCount) = await repository.ListByConversationAsync(conversation.Id, page, 2, Ct);
            totalCount.Should().Be(5);
            items.Select(c => c.Id).Should().Equal(calls.AsEnumerable().Reverse().Skip((page - 1) * 2).Take(2).Select(c => c.Id));
        }
    }

    [PostgresFact]
    public async Task ListExpiredCallIdsAsync_RingingDeadline_ReturnsCall()
    {
        await WithIsolatedDatabaseAsync(async db =>
        {
            var call = await CreatePersistedCallAsync(db);
            var repository = new CallRepository(db);
            var deadline = call.RingingExpiresAt;
            (await repository.ListExpiredCallIdsAsync(deadline.AddSeconds(-1), HeartbeatTimeout, 100, Ct)).Should().BeEmpty();
            (await repository.ListExpiredCallIdsAsync(deadline, HeartbeatTimeout, 100, Ct)).Should().ContainSingle().Which.Should().Be(call.Id);
        });
    }

    [PostgresFact]
    public async Task ListExpiredCallIdsAsync_ConnectionDeadline_ReturnsCall()
    {
        await WithIsolatedDatabaseAsync(async db =>
        {
            var call = await CreatePersistedCallAsync(db);
            var repository = new CallRepository(db);
            call.Accept(call.RecipientId, Guid.NewGuid(), Now.AddSeconds(5), ConnectionTimeout);
            (await repository.TryUpdateAsync(call, Ct)).Should().BeTrue();
            var deadline = call.ConnectionExpiresAt!.Value;
            (await repository.ListExpiredCallIdsAsync(deadline.AddSeconds(-1), HeartbeatTimeout, 100, Ct)).Should().BeEmpty();
            (await repository.ListExpiredCallIdsAsync(deadline, HeartbeatTimeout, 100, Ct)).Should().ContainSingle().Which.Should().Be(call.Id);
        });
    }

    [PostgresFact]
    public async Task ListExpiredCallIdsAsync_ReconnectionDeadline_ReturnsCall()
    {
        await WithIsolatedDatabaseAsync(async db =>
        {
            var call = await CreatePersistedCallAsync(db);
            var repository = new CallRepository(db);
            ActivateCall(call);
            call.ReportMediaDisconnected(call.CallerId, call.MediaConnectionGeneration, Now.AddSeconds(20), TimeSpan.FromSeconds(30));
            (await repository.TryUpdateAsync(call, Ct)).Should().BeTrue();
            var deadline = call.ReconnectionExpiresAt!.Value;
            (await repository.ListExpiredCallIdsAsync(deadline.AddSeconds(-1), HeartbeatTimeout, 100, Ct)).Should().BeEmpty();
            (await repository.ListExpiredCallIdsAsync(deadline, HeartbeatTimeout, 100, Ct)).Should().ContainSingle().Which.Should().Be(call.Id);
        });
    }

    [PostgresFact]
    public async Task ListExpiredCallIdsAsync_HeartbeatDeadline_ReturnsCall()
    {
        await WithIsolatedDatabaseAsync(async db =>
        {
            var call = await CreatePersistedCallAsync(db);
            var repository = new CallRepository(db);
            ActivateCall(call);
            call.RecordHeartbeat(call.CallerId, call.MediaConnectionGeneration, Now.AddSeconds(50));
            (await repository.TryUpdateAsync(call, Ct)).Should().BeTrue();
            var deadline = Now.AddSeconds(70);
            (await repository.ListExpiredCallIdsAsync(deadline.AddSeconds(-1), HeartbeatTimeout, 100, Ct)).Should().BeEmpty();
            (await repository.ListExpiredCallIdsAsync(deadline, HeartbeatTimeout, 100, Ct)).Should().ContainSingle().Which.Should().Be(call.Id);
        });
    }


    [PostgresFact]
    public async Task ListExpiredCallIdsAsync_NonExpiredCalls_ReturnsEmpty()
    {
        await WithIsolatedDatabaseAsync(async db =>
        {
            var repository = new CallRepository(db);
            await CreatePersistedCallAsync(db);
            var connecting = await CreatePersistedCallAsync(db);
            connecting.Accept(connecting.RecipientId, Guid.NewGuid(), Now.AddSeconds(5), ConnectionTimeout);
            (await repository.TryUpdateAsync(connecting, Ct)).Should().BeTrue();
            var active = await CreatePersistedCallAsync(db);
            ActivateCall(active);
            (await repository.TryUpdateAsync(active, Ct)).Should().BeTrue();
            var reconnecting = await CreatePersistedCallAsync(db);
            ActivateCall(reconnecting);
            reconnecting.ReportMediaDisconnected(reconnecting.CallerId, reconnecting.MediaConnectionGeneration, Now.AddSeconds(15), TimeSpan.FromSeconds(30));
            (await repository.TryUpdateAsync(reconnecting, Ct)).Should().BeTrue();
            (await repository.ListExpiredCallIdsAsync(Now.AddSeconds(20), HeartbeatTimeout, 100, Ct)).Should().BeEmpty();
        });
    }

    [PostgresFact]
    public async Task ListExpiredCallIdsAsync_BatchSize_LimitsResults()
    {
        await WithIsolatedDatabaseAsync(async db =>
        {
            var calls = new List<CallSession>();
            for (var i = 0; i < 5; i++)
                calls.Add(await CreatePersistedCallAsync(db, Now.AddSeconds(i)));
            var repository = new CallRepository(db);
            var expired = await repository.ListExpiredCallIdsAsync(Now.AddMinutes(1), HeartbeatTimeout, 2, Ct);
            expired.Should().Equal(calls[0].Id, calls[1].Id);
        });
    }

    private static CallSession CreateCall(
        Guid conversationId,
        Guid callerId,
        Guid recipientId,
        DateTimeOffset? createdAt = null)
    {
        return CallSession.Create(
            conversationId,
            callerId,
            recipientId,
            CallType.Audio,
            Guid.NewGuid(),
            createdAt ?? Now,
            RingingTimeout);
    }

    private async Task<CallSession> CreatePersistedCallAsync(
        PhineasDbContext db,
        DateTimeOffset? createdAt = null)
    {
        var (conversation, caller, recipient) = await SeedConversationAsync(db);
        var call = CreateCall(conversation.Id, caller.Id, recipient.Id, createdAt);
        (await new CallRepository(db).TryCreateAsync(call, Ct)).Should().BeTrue();
        return call;
    }

    private static async Task<CallSession> CreateMissedCallAsync(
        PhineasDbContext db,
        Guid conversationId,
        Guid callerId,
        Guid recipientId,
        DateTimeOffset createdAt)
    {
        var repository = new CallRepository(db);
        var call = CreateCall(conversationId, callerId, recipientId, createdAt);
        (await repository.TryCreateAsync(call, Ct)).Should().BeTrue();
        call.MarkAsMissed(call.RingingExpiresAt);
        (await repository.TryUpdateAsync(call, Ct)).Should().BeTrue();
        return call;
    }

    private static async Task WithIsolatedDatabaseAsync(
        Func<PhineasDbContext, Task> test)
    {
        var isolatedFixture = new PostgresDatabaseFixture();
        try
        {
            await isolatedFixture.InitializeAsync();
            await using var db = isolatedFixture.CreateContext();
            await test(db);
        }
        finally
        {
            await isolatedFixture.DisposeAsync();
        }
    }

    private static AppUser CreateUser()
    {
        var suffix = Guid.NewGuid().ToString("N");
        return new AppUser
        {
            ClerkUserId = $"test_{suffix}",
            Email = $"{suffix}@example.com",
            DisplayName = suffix,
            IsActive = true
        };
    }

    private static Conversation CreateConversation(Guid first, Guid second)
    {
        var ids = new[] { first, second };
        Array.Sort(ids);
        return new Conversation
        {
            UserOneId = ids[0],
            UserTwoId = ids[1],
            CreatedAt = Now
        };
    }

    private static async Task<(Conversation Conversation, AppUser Caller, AppUser Recipient)>
        SeedConversationAsync(PhineasDbContext db)
    {
        var caller = CreateUser();
        var recipient = CreateUser();
        db.AppUsers.AddRange(caller, recipient);
        var conversation = CreateConversation(caller.Id, recipient.Id);
        db.Conversations.Add(conversation);
        await db.SaveChangesAsync(Ct);
        return (conversation, caller, recipient);
    }

    private static void ActivateCall(CallSession call)
    {
        call.Accept(call.RecipientId, Guid.NewGuid(),
            call.CreatedAt.AddSeconds(5), ConnectionTimeout);
        call.ConfirmMediaConnection(call.CallerId,
            call.MediaConnectionGeneration, call.CreatedAt.AddSeconds(8));
        call.ConfirmMediaConnection(call.RecipientId,
            call.MediaConnectionGeneration, call.CreatedAt.AddSeconds(10));
    }
}
