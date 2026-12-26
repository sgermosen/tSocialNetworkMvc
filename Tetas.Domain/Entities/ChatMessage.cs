namespace Tetas.Domain.Entities
{
    using System;
    using System.Collections.Generic;

    public class ChatMessage
    {
        public long Id { get; set; }

        public long ConversationId { get; set; }

        public Conversation Conversation { get; set; }

        public string SenderId { get; set; }

        public ApplicationUser Sender { get; set; }

        public string Body { get; set; }

        public DateTime SentAt { get; set; }

        public DateTime? ReadAt { get; set; }

        public bool Deleted { get; set; }

        public ICollection<Attachment> Attachments { get; set; }
    }
}
