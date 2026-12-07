namespace Phineas.Domain.Entities;

public class AppUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string ClerkUserId { get; set; }
    public required string Email { get; set; }
    public required string DisplayName { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Role> Roles { get; set; } = new HashSet<Role>();
    public ICollection<Transaction> CreatedTransactions { get; set; } = new HashSet<Transaction>();
    public ICollection<Transaction> DecidedTransactions { get; set; } = new HashSet<Transaction>();
    public ICollection<Announcement> Announcements { get; set; } = new HashSet<Announcement>();
    public ICollection<VehicleStatusHistory> VehicleStatusChanges { get; set; } = new HashSet<VehicleStatusHistory>();
    public ICollection<DocumentAccessLog> DocumentAccessLogs { get; set; } = new HashSet<DocumentAccessLog>();

    public ICollection<Conversation> ConversationsAsFirstParticipant
    { get; set; } = new HashSet<Conversation>();

    public ICollection<Conversation> ConversationsAsSecondParticipant
    { get; set; } = new HashSet<Conversation>();

    public ICollection<Message> SentMessages
    { get; set; } = new HashSet<Message>();

    public ICollection<ConversationReadState> ConversationReadStates
    { get; set; } = new HashSet<ConversationReadState>();

    public ICollection<CallSession> OutgoingCalls
    { get; set; } = new HashSet<CallSession>();

    public ICollection<CallSession> IncomingCalls
    { get; set; } = new HashSet<CallSession>();

    public ActiveCallReservation? ActiveCallReservation
    { get; set; }
}
