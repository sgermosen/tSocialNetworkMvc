namespace Tetas.Domain.Entities
{
    using Domain.Helpers;
    using System;
    using System.Collections.Generic;

    public class Quiz : BaseEntity, IBaseEntity
    {
        public string Description { get; set; }

        public long GroupId { get; set; }

        public Group Group { get; set; }

        public string OwnerId { get; set; }

        public ApplicationUser Owner { get; set; }

        public DateTime CreatedAt { get; set; }

        public bool Published { get; set; }

        public DateTime? ClosesAt { get; set; }

        public int MaxAttempts { get; set; }

        public bool ShuffleQuestions { get; set; }

        public int SecondsPerQuestion { get; set; }

        public ICollection<QuizQuestion> Questions { get; set; }

        public ICollection<QuizAttempt> Attempts { get; set; }
    }
}
