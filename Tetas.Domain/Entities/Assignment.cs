namespace Tetas.Domain.Entities
{
    using Domain.Helpers;
    using System;
    using System.Collections.Generic;

    public class Assignment : BaseEntity, IBaseEntity
    {
        public string Instructions { get; set; }

        public long GroupId { get; set; }

        public Group Group { get; set; }

        public string OwnerId { get; set; }

        public ApplicationUser Owner { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? DueAt { get; set; }

        public bool AllowLate { get; set; }

        public double MaxScore { get; set; }

        public DateTime? ReminderSentAt { get; set; }

        public ICollection<Submission> Submissions { get; set; }

        public ICollection<Attachment> Attachments { get; set; }
    }
}
