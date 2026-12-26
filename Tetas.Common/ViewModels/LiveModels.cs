namespace Tetas.Common.ViewModels
{
    using System.Collections.Generic;

    public enum LivePhase
    {
        Lobby,
        Question,
        Reveal,
        Finished
    }

    public class LivePlayerModel
    {
        public PersonModel Person { get; set; }

        public int Points { get; set; }

        public int Correct { get; set; }

        public int Position { get; set; }
    }

    public class LiveStateModel
    {
        public long QuizId { get; set; }

        public string Title { get; set; }

        public LivePhase Phase { get; set; }

        public bool IsHost { get; set; }

        public int Number { get; set; }

        public int Total { get; set; }

        public int Seconds { get; set; }

        public int RemainingMs { get; set; }

        public QuestionModel Question { get; set; }

        public int PlayerCount { get; set; }

        public int AnsweredCount { get; set; }

        public List<LivePlayerModel> Players { get; set; } = new List<LivePlayerModel>();

        public LivePlayerModel Me { get; set; }

        public long? MyOptionId { get; set; }

        public int? MyLastPoints { get; set; }
    }
}
