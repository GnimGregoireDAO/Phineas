using System;
using System.Collections.Generic;
using System.Text;

namespace Phineas.Domain.Entities
{
    public class ConversationReadState
    {
        public Guid ConversationId { get; set; }
        public Conversation Conversation { get; set; } = null!;

        public Guid UserId { get; set; }
        public AppUser User { get; set; } = null!;

        public long LastReadSequence { get; set; }

        public DateTimeOffset UpdatedAt { get; set; }
            = DateTimeOffset.UtcNow;
    }
}
