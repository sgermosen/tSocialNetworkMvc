namespace Tetas.Domain.Entities
{
    using System;

    public class Attachment
    {
        public long Id { get; set; }

        public string Key { get; set; }

        public string FileName { get; set; }

        public string ContentType { get; set; }

        public long Size { get; set; }

        public int? Width { get; set; }

        public int? Height { get; set; }

        public string OwnerId { get; set; }

        public ApplicationUser Owner { get; set; }

        public DateTime CreatedAt { get; set; }

        public long? PostId { get; set; }

        public Post Post { get; set; }

        public long? AssignmentId { get; set; }

        public Assignment Assignment { get; set; }

        public long? SubmissionId { get; set; }

        public Submission Submission { get; set; }

        public long? MessageId { get; set; }

        public ChatMessage Message { get; set; }
    }
}
