using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Infrastructure.Persistence;
using Phineas.Infrastructure.Persistence.Repositories;
using Phineas.Tests.Support;

namespace Phineas.Tests.Infrastructure;

[Collection("postgres")]
public sealed class CallConcurrencyTests(PostgresDatabaseFixture fixture)
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan RingingTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(30);

    [PostgresFact]
    public async Task TryCreateAsync_SameParticipants_OnlyOneSucceeds()
    {
        var (users, conversations) = await SeedAsync(2, (0, 1));
        await VerifyConcurrentCreationAsync(
            CreateCall(conversations[0], users[0], users[1]),
            CreateCall(conversations[0], users[0], users[1]), 1);
    }

    [PostgresFact]
    public async Task TryCreateAsync_SameCaller_OnlyOneSucceeds()
    {
        var (users, conversations) = await SeedAsync(3, (0, 1), (0, 2));
        await VerifyConcurrentCreationAsync(
            CreateCall(conversations[0], users[0], users[1]),
            CreateCall(conversations[1], users[0], users[2]), 1);
    }

    [PostgresFact]
    public async Task TryCreateAsync_SameRecipient_OnlyOneSucceeds()
    {
        var (users, conversations) = await SeedAsync(3, (0, 2), (1, 2));
        await VerifyConcurrentCreationAsync(
            CreateCall(conversations[0], users[0], users[2]),
            CreateCall(conversations[1], users[1], users[2]), 1);
    }

    [PostgresFact]
    public async Task TryCreateAsync_MutualCalls_OnlyOneSucceeds()
    {
        var (users, conversations) = await SeedAsync(2, (0, 1));
        await VerifyConcurrentCreationAsync(
            CreateCall(conversations[0], users[0], users[1]),
            CreateCall(conversations[0], users[1], users[0]), 1);
    }

    [PostgresFact]
    public async Task TryCreateAsync_DistinctParticipants_BothSucceed()
    {
        var (users, conversations) = await SeedAsync(4, (0, 1), (2, 3));
        await VerifyConcurrentCreationAsync(
            CreateCall(conversations[0], users[0], users[1]),
            CreateCall(conversations[1], users[2], users[3]), 2);
    }

    [PostgresFact]
    public async Task TryUpdateAsync_ConcurrentAcceptance_OnlyOneEndpointWins()
    {
        var call = await CreatePersistedCallAsync();
        await using var firstDb = fixture.CreateContext();
        await using var secondDb = fixture.CreateContext();
        var firstRepository = new CallRepository(firstDb);
        var secondRepository = new CallRepository(secondDb);
        var first = (await firstRepository.GetByIdAsync(call.Id, Ct))!;
        var second = (await secondRepository.GetByIdAsync(call.Id, Ct))!;
        var firstEndpoint = Guid.NewGuid();
        var secondEndpoint = Guid.NewGuid();
        first.Accept(call.RecipientId, firstEndpoint, Now.AddSeconds(5), ConnectionTimeout);
        second.Accept(call.RecipientId, secondEndpoint, Now.AddSeconds(5), ConnectionTimeout);
        var results = await Task.WhenAll(firstRepository.TryUpdateAsync(first, Ct), secondRepository.TryUpdateAsync(second, Ct));
        results.Count(result => result).Should().Be(1);
        await using var verification = fixture.CreateContext();
        var saved = await verification.CallSessions.SingleAsync(c => c.Id == call.Id, Ct);
        saved.Status.Should().Be(CallStatus.Connecting);
        saved.AcceptedAt.Should().Be(Now.AddSeconds(5));
        saved.IsEndpointOwner(call.RecipientId, results[0] ? firstEndpoint : secondEndpoint).Should().BeTrue();
        saved.IsEndpointOwner(call.RecipientId, results[0] ? secondEndpoint : firstEndpoint).Should().BeFalse();
        (await verification.ActiveCallReservations.CountAsync(r => r.CallSessionId == call.Id, Ct)).Should().Be(2);
    }

    [PostgresFact]
    public async Task TryUpdateAsync_AcceptAndCancel_OnlyOneTransitionWins()
    {
        var call = await CreatePersistedCallAsync();
        await using var firstDb = fixture.CreateContext();
        await using var secondDb = fixture.CreateContext();
        var firstRepository = new CallRepository(firstDb);
        var secondRepository = new CallRepository(secondDb);
        var accepted = (await firstRepository.GetByIdAsync(call.Id, Ct))!;
        var cancelled = (await secondRepository.GetByIdAsync(call.Id, Ct))!;
        var endpoint = Guid.NewGuid();
        accepted.Accept(call.RecipientId, endpoint, Now.AddSeconds(5), ConnectionTimeout);
        cancelled.Cancel(call.CallerId, Now.AddSeconds(5));
        var results = await Task.WhenAll(firstRepository.TryUpdateAsync(accepted, Ct), secondRepository.TryUpdateAsync(cancelled, Ct));
        results.Count(result => result).Should().Be(1);
        await using var verification = fixture.CreateContext();
        var saved = await verification.CallSessions.SingleAsync(c => c.Id == call.Id, Ct);
        var count = await verification.ActiveCallReservations.CountAsync(r => r.CallSessionId == call.Id, Ct);
        if (results[0])
        {
            saved.Status.Should().Be(CallStatus.Connecting);
            saved.EndedAt.Should().BeNull();
            saved.TerminationReason.Should().BeNull();
            saved.IsEndpointOwner(call.RecipientId, endpoint).Should().BeTrue();
            count.Should().Be(2);
        }
        else
        {
            saved.Status.Should().Be(CallStatus.Cancelled);
            saved.TerminationReason.Should().Be(CallTerminationReason.Cancelled);
            saved.EndedAt.Should().Be(Now.AddSeconds(5));
            saved.AcceptedAt.Should().BeNull();
            saved.CallerEndpointHash.Should().BeNull();
            saved.RecipientEndpointHash.Should().BeNull();
            count.Should().Be(0);
        }
    }

    [PostgresFact]
    public async Task TryUpdateAsync_ConcurrentEnd_OnlyOneUpdateWins()
    {
        var call = await CreatePersistedCallAsync(active: true);
        await using var firstDb = fixture.CreateContext();
        await using var secondDb = fixture.CreateContext();
        var firstRepository = new CallRepository(firstDb);
        var secondRepository = new CallRepository(secondDb);
        var first = (await firstRepository.GetByIdAsync(call.Id, Ct))!;
        var second = (await secondRepository.GetByIdAsync(call.Id, Ct))!;
        var firstEndedAt = Now.AddSeconds(30);
        var secondEndedAt = Now.AddSeconds(35);
        first.End(call.CallerId, firstEndedAt);
        second.End(call.RecipientId, secondEndedAt);
        var results = await Task.WhenAll(firstRepository.TryUpdateAsync(first, Ct), secondRepository.TryUpdateAsync(second, Ct));
        results.Count(result => result).Should().Be(1);
        await using var verification = fixture.CreateContext();
        var saved = await verification.CallSessions.SingleAsync(c => c.Id == call.Id, Ct);
        var expected = results[0] ? firstEndedAt : secondEndedAt;
        saved.Status.Should().Be(CallStatus.Completed);
        saved.TerminationReason.Should().Be(CallTerminationReason.HangUp);
        saved.EndedAt.Should().Be(expected);
        saved.DurationSeconds.Should().Be((long)(expected - call.ConnectedAt!.Value).TotalSeconds);
        saved.CallerEndpointHash.Should().BeNull();
        saved.RecipientEndpointHash.Should().BeNull();
        saved.CallerLastHeartbeatAt.Should().BeNull();
        saved.RecipientLastHeartbeatAt.Should().BeNull();
        (await verification.ActiveCallReservations.CountAsync(r => r.CallSessionId == call.Id, Ct)).Should().Be(0);
        var reader = new CallRepository(verification);
        (await reader.GetCurrentCallAsync(call.CallerId, Ct)).Should().BeNull();
        (await reader.GetCurrentCallAsync(call.RecipientId, Ct)).Should().BeNull();
    }

    [PostgresFact]
    public async Task TryUpdateAsync_ConcurrentHeartbeats_RetryPreservesBoth()
    {
        var call = await CreatePersistedCallAsync(active: true);
        await using var firstDb = fixture.CreateContext();
        await using var secondDb = fixture.CreateContext();
        var firstRepository = new CallRepository(firstDb);
        var secondRepository = new CallRepository(secondDb);
        var first = (await firstRepository.GetByIdAsync(call.Id, Ct))!;
        var second = (await secondRepository.GetByIdAsync(call.Id, Ct))!;
        var callerAt = Now.AddSeconds(20);
        var recipientAt = Now.AddSeconds(25);
        first.RecordHeartbeat(call.CallerId, first.MediaConnectionGeneration, callerAt).Should().BeTrue();
        second.RecordHeartbeat(call.RecipientId, second.MediaConnectionGeneration, recipientAt).Should().BeTrue();
        var results = await Task.WhenAll(firstRepository.TryUpdateAsync(first, Ct), secondRepository.TryUpdateAsync(second, Ct));
        results.Count(result => result).Should().Be(1);
        var losingRepository = results[0] ? secondRepository : firstRepository;
        var losingDb = results[0] ? secondDb : firstDb;
        losingDb.Entry(results[0] ? second : first).State.Should().Be(EntityState.Detached);
        var refreshed = (await losingRepository.GetByIdAsync(call.Id, Ct))!;
        refreshed.RecordHeartbeat(results[0] ? call.RecipientId : call.CallerId,
            refreshed.MediaConnectionGeneration, results[0] ? recipientAt : callerAt).Should().BeTrue();
        (await losingRepository.TryUpdateAsync(refreshed, Ct)).Should().BeTrue();
        await using var verification = fixture.CreateContext();
        var saved = await verification.CallSessions.SingleAsync(c => c.Id == call.Id, Ct);
        saved.Status.Should().Be(CallStatus.Active);
        saved.CallerLastHeartbeatAt.Should().Be(callerAt);
        saved.RecipientLastHeartbeatAt.Should().Be(recipientAt);
        saved.GetHeartbeatExpiresAt(TimeSpan.FromSeconds(60)).Should().Be(Now.AddSeconds(80));
        (await verification.ActiveCallReservations.CountAsync(r => r.CallSessionId == call.Id, Ct)).Should().Be(2);
    }

    [PostgresFact]
    public async Task TryUpdateAsync_AcceptAndExpire_OnlyOneTransitionWins()
    {
        var call = await CreatePersistedCallAsync();
        await using var firstDb = fixture.CreateContext();
        await using var secondDb = fixture.CreateContext();
        var firstRepository = new CallRepository(firstDb);
        var secondRepository = new CallRepository(secondDb);
        var accepted = (await firstRepository.GetByIdAsync(call.Id, Ct))!;
        var expired = (await secondRepository.GetByIdAsync(call.Id, Ct))!;
        accepted.Accept(call.RecipientId, Guid.NewGuid(), call.RingingExpiresAt.AddSeconds(-1), ConnectionTimeout);
        expired.MarkAsMissed(call.RingingExpiresAt);
        var results = await Task.WhenAll(firstRepository.TryUpdateAsync(accepted, Ct), secondRepository.TryUpdateAsync(expired, Ct));
        results.Count(result => result).Should().Be(1);
        await using var verification = fixture.CreateContext();
        var saved = await verification.CallSessions.SingleAsync(c => c.Id == call.Id, Ct);
        var count = await verification.ActiveCallReservations.CountAsync(r => r.CallSessionId == call.Id, Ct);
        if (results[0])
        {
            saved.Status.Should().Be(CallStatus.Connecting);
            saved.AcceptedAt.Should().Be(call.RingingExpiresAt.AddSeconds(-1));
            saved.EndedAt.Should().BeNull();
            saved.TerminationReason.Should().BeNull();
            count.Should().Be(2);
        }
        else
        {
            saved.Status.Should().Be(CallStatus.Missed);
            saved.TerminationReason.Should().Be(CallTerminationReason.RingingTimeout);
            saved.EndedAt.Should().Be(call.RingingExpiresAt);
            saved.AcceptedAt.Should().BeNull();
            saved.DurationSeconds.Should().Be(0L);
            count.Should().Be(0);
        }
    }

    private async Task VerifyConcurrentCreationAsync(CallSession first, CallSession second, int expectedSuccesses)
    {
        await using var firstDb = fixture.CreateContext();
        await using var secondDb = fixture.CreateContext();
        var results = await Task.WhenAll(
            new CallRepository(firstDb).TryCreateAsync(first, Ct),
            new CallRepository(secondDb).TryCreateAsync(second, Ct));
        results.Count(result => result).Should().Be(expectedSuccesses);
        await using var verification = fixture.CreateContext();
        var ids = new[] { first.Id, second.Id };
        var saved = await verification.CallSessions.AsNoTracking().Where(call => ids.Contains(call.Id)).ToListAsync(Ct);
        saved.Should().HaveCount(expectedSuccesses);
        var reservations = await verification.ActiveCallReservations.AsNoTracking()
            .Where(reservation => ids.Contains(reservation.CallSessionId)).ToListAsync(Ct);
        reservations.Should().HaveCount(expectedSuccesses * 2);
        reservations.Select(reservation => reservation.UserId).Should().OnlyHaveUniqueItems();
        var attempted = new[] { first, second };
        for (var i = 0; i < attempted.Length; i++)
        {
            if (results[i])
            {
                saved.Should().ContainSingle(call => call.Id == attempted[i].Id);
                reservations.Where(r => r.CallSessionId == attempted[i].Id).Select(r => r.UserId)
                    .Should().BeEquivalentTo(new[] { attempted[i].CallerId, attempted[i].RecipientId });
            }
            else
            {
                saved.Should().NotContain(call => call.Id == attempted[i].Id);
                reservations.Should().NotContain(r => r.CallSessionId == attempted[i].Id);
            }
        }
    }

    private async Task<CallSession> CreatePersistedCallAsync(bool active = false)
    {
        var (users, conversations) = await SeedAsync(2, (0, 1));
        var call = CreateCall(conversations[0], users[0], users[1]);
        await using var db = fixture.CreateContext();
        var repository = new CallRepository(db);
        (await repository.TryCreateAsync(call, Ct)).Should().BeTrue();
        if (active)
        {
            call.Accept(call.RecipientId, Guid.NewGuid(), Now.AddSeconds(5), ConnectionTimeout);
            call.ConfirmMediaConnection(call.CallerId, call.MediaConnectionGeneration, Now.AddSeconds(8));
            call.ConfirmMediaConnection(call.RecipientId, call.MediaConnectionGeneration, Now.AddSeconds(10));
            (await repository.TryUpdateAsync(call, Ct)).Should().BeTrue();
            call.Status.Should().Be(CallStatus.Active);
        }
        return call;
    }

    private async Task<(AppUser[] Users, Conversation[] Conversations)> SeedAsync(int userCount, params (int First, int Second)[] pairs)
    {
        await using var db = fixture.CreateContext();
        var users = Enumerable.Range(0, userCount).Select(_ => CreateUser()).ToArray();
        db.AppUsers.AddRange(users);
        var conversations = pairs.Select(pair => CreateConversation(users[pair.First].Id, users[pair.Second].Id)).ToArray();
        db.Conversations.AddRange(conversations);
        await db.SaveChangesAsync(Ct);
        return (users, conversations);
    }

    private static AppUser CreateUser()
    {
        var suffix = Guid.NewGuid().ToString("N");
        return new AppUser { ClerkUserId = $"test_{suffix}", Email = $"{suffix}@example.com", DisplayName = suffix, IsActive = true };
    }

    private static Conversation CreateConversation(Guid first, Guid second)
    {
        var ids = new[] { first, second };
        Array.Sort(ids);
        return new Conversation { UserOneId = ids[0], UserTwoId = ids[1], CreatedAt = Now };
    }

    private static CallSession CreateCall(Conversation conversation, AppUser caller, AppUser recipient)
    {
        return CallSession.Create(conversation.Id, caller.Id, recipient.Id, CallType.Audio, Guid.NewGuid(), Now, RingingTimeout);
    }
}
