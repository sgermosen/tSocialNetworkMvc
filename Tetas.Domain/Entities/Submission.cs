namespace Tetas.Domain.Entities
{
    using System;
    using System.Collections.Generic;

    public class Submission
    {
        public long Id { get; set; }

        public long AssignmentId { get; set; }

        public Assignment Assignment { get; set; }

        public string StudentId { get; set; }

        public ApplicationUser Student { get; set; }

        public string Body { get; set; }

        public DateTime? SubmittedAt { get; set; }

        public double? Score { get; set; }

        public string Feedback { get; set; }

        public DateTime? GradedAt { get; set; }

        public string GradedById { get; set; }

        public ApplicationUser GradedBy { get; set; }

        public ICollection<Attachment> Attachments { get; set; }
    }
}
