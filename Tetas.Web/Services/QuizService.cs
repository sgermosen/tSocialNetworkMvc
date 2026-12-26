namespace Tetas.Web.Services
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Helpers;

    public class QuizService
    {
        private readonly IQuiz _quizzes;
        private readonly IGroup _groups;
        private readonly LiveQuizService _live;
        private readonly INotificationService _notifications;

        public QuizService(IQuiz quizzes, IGroup groups, LiveQuizService live, INotificationService notifications)
        {
            _quizzes = quizzes;
            _groups = groups;
            _live = live;
            _notifications = notifications;
        }

        private List<QuizModel> WithLive(List<QuizModel> quizzes)
        {
            quizzes.ForEach(q => q.IsLive = _live.IsLive(q.Id));
            return quizzes;
        }

        public async Task<List<QuizModel>> GetOpenAsync(string userId)
        {
            return WithLive(await _quizzes.GetOpenAsync(userId));
        }

        public async Task<Result<List<QuizModel>>> GetForGroupAsync(long groupId, string userId)
        {
            var access = await _groups.GetAccessAsync(groupId, userId);
            return access.IsMember
                ? WithLive(await _quizzes.GetForGroupAsync(access))
                : Result<List<QuizModel>>.NotFound();
        }

        private async Task<(Quiz Quiz, GroupAccess Access)> FindAsync(long id, string userId)
        {
            var quiz = await _quizzes.GetWithQuestionsAsync(id);
            if (quiz == null)
            {
                return (null, null);
            }

            var access = await _groups.GetAccessAsync(quiz.GroupId, userId);
            var visible = access.IsMember && (access.IsStaff || quiz.Published || _live.Exists(id));
            return visible ? (quiz, access) : (null, null);
        }

        public async Task<Result<QuizModel>> GetAsync(long id, string userId)
        {
            var (quiz, access) = await FindAsync(id, userId);
            if (quiz == null)
            {
                return Result<QuizModel>.NotFound();
            }

            var model = await _quizzes.GetModelAsync(id, access);
            model.IsLive = _live.IsLive(id);
            return model;
        }

        public async Task<Result<QuizReportModel>> GetReportAsync(long id, string userId)
        {
            var (quiz, access) = await FindAsync(id, userId);
            if (quiz == null)
            {
                return Result<QuizReportModel>.NotFound();
            }

            if (!access.IsStaff)
            {
                return Result<QuizReportModel>.Forbidden();
            }

            var report = await _quizzes.GetReportAsync(quiz, access);
            report.Quiz.IsLive = _live.IsLive(id);
            return report;
        }

        public async Task<Result<QuizForm>> GetFormAsync(long id, string userId)
        {
            var (quiz, access) = await FindAsync(id, userId);
            if (quiz == null)
            {
                return Result<QuizForm>.NotFound();
            }

            if (!access.CanManage)
            {
                return Result<QuizForm>.Forbidden();
            }

            return new QuizForm
            {
                Name = quiz.Name,
                Description = quiz.Description,
                SecondsPerQuestion = quiz.SecondsPerQuestion,
                MaxAttempts = quiz.MaxAttempts,
                ShuffleQuestions = quiz.ShuffleQuestions,
                ClosesAt = quiz.ClosesAt,
                Published = quiz.Published,
                Questions = quiz.Questions.Select(q => new QuestionForm
                {
                    Id = q.Id,
                    Text = q.Text,
                    Explanation = q.Explanation,
                    Options = q.Options.Select(o => new OptionForm { Id = o.Id, Text = o.Text, IsCorrect = o.IsCorrect }).ToList()
                }).ToList()
            };
        }

        public async Task<bool> IsLockedAsync(long id)
        {
            return await _quizzes.HasAttemptsAsync(id);
        }

        public async Task<Result<Quiz>> CreateAsync(long groupId, QuizForm form, string userId)
        {
            var access = await _groups.GetAccessAsync(groupId, userId);
            if (!access.IsMember)
            {
                return Result<Quiz>.NotFound();
            }

            if (!access.CanManage)
            {
                return Result<Quiz>.Forbidden("Solo el docente puede crear quizzes.");
            }

            var quiz = await _quizzes.SaveAsync(new Quiz { GroupId = groupId, OwnerId = userId }, form);
            if (form.Published)
            {
                await PublishAsync(quiz, access.Group, userId);
            }

            return quiz;
        }

        public async Task<Result<Quiz>> UpdateAsync(long id, QuizForm form, string userId)
        {
            var (quiz, access) = await FindAsync(id, userId);
            if (quiz == null)
            {
                return Result<Quiz>.NotFound();
            }

            if (!access.CanManage)
            {
                return Result<Quiz>.Forbidden();
            }

            if (_live.IsLive(id))
            {
                return Result<Quiz>.Invalid("El quiz está en vivo. Termínalo antes de cambiarlo.");
            }

            await _quizzes.SaveAsync(quiz, form);
            if (form.Published && !quiz.Published)
            {
                await PublishAsync(quiz, access.Group, userId);
            }
            else if (!form.Published && quiz.Published)
            {
                await _quizzes.SetPublishedAsync(quiz, false);
            }

            return quiz;
        }

        private async Task PublishAsync(Quiz quiz, Group group, string userId)
        {
            await _quizzes.SetPublishedAsync(quiz, true);
            await _notifications.NotifyAsync(await _groups.GetStudentIdsAsync(group.Id), new Notification
            {
                Kind = NotificationKind.Quiz,
                ActorId = userId,
                Message = $"Nuevo quiz en {group.Name}: «{quiz.Name}»",
                Url = $"/quizzes/{quiz.Id}",
                GroupId = group.Id,
                TargetId = quiz.Id
            });
        }

        public async Task<Result<Quiz>> SetPublishedAsync(long id, bool published, string userId)
        {
            var (quiz, access) = await FindAsync(id, userId);
            if (quiz == null)
            {
                return Result<Quiz>.NotFound();
            }

            if (!access.CanManage)
            {
                return Result<Quiz>.Forbidden();
            }

            if (published && !quiz.Published)
            {
                await PublishAsync(quiz, access.Group, userId);
            }
            else
            {
                await _quizzes.SetPublishedAsync(quiz, published);
            }

            return quiz;
        }

        public async Task<Result<long>> DeleteAsync(long id, string userId)
        {
            var (quiz, access) = await FindAsync(id, userId);
            if (quiz == null)
            {
                return Result<long>.NotFound();
            }

            if (!access.CanManage)
            {
                return Result<long>.Forbidden();
            }

            await _live.CloseAsync(id, userId);
            quiz.Deleted = true;
            await _quizzes.UpdateAsync(quiz);
            return quiz.GroupId;
        }

        public async Task<Result<long>> StartAsync(long id, string userId)
        {
            var (quiz, access) = await FindAsync(id, userId);
            if (quiz == null)
            {
                return Result<long>.NotFound();
            }

            var model = await _quizzes.GetModelAsync(id, access);
            if (!access.IsStudent || !access.CanWrite)
            {
                return Result<long>.Forbidden("Solo los estudiantes de la clase pueden responder este quiz.");
            }

            if (!model.CanStart)
            {
                return Result<long>.Forbidden(model.IsClosed
                    ? "Este quiz ya cerró."
                    : "Ya usaste todos tus intentos en este quiz.");
            }

            var attempt = await _quizzes.StartAsync(quiz, userId);
            return attempt == null
                ? Result<long>.Forbidden("Ya usaste todos tus intentos en este quiz.")
                : attempt.Id;
        }

        public async Task<Result<QuizAttemptModel>> GetAttemptAsync(long attemptId, string userId)
        {
            var attempt = await _quizzes.GetAttemptAsync(attemptId);
            if (attempt == null)
            {
                return Result<QuizAttemptModel>.NotFound();
            }

            var quiz = await _quizzes.GetWithQuestionsAsync(attempt.QuizId);
            if (quiz == null)
            {
                return Result<QuizAttemptModel>.NotFound();
            }

            var access = await _groups.GetAccessAsync(quiz.GroupId, userId);
            if (!access.IsMember || (attempt.UserId != userId && !access.IsStaff))
            {
                return Result<QuizAttemptModel>.NotFound();
            }

            if (attempt.FinishedAt == null)
            {
                if (attempt.UserId != userId)
                {
                    return Result<QuizAttemptModel>.NotFound();
                }

                if (quiz.ClosesAt.HasValue && quiz.ClosesAt < System.DateTime.UtcNow)
                {
                    await _quizzes.FinishAsync(attempt);
                }
            }

            return await _quizzes.GetAttemptModelAsync(attempt, access);
        }

        private async Task<(Result Error, QuizAttempt Attempt)> FindOpenAttemptAsync(long attemptId, string userId)
        {
            var attempt = await _quizzes.GetAttemptAsync(attemptId);
            if (attempt == null || attempt.UserId != userId)
            {
                return (Result.NotFound(), null);
            }

            var (quiz, access) = await FindAsync(attempt.QuizId, userId);
            if (quiz == null)
            {
                return (Result.NotFound(), null);
            }

            if (attempt.FinishedAt.HasValue)
            {
                return (Result.Invalid("Ya entregaste este quiz."), null);
            }

            return (access.CanWrite ? null : Result.Forbidden(), attempt);
        }

        public async Task<Result> AnswerAsync(long attemptId, long questionId, long optionId, string userId)
        {
            var (error, attempt) = await FindOpenAttemptAsync(attemptId, userId);
            if (error != null)
            {
                return error;
            }

            var quiz = await _quizzes.GetByIdAsync(attempt.QuizId);
            if (quiz.ClosesAt.HasValue && quiz.ClosesAt < System.DateTime.UtcNow)
            {
                return Result.Invalid("Se acabó el tiempo de este quiz.");
            }

            return await _quizzes.AnswerAsync(attempt, questionId, optionId)
                ? Result.Ok()
                : Result.Invalid("Esa respuesta no pertenece a esta pregunta.");
        }

        public async Task<Result> FinishAsync(long attemptId, string userId)
        {
            var (error, attempt) = await FindOpenAttemptAsync(attemptId, userId);
            if (error != null)
            {
                return error;
            }

            await _quizzes.FinishAsync(attempt);
            return Result.Ok();
        }

        public async Task<Result<Quiz>> StartLiveAsync(long id, string userId)
        {
            var (quiz, access) = await FindAsync(id, userId);
            if (quiz == null)
            {
                return Result<Quiz>.NotFound();
            }

            if (!access.CanManage)
            {
                return Result<Quiz>.Forbidden("Solo el docente puede lanzar el quiz en vivo.");
            }

            if (_live.IsLive(id))
            {
                return quiz;
            }

            _live.Start(quiz, userId);
            await _notifications.NotifyAsync(await _groups.GetStudentIdsAsync(quiz.GroupId), new Notification
            {
                Kind = NotificationKind.QuizLive,
                ActorId = userId,
                Message = $"Quiz en vivo en {access.Group.Name}: «{quiz.Name}». ¡Entra ya!",
                Url = $"/quizzes/{quiz.Id}/en-vivo",
                GroupId = quiz.GroupId,
                TargetId = quiz.Id
            });
            return quiz;
        }

        public bool IsLive(long id)
        {
            return _live.Exists(id);
        }
    }
}
