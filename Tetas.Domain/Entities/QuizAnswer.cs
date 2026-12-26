namespace Tetas.Domain.Entities
{
    public class QuizAnswer
    {
        public long Id { get; set; }

        public long AttemptId { get; set; }

        public QuizAttempt Attempt { get; set; }

        public long QuestionId { get; set; }

        public QuizQuestion Question { get; set; }

        public long? OptionId { get; set; }

        public QuizOption Option { get; set; }

        public bool IsCorrect { get; set; }
    }
}
