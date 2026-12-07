using System;
using System.Collections.Generic;
using System.Text;

namespace Phineas.Domain.Entities
{

    public class Conversation
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid UserOneId { get; set; }
        public AppUser UserOne { get; set; } = null!;

        public Guid UserTwoId { get; set; }
        public AppUser UserTwo { get; set; } = null!;

        public DateTimeOffset CreatedAt { get; set; }
            = DateTimeOffset.UtcNow;

        public long LastMessageSequence { get; set; }

        public ICollection<Message> Messages { get; set; }
            = new HashSet<Message>();

        public ICollection<CallSession> Calls { get; set; }
            = new HashSet<CallSession>();

        public ICollection<ConversationReadState> ReadStates { get; set; }
            = new HashSet<ConversationReadState>();
    }
}
