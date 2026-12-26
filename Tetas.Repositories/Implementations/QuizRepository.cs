namespace Tetas.Repositories.Implementations
{
    using Contracts;
    using Domain.Entities;
    using Domain.Helpers;
    using Infraestructure;
    using Microsoft.EntityFrameworkCore;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;

    public class QuizRepository : Repository<Quiz>, IQuiz
    {
        private readonly ApplicationDbContext _context;

        public QuizRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task<Quiz> GetWithQuestionsAsync(long id)
        {
            var quiz = await _context.Quizzes
                .Include(q => q.Questions).ThenInclude(q => q.Options)
                .AsSplitQuery()
                .FirstOrDefaultAsync(q => q.Id == id);

            if (quiz != null)
            {
                quiz.Questions = quiz.Questions.OrderBy(q => q.Order).ToList();
                foreach (var question in quiz.Questions)
                {
                    question.Options = question.Options.OrderBy(o => o.Order).ToList();
                }
            }

            return quiz;
        }

        public async Task<List<QuizModel>> GetForGroupAsync(GroupAccess access)
        {
            var isStaff = access.IsStaff;
            return await SelectAsync(_context.Quizzes
                .Where(q => q.GroupId == access.Group.Id && (isStaff || q.Published)), access.Member.UserId, isStaff, access.CanManage);
        }

        public async Task<List<QuizModel>> GetOpenAsync(string studentId)
        {
            var now = DateTime.UtcNow;
            var quizzes = await SelectAsync(_context.Quizzes
                .Where(q => q.Published && !q.Group.Archived && !q.Group.Deleted
                            && (q.ClosesAt == null || q.ClosesAt > now)
                            && q.Group.GroupMembers.Any(m => m.UserId == studentId && m.State && !m.Banned
                                                             && m.MemberType == MemberType.Publisher)
                            && !q.Attempts.Any(a => a.UserId == studentId && a.FinishedAt != null)), studentId, false, false);

            return quizzes.OrderBy(q => q.ClosesAt ?? DateTime.MaxValue).ToList();
        }

        public async Task<QuizModel> GetModelAsync(long quizId, GroupAccess access)
        {
            return (await SelectAsync(_context.Quizzes.Where(q => q.Id == quizId),
                access.Member.UserId, access.IsStaff, access.CanManage)).FirstOrDefault();
        }

        private static async Task<List<QuizModel>> SelectAsync(IQueryable<Quiz> query, string userId, bool isStaff, bool canManage)
        {
            var rows = await query.AsNoTracking()
                .OrderByDescending(q => q.Id)
                .Select(q => new
                {
                    Quiz = q,
                    GroupName = q.Group.Name,
                    q.Group.Color,
                    Questions = q.Questions.Count(),
                    Students = q.Group.GroupMembers
                        .Count(m => m.State && !m.Banned && m.MemberType == MemberType.Publisher),
                    Participants = q.Attempts.Where(a => a.FinishedAt != null).Select(a => a.UserId).Distinct().Count(),
                    Mine = q.Attempts.Where(a => a.UserId == userId)
                        .Select(a => new { a.Id, a.FinishedAt, a.Correct, a.Total, a.Live }).ToList()
                })
                .AsSplitQuery()
                .ToListAsync();

            return rows.Select(r =>
            {
                var finished = r.Mine.Where(a => a.FinishedAt != null).ToList();
                var best = finished.OrderByDescending(a => a.Total == 0 ? 0 : (double)a.Correct / a.Total).FirstOrDefault();

                return new QuizModel
                {
                    Id = r.Quiz.Id,
                    GroupId = r.Quiz.GroupId,
                    GroupName = r.GroupName,
                    GroupColor = r.Color,
                    Title = r.Quiz.Name,
                    Description = r.Quiz.Description,
                    CreatedAt = r.Quiz.CreatedAt,
                    Published = r.Quiz.Published,
                    ClosesAt = r.Quiz.ClosesAt,
                    MaxAttempts = r.Quiz.MaxAttempts,
                    SecondsPerQuestion = r.Quiz.SecondsPerQuestion,
                    ShuffleQuestions = r.Quiz.ShuffleQuestions,
                    QuestionCount = r.Questions,
                    IsStaff = isStaff,
                    CanManage = canManage,
                    StudentCount = r.Students,
                    ParticipantCount = r.Participants,
                    AttemptsUsed = finished.Count(a => !a.Live),
                    BestCorrect = best?.Correct,
                    BestTotal = best?.Total,
                    OpenAttemptId = r.Mine.Where(a => a.FinishedAt == null).Select(a => (long?)a.Id).FirstOrDefault(),
                    LastAttemptId = finished.OrderByDescending(a => a.Id).Select(a => (long?)a.Id).FirstOrDefault()
                };
            }).ToList();
        }

        public async Task<bool> HasAttemptsAsync(long quizId)
        {
            return await _context.QuizAttempts.AnyAsync(a => a.QuizId == quizId);
        }

        public async Task<Quiz> SaveAsync(Quiz quiz, QuizForm form)
        {
            quiz.Name = form.Name.Trim();
            quiz.Description = form.Description?.Trim();
            quiz.SecondsPerQuestion = form.SecondsPerQuestion;
            quiz.MaxAttempts = form.MaxAttempts;
            quiz.ShuffleQuestions = form.ShuffleQuestions;
            quiz.ClosesAt = form.ClosesAt;

            var isNew = quiz.Id == 0;
            if (isNew)
            {
                quiz.CreatedAt = DateTime.UtcNow;
                quiz.Questions = new List<QuizQuestion>();
                _context.Quizzes.Add(quiz);
            }
            else if (!await HasAttemptsAsync(quiz.Id))
            {
                foreach (var question in quiz.Questions)
                {
                    _context.QuizOptions.RemoveRange(question.Options);
                }
                _context.QuizQuestions.RemoveRange(quiz.Questions);
                quiz.Questions = new List<QuizQuestion>();
            }
            else
            {
                await _context.SaveChangesAsync();
                return quiz;
            }

            var order = 0;
            foreach (var item in form.Questions)
            {
                quiz.Questions.Add(new QuizQuestion
                {
                    Text = item.Text.Trim(),
                    Explanation = item.Explanation?.Trim(),
                    Order = order++,
                    Options = item.Options
                        .Where(o => !string.IsNullOrWhiteSpace(o.Text))
                        .Select((o, i) => new QuizOption { Text = o.Text.Trim(), IsCorrect = o.IsCorrect, Order = i })
                        .ToList()
                });
            }

            await _context.SaveChangesAsync();
            return quiz;
        }

        public async Task SetPublishedAsync(Quiz quiz, bool published)
        {
            quiz.Published = published;
            await _context.SaveChangesAsync();
        }

        public async Task<QuizAttempt> StartAsync(Quiz quiz, string userId)
        {
            var open = await _context.QuizAttempts
                .FirstOrDefaultAsync(a => a.QuizId == quiz.Id && a.UserId == userId && a.FinishedAt == null);
            if (open != null)
            {
                return open;
            }

            var used = await _context.QuizAttempts
                .CountAsync(a => a.QuizId == quiz.Id && a.UserId == userId && !a.Live);
            if (quiz.MaxAttempts > 0 && used >= quiz.MaxAttempts)
            {
                return null;
            }

            var attempt = new QuizAttempt
            {
                QuizId = quiz.Id,
                UserId = userId,
                StartedAt = DateTime.UtcNow,
                Total = await _context.QuizQuestions.CountAsync(q => q.QuizId == quiz.Id)
            };
            _context.QuizAttempts.Add(attempt);
            await _context.SaveChangesAsync();
            return attempt;
        }

        public async Task<QuizAttempt> GetAttemptAsync(long attemptId)
        {
            return await _context.QuizAttempts
                .Include(a => a.User)
                .Include(a => a.Answers)
                .AsSplitQuery()
                .FirstOrDefaultAsync(a => a.Id == attemptId);
        }

        public async Task<bool> AnswerAsync(QuizAttempt attempt, long questionId, long optionId)
        {
            var option = await _context.QuizOptions
                .FirstOrDefaultAsync(o => o.Id == optionId && o.QuestionId == questionId && o.Question.QuizId == attempt.QuizId);
            if (option == null)
            {
                return false;
            }

            var answer = attempt.Answers.FirstOrDefault(a => a.QuestionId == questionId);
            if (answer == null)
            {
                answer = new QuizAnswer { AttemptId = attempt.Id, QuestionId = questionId };
                attempt.Answers.Add(answer);
            }

            answer.OptionId = optionId;
            answer.IsCorrect = option.IsCorrect;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<QuizAttempt> FinishAsync(QuizAttempt attempt)
        {
            attempt.FinishedAt = DateTime.UtcNow;
            attempt.Correct = attempt.Answers.Count(a => a.IsCorrect);
            attempt.Total = await _context.QuizQuestions.CountAsync(q => q.QuizId == attempt.QuizId);
            await _context.SaveChangesAsync();
            return attempt;
        }

        public async Task<QuizAttemptModel> GetAttemptModelAsync(QuizAttempt attempt, GroupAccess access)
        {
            var quiz = await GetWithQuestionsAsync(attempt.QuizId);
            var finished = attempt.FinishedAt.HasValue;
            var questions = quiz.Questions.ToList();

            if (!finished && quiz.ShuffleQuestions)
            {
                var random = new Random((int)(attempt.Id % int.MaxValue));
                questions = questions.OrderBy(_ => random.Next()).ToList();
            }

            return new QuizAttemptModel
            {
                Id = attempt.Id,
                Quiz = await GetModelAsync(quiz.Id, access),
                Person = PersonModel.From(attempt.User),
                StartedAt = attempt.StartedAt,
                FinishedAt = attempt.FinishedAt,
                Correct = attempt.Correct,
                Total = attempt.Total,
                Live = attempt.Live,
                Questions = questions.Select(q => new QuestionModel
                {
                    Id = q.Id,
                    Text = q.Text,
                    Explanation = finished ? q.Explanation : null,
                    CorrectId = finished ? q.Options.First(o => o.IsCorrect).Id : null,
                    ChosenId = attempt.Answers.FirstOrDefault(a => a.QuestionId == q.Id)?.OptionId,
                    Options = q.Options.Select(o => new OptionModel { Id = o.Id, Text = o.Text }).ToList()
                }).ToList()
            };
        }

        public async Task<QuizReportModel> GetReportAsync(Quiz quiz, GroupAccess access)
        {
            var attempts = await _context.QuizAttempts.AsNoTracking()
                .Include(a => a.User)
                .Include(a => a.Answers)
                .Where(a => a.QuizId == quiz.Id && a.FinishedAt != null)
                .AsSplitQuery()
                .ToListAsync();

            var students = await _context.GroupMembers.AsNoTracking()
                .Include(m => m.User)
                .Where(m => m.GroupId == quiz.GroupId && m.State && !m.Banned && m.MemberType == MemberType.Publisher)
                .OrderBy(m => m.User.Lastname).ThenBy(m => m.User.Name)
                .ToListAsync();

            var best = attempts
                .GroupBy(a => a.UserId)
                .Select(g => g.OrderByDescending(a => a.Total == 0 ? 0 : (double)a.Correct / a.Total).ThenBy(a => a.Id).First())
                .ToList();

            var answers = best.SelectMany(a => a.Answers).ToList();

            return new QuizReportModel
            {
                Quiz = await GetModelAsync(quiz.Id, access),
                Questions = quiz.Questions.Select(q => new QuestionModel
                {
                    Id = q.Id,
                    Text = q.Text,
                    Explanation = q.Explanation,
                    CorrectId = q.Options.First(o => o.IsCorrect).Id,
                    AnswerCount = answers.Count(a => a.QuestionId == q.Id),
                    CorrectCount = answers.Count(a => a.QuestionId == q.Id && a.IsCorrect),
                    Options = q.Options.Select(o => new OptionModel
                    {
                        Id = o.Id,
                        Text = o.Text,
                        Count = answers.Count(a => a.OptionId == o.Id)
                    }).ToList()
                }).ToList(),
                Attempts = best
                    .OrderByDescending(a => a.Total == 0 ? 0 : (double)a.Correct / a.Total)
                    .ThenBy(a => a.User.Lastname)
                    .Select(a => new QuizAttemptModel
                    {
                        Id = a.Id,
                        Person = PersonModel.From(a.User),
                        StartedAt = a.StartedAt,
                        FinishedAt = a.FinishedAt,
                        Correct = a.Correct,
                        Total = a.Total,
                        Live = a.Live
                    }).ToList(),
                Missing = students.Where(m => attempts.All(a => a.UserId != m.UserId))
                    .Select(m => PersonModel.From(m.User)).ToList()
            };
        }

        public async Task SaveLiveResultsAsync(IEnumerable<QuizAttempt> attempts)
        {
            _context.QuizAttempts.AddRange(attempts);
            await _context.SaveChangesAsync();
        }
    }
}
