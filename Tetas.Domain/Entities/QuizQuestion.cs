namespace Tetas.Domain.Entities
{
    using System.Collections.Generic;

    public class QuizQuestion
    {
        public long Id { get; set; }

        public long QuizId { get; set; }

        public Quiz Quiz { get; set; }

        public string Text { get; set; }

        public string Explanation { get; set; }

        public int Order { get; set; }

        public ICollection<QuizOption> Options { get; set; }
    }
}
