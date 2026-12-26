namespace Tetas.Domain.Entities
{
    using System;
    using System.Collections.Generic;

    public class Conversation
    {
        public long Id { get; set; }

        public string FirstUserId { get; set; }

        public ApplicationUser FirstUser { get; set; }

        public string SecondUserId { get; set; }

        public ApplicationUser SecondUser { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime LastMessageAt { get; set; }

        public ICollection<ChatMessage> Messages { get; set; }
    }
}
