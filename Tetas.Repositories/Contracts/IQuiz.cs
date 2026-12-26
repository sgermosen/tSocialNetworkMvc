namespace Tetas.Repositories.Contracts
{
    using Domain.Entities;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;

    public interface IQuiz : IRepository<Quiz>
    {
        Task<Quiz> GetWithQuestionsAsync(long id);

        Task<List<QuizModel>> GetForGroupAsync(GroupAccess access);

        Task<List<QuizModel>> GetOpenAsync(string studentId);

        Task<QuizModel> GetModelAsync(long quizId, GroupAccess access);

        Task<bool> HasAttemptsAsync(long quizId);

        Task<Quiz> SaveAsync(Quiz quiz, QuizForm form);

        Task SetPublishedAsync(Quiz quiz, bool published);

        Task<QuizAttempt> StartAsync(Quiz quiz, string userId);

        Task<QuizAttempt> GetAttemptAsync(long attemptId);

        Task<bool> AnswerAsync(QuizAttempt attempt, long questionId, long optionId);

        Task<QuizAttempt> FinishAsync(QuizAttempt attempt);

        Task<QuizAttemptModel> GetAttemptModelAsync(QuizAttempt attempt, GroupAccess access);

        Task<QuizReportModel> GetReportAsync(Quiz quiz, GroupAccess access);

        Task SaveLiveResultsAsync(IEnumerable<QuizAttempt> attempts);
    }
}
