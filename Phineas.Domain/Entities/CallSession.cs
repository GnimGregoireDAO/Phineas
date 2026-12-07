using System.Security.Cryptography;
using Phineas.Domain.Enums;

namespace Phineas.Domain.Entities;

public class CallSession
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid ConversationId { get; private set; }
    public Conversation Conversation { get; private set; } = null!;

    public Guid CallerId { get; private set; }
    public AppUser Caller { get; private set; } = null!;

    public Guid RecipientId { get; private set; }
    public AppUser Recipient { get; private set; } = null!;

    public CallType Type { get; private set; }

    public CallStatus Status { get; private set; }

    public CallTerminationReason? TerminationReason
    {
        get;
        private set;
    }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset RingingExpiresAt { get; private set; }

    public DateTimeOffset? AcceptedAt { get; private set; }

    public DateTimeOffset? ConnectedAt { get; private set; }

    public bool CallerMediaConnected { get; private set; }

    public bool RecipientMediaConnected { get; private set; }

    public int MediaConnectionGeneration { get; private set; }

    public string? CallerEndpointHash { get; private set; }

    public string? RecipientEndpointHash { get; private set; }

    public DateTimeOffset? CallerLastHeartbeatAt
    {
        get;
        private set;
    }

    public DateTimeOffset? RecipientLastHeartbeatAt
    {
        get;
        private set;
    }

    public DateTimeOffset? EndedAt { get; private set; }

    public DateTimeOffset? ConnectionExpiresAt
    {
        get;
        private set;
    }

    public DateTimeOffset? ReconnectionExpiresAt
    {
        get;
        private set;
    }

    public DateTimeOffset? MissedCallReadAt
    {
        get;
        private set;
    }

    public long DurationSeconds { get; private set; }

    public ICollection<ActiveCallReservation> Reservations
    {
        get;
        private set;
    } = new HashSet<ActiveCallReservation>();

    private CallSession()
    {
    }

    public static CallSession Create(
        Guid conversationId,
        Guid callerId,
        Guid recipientId,
        CallType type,
        Guid endpointId,
        DateTimeOffset now,
        TimeSpan ringingTimeout)
    {
        if (conversationId == Guid.Empty ||
            callerId == Guid.Empty ||
            recipientId == Guid.Empty)
        {
            throw new ArgumentException(
                "Call identifiers cannot be empty.");
        }

        if (callerId == recipientId)
        {
            throw new ArgumentException(
                "A user cannot call themselves.");
        }

        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }

        ValidateTimeout(ringingTimeout);

        now = now.ToUniversalTime();

        return new CallSession
        {
            ConversationId = conversationId,
            CallerId = callerId,
            RecipientId = recipientId,
            CallerEndpointHash = HashEndpoint(endpointId),
            Type = type,
            Status = CallStatus.Ringing,
            CreatedAt = now,
            RingingExpiresAt = now.Add(ringingTimeout)
        };
    }

    public bool IsParticipant(Guid userId)
    {
        return userId == CallerId ||
               userId == RecipientId;
    }

    private static string HashEndpoint(Guid endpointId)
    {
        if (endpointId == Guid.Empty)
        {
            throw new ArgumentException(
                "The endpoint identifier cannot be empty.",
                nameof(endpointId));
        }

        return Convert.ToHexString(
            SHA256.HashData(endpointId.ToByteArray()));
    }

    public bool IsEndpointOwner(
        Guid userId,
        Guid endpointId)
    {
        if (!IsParticipant(userId) ||
            endpointId == Guid.Empty)
        {
            return false;
        }

        var expectedHash = userId == CallerId
            ? CallerEndpointHash
            : RecipientEndpointHash;

        if (expectedHash is null)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            Convert.FromHexString(expectedHash),
            Convert.FromHexString(HashEndpoint(endpointId)));
    }

    public bool IsTerminal()
    {
        return Status is
            CallStatus.Completed or
            CallStatus.Missed or
            CallStatus.Declined or
            CallStatus.Cancelled or
            CallStatus.Failed;
    }

    public void Accept(
        Guid userId,
        Guid endpointId,
        DateTimeOffset now,
        TimeSpan connectionTimeout)
    {
        EnsureRecipient(userId);
        EnsureStatus(CallStatus.Ringing);
        ValidateTimeout(connectionTimeout);

        now = ValidateTimestamp(now, CreatedAt);

        if (now >= RingingExpiresAt)
        {
            throw new InvalidOperationException(
                "The call invitation has expired.");
        }

        RecipientEndpointHash = HashEndpoint(endpointId);

        AcceptedAt = now;
        ConnectionExpiresAt = now.Add(connectionTimeout);

        ResetMediaConnectionState();

        Status = CallStatus.Connecting;
    }

    public void Decline(
        Guid userId,
        DateTimeOffset now)
    {
        EnsureRecipient(userId);
        EnsureStatus(CallStatus.Ringing);

        now = ValidateTimestamp(now, CreatedAt);

        if (now >= RingingExpiresAt)
        {
            throw new InvalidOperationException(
                "The call invitation has expired.");
        }

        Finish(
            CallStatus.Declined,
            CallTerminationReason.Declined,
            now);
    }

    public bool ConfirmMediaConnection(
        Guid userId,
        int generation,
        DateTimeOffset now)
    {
        EnsureParticipant(userId);

        if (generation != MediaConnectionGeneration)
        {
            throw new InvalidOperationException(
                "Invalid media connection generation.");
        }

        if (Status == CallStatus.Active)
        {
            return false;
        }

        if (Status is not (
            CallStatus.Connecting or
            CallStatus.Reconnecting))
        {
            throw new InvalidOperationException(
                "The call is not establishing a media connection.");
        }

        now = ValidateTimestamp(
            now,
            ConnectedAt ?? AcceptedAt!.Value);

        var expiresAt = Status == CallStatus.Connecting
            ? ConnectionExpiresAt!.Value
            : ReconnectionExpiresAt!.Value;

        if (now >= expiresAt)
        {
            throw new InvalidOperationException(
                "The media connection timeout has elapsed.");
        }

        if (userId == CallerId)
        {
            if (CallerMediaConnected)
            {
                return false;
            }

            CallerMediaConnected = true;
        }
        else
        {
            if (RecipientMediaConnected)
            {
                return false;
            }

            RecipientMediaConnected = true;
        }

        if (CallerMediaConnected &&
            RecipientMediaConnected)
        {
            if (Status == CallStatus.Connecting)
            {
                MarkAsConnected(now);
            }
            else
            {
                CompleteReconnection(now);
            }
        }

        return true;
    }

    public bool RecordHeartbeat(
        Guid userId,
        int generation,
        DateTimeOffset now)
    {
        EnsureParticipant(userId);
        EnsureStatus(CallStatus.Active);

        if (generation != MediaConnectionGeneration)
        {
            throw new InvalidOperationException(
                "Invalid media connection generation.");
        }

        now = ValidateTimestamp(
            now,
            ConnectedAt!.Value);

        if (userId == CallerId)
        {
            if (CallerLastHeartbeatAt.HasValue &&
                now <= CallerLastHeartbeatAt.Value)
            {
                return false;
            }

            CallerLastHeartbeatAt = now;
        }
        else
        {
            if (RecipientLastHeartbeatAt.HasValue &&
                now <= RecipientLastHeartbeatAt.Value)
            {
                return false;
            }

            RecipientLastHeartbeatAt = now;
        }

        return true;
    }

    public DateTimeOffset? GetHeartbeatExpiresAt(
        TimeSpan heartbeatTimeout)
    {
        ValidateTimeout(heartbeatTimeout);

        if (Status != CallStatus.Active ||
            !CallerLastHeartbeatAt.HasValue ||
            !RecipientLastHeartbeatAt.HasValue)
        {
            return null;
        }

        var oldestHeartbeat =
            CallerLastHeartbeatAt.Value <=
            RecipientLastHeartbeatAt.Value
                ? CallerLastHeartbeatAt.Value
                : RecipientLastHeartbeatAt.Value;

        return oldestHeartbeat.Add(heartbeatTimeout);
    }

    public void ExpireHeartbeat(
        DateTimeOffset now,
        TimeSpan heartbeatTimeout)
    {
        EnsureStatus(CallStatus.Active);

        var expiresAt =
            GetHeartbeatExpiresAt(heartbeatTimeout);

        if (!expiresAt.HasValue ||
            now < expiresAt.Value)
        {
            throw new InvalidOperationException(
                "The heartbeat timeout has not elapsed.");
        }

        Finish(
            CallStatus.Failed,
            CallTerminationReason.HeartbeatTimeout,
            expiresAt.Value);
    }

    public void Cancel(
        Guid userId,
        DateTimeOffset now)
    {
        if (userId != CallerId)
        {
            throw new InvalidOperationException(
                "Only the caller can cancel the invitation.");
        }

        EnsureStatus(CallStatus.Ringing);

        now = ValidateTimestamp(now, CreatedAt);

        if (now >= RingingExpiresAt)
        {
            throw new InvalidOperationException(
                "The call invitation has expired.");
        }

        Finish(
            CallStatus.Cancelled,
            CallTerminationReason.Cancelled,
            now);
    }

    public void MarkAsMissed(DateTimeOffset now)
    {
        EnsureStatus(CallStatus.Ringing);

        now = ValidateTimestamp(now, CreatedAt);

        if (now < RingingExpiresAt)
        {
            throw new InvalidOperationException(
                "The ringing timeout has not elapsed.");
        }

        Finish(
            CallStatus.Missed,
            CallTerminationReason.RingingTimeout,
            RingingExpiresAt);
    }

    private void MarkAsConnected(DateTimeOffset now)
    {
        EnsureStatus(CallStatus.Connecting);

        now = ValidateTimestamp(
            now,
            AcceptedAt!.Value);

        if (now >= ConnectionExpiresAt!.Value)
        {
            throw new InvalidOperationException(
                "The connection timeout has elapsed.");
        }

        EnsureBothParticipantsConnected();

        ConnectedAt = now;
        ConnectionExpiresAt = null;
        CallerLastHeartbeatAt = now;
        RecipientLastHeartbeatAt = now;
        Status = CallStatus.Active;
    }

    public void StartReconnection(
        DateTimeOffset now,
        TimeSpan reconnectionTimeout)
    {
        EnsureStatus(CallStatus.Active);
        ValidateTimeout(reconnectionTimeout);

        now = ValidateTimestamp(now, ConnectedAt!.Value);

        ResetMediaConnectionState();

        ReconnectionExpiresAt =
            now.Add(reconnectionTimeout);
        Status = CallStatus.Reconnecting;
    }

    private void CompleteReconnection(
        DateTimeOffset now)
    {
        EnsureStatus(CallStatus.Reconnecting);

        now = ValidateTimestamp(
            now,
            ConnectedAt!.Value);

        if (now >= ReconnectionExpiresAt!.Value)
        {
            throw new InvalidOperationException(
                "The reconnection timeout has elapsed.");
        }

        EnsureBothParticipantsConnected();

        ReconnectionExpiresAt = null;
        CallerLastHeartbeatAt = now;
        RecipientLastHeartbeatAt = now;
        Status = CallStatus.Active;
    }

    public bool ReportMediaDisconnected(
        Guid userId,
        int generation,
        DateTimeOffset now,
        TimeSpan reconnectionTimeout)
    {
        EnsureParticipant(userId);

        if (generation != MediaConnectionGeneration)
        {
            throw new InvalidOperationException(
                "Invalid media connection generation.");
        }

        if (Status == CallStatus.Active)
        {
            StartReconnection(
                now,
                reconnectionTimeout);

            return true;
        }

        if (Status is not (
            CallStatus.Connecting or
            CallStatus.Reconnecting))
        {
            throw new InvalidOperationException(
                "Media disconnection is not allowed " +
                "in the current call state.");
        }

        now = ValidateTimestamp(
            now,
            ConnectedAt ?? AcceptedAt!.Value);

        var expiresAt = Status == CallStatus.Connecting
            ? ConnectionExpiresAt!.Value
            : ReconnectionExpiresAt!.Value;

        if (now >= expiresAt)
        {
            throw new InvalidOperationException(
                "The media connection timeout has elapsed.");
        }

        var wasConnected = userId == CallerId
            ? CallerMediaConnected
            : RecipientMediaConnected;

        if (!wasConnected)
        {
            return false;
        }

        ResetMediaConnectionState();

        return true;
    }

    public void ExpireConnection(DateTimeOffset now)
    {
        EnsureStatus(CallStatus.Connecting);

        if (now < ConnectionExpiresAt!.Value)
        {
            throw new InvalidOperationException(
                "The connection timeout has not elapsed.");
        }

        Finish(
            CallStatus.Failed,
            CallTerminationReason.ConnectionTimeout,
            ConnectionExpiresAt.Value);
    }

    public void ExpireReconnection(DateTimeOffset now)
    {
        EnsureStatus(CallStatus.Reconnecting);

        if (now < ReconnectionExpiresAt!.Value)
        {
            throw new InvalidOperationException(
                "The reconnection timeout has not elapsed.");
        }

        Finish(
            CallStatus.Failed,
            CallTerminationReason.ReconnectionTimeout,
            ReconnectionExpiresAt.Value);
    }

    public void End(
        Guid userId,
        DateTimeOffset now)
    {
        EnsureParticipant(userId);

        if (IsTerminal())
        {
            return;
        }

        if (Status == CallStatus.Ringing)
        {
            throw new InvalidOperationException(
                "A ringing call must be cancelled or declined.");
        }

        Finish(
            ConnectedAt.HasValue
                ? CallStatus.Completed
                : CallStatus.Failed,
            CallTerminationReason.HangUp,
            now);
    }

    public void Fail(
        CallTerminationReason reason,
        DateTimeOffset now)
    {
        if (IsTerminal())
        {
            return;
        }

        if (reason is not (
            CallTerminationReason.MediaConnectionFailed or
            CallTerminationReason.SignedOut or
            CallTerminationReason.AccessRevoked))
        {
            throw new ArgumentException(
                "Invalid failure reason.",
                nameof(reason));
        }

        Finish(CallStatus.Failed, reason, now);
    }

    public void MarkMissedCallAsRead(
        Guid userId,
        DateTimeOffset now)
    {
        EnsureRecipient(userId);
        EnsureStatus(CallStatus.Missed);

        now = ValidateTimestamp(now, EndedAt!.Value);

        MissedCallReadAt ??= now;
    }

    private void Finish(
        CallStatus status,
        CallTerminationReason reason,
        DateTimeOffset now)
    {
        now = ValidateTimestamp(
            now,
            ConnectedAt ?? AcceptedAt ?? CreatedAt);

        Status = status;
        TerminationReason = reason;
        EndedAt = now;

        DurationSeconds = ConnectedAt.HasValue
            ? (long)(now - ConnectedAt.Value).TotalSeconds
            : 0;

        ConnectionExpiresAt = null;
        ReconnectionExpiresAt = null;

        CallerMediaConnected = false;
        RecipientMediaConnected = false;
        CallerEndpointHash = null;
        RecipientEndpointHash = null;
        CallerLastHeartbeatAt = null;
        RecipientLastHeartbeatAt = null;
    }

    private void ResetMediaConnectionState()
    {
        MediaConnectionGeneration =
            checked(MediaConnectionGeneration + 1);

        CallerMediaConnected = false;
        RecipientMediaConnected = false;
        CallerLastHeartbeatAt = null;
        RecipientLastHeartbeatAt = null;
    }

    private void EnsureBothParticipantsConnected()
    {
        if (!CallerMediaConnected ||
            !RecipientMediaConnected)
        {
            throw new InvalidOperationException(
                "Both participants must confirm the media connection.");
        }
    }

    private void EnsureParticipant(Guid userId)
    {
        if (!IsParticipant(userId))
        {
            throw new InvalidOperationException(
                "The user is not a call participant.");
        }
    }

    private void EnsureRecipient(Guid userId)
    {
        if (userId != RecipientId)
        {
            throw new InvalidOperationException(
                "Only the recipient can perform this operation.");
        }
    }

    private void EnsureStatus(CallStatus expectedStatus)
    {
        if (Status != expectedStatus)
        {
            throw new InvalidOperationException(
                $"Invalid call state: {Status}.");
        }
    }

    private static void ValidateTimeout(TimeSpan timeout)
    {
        if (timeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(timeout));
        }
    }

    private static DateTimeOffset ValidateTimestamp(
        DateTimeOffset timestamp,
        DateTimeOffset minimum)
    {
        timestamp = timestamp.ToUniversalTime();

        if (timestamp < minimum)
        {
            throw new ArgumentOutOfRangeException(nameof(timestamp));
        }

        return timestamp;
    }
}
