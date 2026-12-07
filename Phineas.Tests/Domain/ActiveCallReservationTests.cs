using FluentAssertions;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;

namespace Phineas.Tests.Domain;

public sealed class ActiveCallReservationTests
{
    private static readonly Guid CallerId = Guid.NewGuid();
    private static readonly Guid RecipientId = Guid.NewGuid();

    private static readonly DateTimeOffset Now =
        new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Constructor_ValidParticipant_CreatesReservation(
        bool isCaller)
    {
        var call = CreateCall();
        var userId = isCaller ? CallerId : RecipientId;

        var reservation = new ActiveCallReservation(
            userId,
            call);

        reservation.UserId.Should().Be(userId);
        reservation.CallSessionId.Should().Be(call.Id);
        reservation.CallSession.Should().BeSameAs(call);
    }

    [Fact]
    public void Constructor_ExternalUser_Throws()
    {
        var call = CreateCall();

        Action act = () => new ActiveCallReservation(
            Guid.NewGuid(),
            call);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_EmptyUserId_Throws()
    {
        var call = CreateCall();

        Action act = () => new ActiveCallReservation(
            Guid.Empty,
            call);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_NullCall_Throws()
    {
        Action act = () => new ActiveCallReservation(
            CallerId,
            null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(CallStatus.Missed)]
    [InlineData(CallStatus.Declined)]
    [InlineData(CallStatus.Cancelled)]
    [InlineData(CallStatus.Completed)]
    [InlineData(CallStatus.Failed)]
    public void Constructor_TerminalCall_Throws(
        CallStatus status)
    {
        var call = CreateCall();

        switch (status)
        {
            case CallStatus.Missed:
                call.MarkAsMissed(Now.AddSeconds(30));
                break;

            case CallStatus.Declined:
                call.Decline(
                    RecipientId,
                    Now.AddSeconds(5));
                break;

            case CallStatus.Cancelled:
                call.Cancel(
                    CallerId,
                    Now.AddSeconds(5));
                break;

            case CallStatus.Completed:
                call.Accept(
                    RecipientId,
                    Guid.NewGuid(),
                    Now.AddSeconds(5),
                    TimeSpan.FromSeconds(30));

                call.ConfirmMediaConnection(
                    CallerId,
                    call.MediaConnectionGeneration,
                    Now.AddSeconds(8));

                call.ConfirmMediaConnection(
                    RecipientId,
                    call.MediaConnectionGeneration,
                    Now.AddSeconds(10));

                call.End(
                    CallerId,
                    Now.AddSeconds(20));
                break;

            case CallStatus.Failed:
                call.Fail(
                    CallTerminationReason.MediaConnectionFailed,
                    Now.AddSeconds(5));
                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(status));
        }

        call.Status.Should().Be(status);

        Action act = () => new ActiveCallReservation(
            CallerId,
            call);

        act.Should().Throw<InvalidOperationException>();
    }

    private static CallSession CreateCall()
    {
        return CallSession.Create(
            Guid.NewGuid(),
            CallerId,
            RecipientId,
            CallType.Audio,
            Guid.NewGuid(),
            Now,
            TimeSpan.FromSeconds(30));
    }
}