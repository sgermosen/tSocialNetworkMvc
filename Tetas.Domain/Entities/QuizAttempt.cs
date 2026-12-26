namespace Tetas.Domain.Entities
{
    using System;
    using System.Collections.Generic;

    public class QuizAttempt
    {
        public long Id { get; set; }

        public long QuizId { get; set; }

        public Quiz Quiz { get; set; }

        public string UserId { get; set; }

        public ApplicationUser User { get; set; }

        public DateTime StartedAt { get; set; }

        public DateTime? FinishedAt { get; set; }

        public int Correct { get; set; }

        public int Total { get; set; }

        public int Points { get; set; }

        public bool Live { get; set; }

        public ICollection<QuizAnswer> Answers { get; set; }
    }
}
