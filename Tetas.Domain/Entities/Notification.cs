namespace Tetas.Domain.Entities
{
    using Domain.Helpers;
    using System;

    public class Notification
    {
        public long Id { get; set; }

        public string RecipientId { get; set; }

        public ApplicationUser Recipient { get; set; }

        public NotificationKind Kind { get; set; }

        public string ActorId { get; set; }

        public ApplicationUser Actor { get; set; }

        public string Message { get; set; }

        public string Url { get; set; }

        public long? GroupId { get; set; }

        public long? TargetId { get; set; }

        public bool IsRead { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
