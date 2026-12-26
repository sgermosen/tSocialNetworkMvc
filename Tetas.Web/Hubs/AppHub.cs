namespace Tetas.Web.Hubs
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.SignalR;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Services;

    [Authorize(AuthenticationSchemes = "Identity.Application,Bearer")]
    public class AppHub : Hub
    {
        private readonly LiveQuizService _live;
        private readonly IGroup _groups;

        public AppHub(LiveQuizService live, IGroup groups)
        {
            _live = live;
            _groups = groups;
        }

        public static string QuizRoom(long quizId)
        {
            return $"quiz-{quizId}";
        }

        public async Task<LiveStateModel> JoinQuiz(long quizId)
        {
            var groupId = _live.GetGroupId(quizId);
            if (groupId == null)
            {
                return null;
            }

            var access = await _groups.GetAccessAsync(groupId.Value, Context.UserIdentifier);
            if (!access.IsMember)
            {
                return null;
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, QuizRoom(quizId));
            return await _live.JoinAsync(quizId, Context.UserIdentifier, access);
        }

        public async Task<bool> AnswerQuiz(long quizId, long questionId, long optionId)
        {
            return await _live.AnswerAsync(quizId, Context.UserIdentifier, questionId, optionId);
        }

        public async Task NextQuiz(long quizId)
        {
            await _live.NextAsync(quizId, Context.UserIdentifier);
        }

        public async Task RevealQuiz(long quizId)
        {
            await _live.RevealAsync(quizId, Context.UserIdentifier);
        }

        public async Task CloseQuiz(long quizId)
        {
            await _live.CloseAsync(quizId, Context.UserIdentifier);
        }
    }
}
