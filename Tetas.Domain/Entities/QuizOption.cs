namespace Tetas.Domain.Entities
{
    public class QuizOption
    {
        public long Id { get; set; }

        public long QuestionId { get; set; }

        public QuizQuestion Question { get; set; }

        public string Text { get; set; }

        public bool IsCorrect { get; set; }

        public int Order { get; set; }
    }
}
