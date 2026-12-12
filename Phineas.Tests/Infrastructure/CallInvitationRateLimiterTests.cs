using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Phineas.Application.Calling;
using Phineas.Domain.Entities;
using Phineas.Infrastructure.Calling;
using Phineas.Tests.Support;

namespace Phineas.Tests.Infrastructure;

[Collection("postgres")]
public sealed class CallInvitationRateLimiterTests(PostgresDatabaseFixture fixture)
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    [PostgresFact]
    public async Task TryAcquireAsync_FirstInvitation_IsAllowed()
    {
        var userId = await SeedUserAsync();
        var clock = new ManualTimeProvider(Now);
        var result = await AcquireAsync(userId, clock);
        result.IsAllowed.Should().BeTrue();
        result.RetryAfter.Should().BeNull();
        await using var db = fixture.CreateContext();
        var saved = await db.CallInvitationAttempts.SingleAsync(a => a.UserId == userId, Ct);
        saved.CreatedAt.Should().Be(Now);
    }

    [PostgresFact]
    public async Task TryAcquireAsync_FiveInvitations_AreAllowed()
    {
        var userId = await SeedUserAsync();
        await FillAsync(userId, new ManualTimeProvider(Now));
        (await CountAsync(userId)).Should().Be(5);
    }

    [PostgresFact]
    public async Task TryAcquireAsync_SixthInvitation_IsRejected()
    {
        var userId = await SeedUserAsync();
        var clock = new ManualTimeProvider(Now);
        await FillAsync(userId, clock);
        var result = await AcquireAsync(userId, clock);
        result.IsAllowed.Should().BeFalse();
        result.RetryAfter.Should().Be(TimeSpan.FromSeconds(60));
    }

    [PostgresFact]
    public async Task TryAcquireAsync_RetryAfter_UsesOldestRelevantAttempt()
    {
        var userId = await SeedUserAsync();
        var clock = new ManualTimeProvider(Now);
        for (var i = 0; i < 5; i++)
        {
            (await AcquireAsync(userId, clock)).IsAllowed.Should().BeTrue();
            clock.Advance(TimeSpan.FromSeconds(5));
        }
        var result = await AcquireAsync(userId, clock);
        result.IsAllowed.Should().BeFalse();
        result.RetryAfter.Should().Be(TimeSpan.FromSeconds(35));
    }

    [PostgresFact]
    public async Task TryAcquireAsync_AfterWindow_IsAllowed()
    {
        var userId = await SeedUserAsync();
        var clock = new ManualTimeProvider(Now);
        await FillAsync(userId, clock);
        clock.Advance(TimeSpan.FromSeconds(61));
        await FillAsync(userId, clock);
        (await AcquireAsync(userId, clock)).IsAllowed.Should().BeFalse();
    }

    [PostgresFact]
    public async Task TryAcquireAsync_PartialWindowExpiration_ReleasesOnePermit()
    {
        var userId = await SeedUserAsync();
        var clock = new ManualTimeProvider(Now);
        (await AcquireAsync(userId, clock)).IsAllowed.Should().BeTrue();
        clock.Advance(TimeSpan.FromSeconds(10));
        await FillAsync(userId, clock, 4);
        clock.Advance(TimeSpan.FromSeconds(50));
        (await AcquireAsync(userId, clock)).IsAllowed.Should().BeTrue();
        var rejected = await AcquireAsync(userId, clock);
        rejected.IsAllowed.Should().BeFalse();
        rejected.RetryAfter.Should().Be(TimeSpan.FromSeconds(10));
    }

    [PostgresFact]
    public async Task TryAcquireAsync_DistinctUsers_HaveIndependentLimits()
    {
        var first = await SeedUserAsync();
        var second = await SeedUserAsync();
        var clock = new ManualTimeProvider(Now);
        await FillAsync(first, clock);
        (await AcquireAsync(first, clock)).IsAllowed.Should().BeFalse();
        await FillAsync(second, clock);
        (await AcquireAsync(second, clock)).IsAllowed.Should().BeFalse();
        (await CountAsync(first)).Should().Be(5);
        (await CountAsync(second)).Should().Be(5);
    }

    [PostgresFact]
    public async Task TryAcquireAsync_ConcurrentInvitations_AllowOnlyFive()
    {
        var userId = await SeedUserAsync();
        var clock = new ManualTimeProvider(Now);
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = Enumerable.Range(0, 12).Select(async _ =>
        {
            await gate.Task;
            return await AcquireAsync(userId, clock);
        }).ToArray();
        gate.SetResult(true);
        var results = await Task.WhenAll(tasks);
        results.Count(r => r.IsAllowed).Should().Be(5);
        results.Where(r => !r.IsAllowed).Should().OnlyContain(r => r.RetryAfter == TimeSpan.FromSeconds(60));
        (await CountAsync(userId)).Should().Be(5);
    }

    [PostgresFact]
    public async Task TryAcquireAsync_RejectedInvitations_AreNotPersisted()
    {
        var userId = await SeedUserAsync();
        var clock = new ManualTimeProvider(Now);
        await FillAsync(userId, clock);
        clock.Advance(TimeSpan.FromSeconds(15));
        for (var i = 0; i < 3; i++)
        {
            var result = await AcquireAsync(userId, clock);
            result.IsAllowed.Should().BeFalse();
            result.RetryAfter.Should().Be(TimeSpan.FromSeconds(45));
        }
        (await CountAsync(userId)).Should().Be(5);
    }

    [PostgresFact]
    public async Task TryAcquireAsync_CustomConfiguration_RespectsLimitAndWindow()
    {
        var userId = await SeedUserAsync();
        var clock = new ManualTimeProvider(Now);
        var options = new CallingOptions
        {
            RateLimiting = new CallRateLimitingOptions { PermitLimit = 2, WindowSeconds = 15 }
        };
        for (var i = 0; i < 2; i++)
            (await AcquireAsync(userId, clock, options)).IsAllowed.Should().BeTrue();
        var rejected = await AcquireAsync(userId, clock, options);
        rejected.IsAllowed.Should().BeFalse();
        rejected.RetryAfter.Should().Be(TimeSpan.FromSeconds(15));
        clock.Advance(TimeSpan.FromSeconds(15));
        (await AcquireAsync(userId, clock, options)).IsAllowed.Should().BeTrue();
    }

    [PostgresFact]
    public async Task TryAcquireAsync_MultipleInstances_SharePersistedCounter()
    {
        var userId = await SeedUserAsync();
        var clock = new ManualTimeProvider(Now);
        await using var firstDb = fixture.CreateContext();
        await using var secondDb = fixture.CreateContext();
        var first = new CallInvitationRateLimiter(firstDb, new CallingOptions(), clock);
        var second = new CallInvitationRateLimiter(secondDb, new CallingOptions(), clock);
        for (var i = 0; i < 3; i++)
            (await first.TryAcquireAsync(userId, Ct)).IsAllowed.Should().BeTrue();
        for (var i = 0; i < 2; i++)
            (await second.TryAcquireAsync(userId, Ct)).IsAllowed.Should().BeTrue();
        (await first.TryAcquireAsync(userId, Ct)).IsAllowed.Should().BeFalse();
        (await second.TryAcquireAsync(userId, Ct)).IsAllowed.Should().BeFalse();
        (await CountAsync(userId)).Should().Be(5);
    }

    [PostgresFact]
    public async Task TryAcquireAsync_ExactWindowBoundary_ReleasesPermits()
    {
        var userId = await SeedUserAsync();
        var clock = new ManualTimeProvider(Now);
        await FillAsync(userId, clock);
        clock.Advance(TimeSpan.FromMilliseconds(59999));
        var rejected = await AcquireAsync(userId, clock);
        rejected.IsAllowed.Should().BeFalse();
        rejected.RetryAfter.Should().Be(TimeSpan.FromMilliseconds(1));
        clock.Advance(TimeSpan.FromMilliseconds(1));
        await FillAsync(userId, clock);
        (await AcquireAsync(userId, clock)).IsAllowed.Should().BeFalse();
    }

    private async Task<CallInvitationRateLimitResult> AcquireAsync(
        Guid userId, ManualTimeProvider clock, CallingOptions? options = null)
    {
        await using var db = fixture.CreateContext();
        return await new CallInvitationRateLimiter(db, options ?? new CallingOptions(), clock)
            .TryAcquireAsync(userId, Ct);
    }

    private async Task FillAsync(Guid userId, ManualTimeProvider clock, int count = 5)
    {
        for (var i = 0; i < count; i++)
        {
            var result = await AcquireAsync(userId, clock);
            result.IsAllowed.Should().BeTrue();
            result.RetryAfter.Should().BeNull();
        }
    }

    private async Task<int> CountAsync(Guid userId)
    {
        await using var db = fixture.CreateContext();
        return await db.CallInvitationAttempts.CountAsync(a => a.UserId == userId, Ct);
    }

    private async Task<Guid> SeedUserAsync()
    {
        await using var db = fixture.CreateContext();
        var suffix = Guid.NewGuid().ToString("N");
        var user = new AppUser
        {
            ClerkUserId = $"test_{suffix}",
            Email = $"{suffix}@example.com",
            DisplayName = suffix,
            IsActive = true
        };
        db.AppUsers.Add(user);
        await db.SaveChangesAsync(Ct);
        return user.Id;
    }
}
