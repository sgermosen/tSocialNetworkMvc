namespace Tetas.Web.Services
{
    using Microsoft.AspNetCore.SignalR;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Infraestructure;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Hubs;

    public class LiveQuizService
    {
        private const int BasePoints = 500;
        private const int SpeedPoints = 500;
        private const int RankingSize = 5;
        private static readonly TimeSpan MaxIdle = TimeSpan.FromHours(3);

        private readonly ConcurrentDictionary<long, LiveSession> _sessions = new ConcurrentDictionary<long, LiveSession>();
        private readonly IHubContext<AppHub> _hub;
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<LiveQuizService> _logger;

        public LiveQuizService(IHubContext<AppHub> hub, IServiceScopeFactory scopes, ILogger<LiveQuizService> logger)
        {
            _hub = hub;
            _scopes = scopes;
            _logger = logger;
        }

        public bool IsLive(long quizId)
        {
            return _sessions.TryGetValue(quizId, out var session) && session.Phase != LivePhase.Finished
                                                                  && session.CreatedAt > DateTime.UtcNow - MaxIdle;
        }

        public bool Exists(long quizId)
        {
            return _sessions.ContainsKey(quizId);
        }

        public long? GetGroupId(long quizId)
        {
            return _sessions.TryGetValue(quizId, out var session) ? session.GroupId : null;
        }

        public void Start(Quiz quiz, string hostId)
        {
            foreach (var old in _sessions.Values.Where(s => s.CreatedAt < DateTime.UtcNow - MaxIdle).ToList())
            {
                _sessions.TryRemove(old.QuizId, out _);
            }

            var questions = quiz.Questions.OrderBy(q => q.Order).ToList();
            _sessions[quiz.Id] = new LiveSession
            {
                QuizId = quiz.Id,
                GroupId = quiz.GroupId,
                HostId = hostId,
                Title = quiz.Name,
                Seconds = quiz.SecondsPerQuestion,
                CreatedAt = DateTime.UtcNow,
                Questions = questions.Select(q => new LiveQuestion
                {
                    Id = q.Id,
                    Text = q.Text,
                    Explanation = q.Explanation,
                    CorrectId = q.Options.First(o => o.IsCorrect).Id,
                    Options = q.Options.OrderBy(o => o.Order)
                        .Select(o => new OptionModel { Id = o.Id, Text = o.Text }).ToList()
                }).ToList()
            };
        }

        public async Task<LiveStateModel> JoinAsync(long quizId, string userId, GroupAccess access)
        {
            if (!_sessions.TryGetValue(quizId, out var session))
            {
                return null;
            }

            var added = false;
            if (access.IsStudent && userId != session.HostId)
            {
                using var scope = _scopes.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var user = await context.Users.FindAsync(userId);

                lock (session.Lock)
                {
                    if (session.Phase != LivePhase.Finished && !session.Players.ContainsKey(userId))
                    {
                        session.Players[userId] = new LivePlayer { Person = PersonModel.From(user) };
                        added = true;
                    }
                }
            }

            if (added)
            {
                await BroadcastAsync(session);
            }

            return StateFor(session, userId);
        }

        public LiveStateModel GetState(long quizId, string userId)
        {
            return _sessions.TryGetValue(quizId, out var session) ? StateFor(session, userId) : null;
        }

        public async Task<bool> AnswerAsync(long quizId, string userId, long questionId, long optionId)
        {
            if (!_sessions.TryGetValue(quizId, out var session))
            {
                return false;
            }

            bool everyone;
            lock (session.Lock)
            {
                var question = session.Current;
                if (session.Phase != LivePhase.Question || question == null || question.Id != questionId
                    || session.EndsAt <= DateTime.UtcNow
                    || !session.Players.TryGetValue(userId, out var player)
                    || player.Answers.ContainsKey(questionId)
                    || question.Options.All(o => o.Id != optionId))
                {
                    return false;
                }

                var left = (session.EndsAt - DateTime.UtcNow).TotalSeconds / session.Seconds;
                var correct = question.CorrectId == optionId;
                var points = correct ? BasePoints + (int)Math.Round(SpeedPoints * Math.Clamp(left, 0, 1)) : 0;

                player.Answers[questionId] = new LiveAnswer { OptionId = optionId, Correct = correct, Points = points };
                everyone = session.Players.Values.All(p => p.Answers.ContainsKey(questionId));
            }

            if (everyone)
            {
                await RevealAsync(session);
            }
            else
            {
                await _hub.Clients.Group(AppHub.QuizRoom(quizId)).SendAsync("quizProgress", new
                {
                    quizId,
                    answered = session.AnsweredCount,
                    players = session.Players.Count
                });
            }

            return true;
        }

        public async Task NextAsync(long quizId, string userId)
        {
            if (!_sessions.TryGetValue(quizId, out var session) || session.HostId != userId)
            {
                return;
            }

            var finished = false;
            var index = 0;
            lock (session.Lock)
            {
                if (session.Phase == LivePhase.Finished || session.Phase == LivePhase.Question)
                {
                    return;
                }

                session.Index++;
                index = session.Index;
                finished = session.Index >= session.Questions.Count;
                session.Phase = finished ? LivePhase.Finished : LivePhase.Question;
                session.EndsAt = DateTime.UtcNow.AddSeconds(session.Seconds);
            }

            if (finished)
            {
                await SaveAsync(session);
            }

            await BroadcastAsync(session);

            if (!finished)
            {
                _ = RevealWhenTimeIsUpAsync(session, index);
            }
        }

        public async Task RevealAsync(long quizId, string userId)
        {
            if (_sessions.TryGetValue(quizId, out var session) && session.HostId == userId)
            {
                await RevealAsync(session);
            }
        }

        public async Task CloseAsync(long quizId, string userId)
        {
            if (!_sessions.TryGetValue(quizId, out var session) || session.HostId != userId)
            {
                return;
            }

            var save = false;
            lock (session.Lock)
            {
                if (session.Phase != LivePhase.Finished)
                {
                    save = session.Index >= 0;
                    session.Phase = LivePhase.Finished;
                }
            }

            if (save)
            {
                await SaveAsync(session);
            }

            await BroadcastAsync(session);
            _sessions.TryRemove(quizId, out _);
        }

        private async Task RevealAsync(LiveSession session)
        {
            lock (session.Lock)
            {
                if (session.Phase != LivePhase.Question)
                {
                    return;
                }

                session.Phase = LivePhase.Reveal;
            }

            await BroadcastAsync(session);
        }

        private async Task RevealWhenTimeIsUpAsync(LiveSession session, int index)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(session.Seconds).Add(TimeSpan.FromMilliseconds(400)));
                if (session.Index == index)
                {
                    await RevealAsync(session);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo cerrar la pregunta del quiz {QuizId}.", session.QuizId);
            }
        }

        private async Task BroadcastAsync(LiveSession session)
        {
            List<string> viewers;
            lock (session.Lock)
            {
                viewers = session.Players.Keys.Append(session.HostId).ToList();
            }

            foreach (var userId in viewers)
            {
                await _hub.Clients.User(userId).SendAsync("quiz", StateFor(session, userId));
            }
        }

        private static LiveStateModel StateFor(LiveSession session, string userId)
        {
            lock (session.Lock)
            {
                var ranking = session.Players.Values
                    .OrderByDescending(p => p.Points).ThenBy(p => p.Person.Name)
                    .Select((p, i) => new LivePlayerModel
                    {
                        Person = p.Person,
                        Points = p.Points,
                        Correct = p.Answers.Values.Count(a => a.Correct),
                        Position = i + 1
                    }).ToList();

                var isHost = session.HostId == userId;
                var question = session.Current;
                session.Players.TryGetValue(userId, out var me);
                LiveAnswer myAnswer = null;
                if (question != null && me != null)
                {
                    me.Answers.TryGetValue(question.Id, out myAnswer);
                }

                var revealed = session.Phase == LivePhase.Reveal;
                var state = new LiveStateModel
                {
                    QuizId = session.QuizId,
                    Title = session.Title,
                    Phase = session.Phase,
                    IsHost = isHost,
                    Number = Math.Min(session.Index + 1, session.Questions.Count),
                    Total = session.Questions.Count,
                    Seconds = session.Seconds,
                    RemainingMs = session.Phase == LivePhase.Question
                        ? Math.Max(0, (int)(session.EndsAt - DateTime.UtcNow).TotalMilliseconds)
                        : 0,
                    PlayerCount = session.Players.Count,
                    AnsweredCount = session.AnsweredCount,
                    MyOptionId = myAnswer?.OptionId,
                    MyLastPoints = revealed && me != null ? myAnswer?.Points ?? 0 : null,
                    Me = me == null || session.Phase == LivePhase.Question
                        ? null
                        : ranking.FirstOrDefault(r => r.Person.Id == userId)
                };

                if (question != null && session.Phase != LivePhase.Lobby)
                {
                    state.Question = new QuestionModel
                    {
                        Id = question.Id,
                        Text = question.Text,
                        CorrectId = revealed ? question.CorrectId : null,
                        Explanation = revealed ? question.Explanation : null,
                        Options = question.Options.Select(o => new OptionModel
                        {
                            Id = o.Id,
                            Text = o.Text,
                            Count = revealed ? session.Players.Values.Count(p =>
                                p.Answers.TryGetValue(question.Id, out var a) && a.OptionId == o.Id) : 0
                        }).ToList()
                    };
                }

                state.Players = session.Phase switch
                {
                    LivePhase.Lobby => ranking,
                    LivePhase.Finished => ranking,
                    LivePhase.Reveal => ranking.Take(RankingSize).ToList(),
                    _ => new List<LivePlayerModel>()
                };

                return state;
            }
        }

        private async Task SaveAsync(LiveSession session)
        {
            List<QuizAttempt> attempts;
            lock (session.Lock)
            {
                attempts = session.Players.Where(p => p.Value.Answers.Count > 0).Select(p => new QuizAttempt
                {
                    QuizId = session.QuizId,
                    UserId = p.Key,
                    StartedAt = session.CreatedAt,
                    FinishedAt = DateTime.UtcNow,
                    Correct = p.Value.Answers.Values.Count(a => a.Correct),
                    Total = session.Questions.Count,
                    Points = p.Value.Points,
                    Live = true,
                    Answers = p.Value.Answers.Select(a => new QuizAnswer
                    {
                        QuestionId = a.Key,
                        OptionId = a.Value.OptionId,
                        IsCorrect = a.Value.Correct
                    }).ToList()
                }).ToList();
            }

            using var scope = _scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IQuiz>().SaveLiveResultsAsync(attempts);
        }

        private class LiveSession
        {
            public object Lock { get; } = new object();

            public long QuizId { get; set; }

            public long GroupId { get; set; }

            public string HostId { get; set; }

            public string Title { get; set; }

            public int Seconds { get; set; }

            public DateTime CreatedAt { get; set; }

            public LivePhase Phase { get; set; }

            public int Index { get; set; } = -1;

            public DateTime EndsAt { get; set; }

            public List<LiveQuestion> Questions { get; set; }

            public Dictionary<string, LivePlayer> Players { get; } = new Dictionary<string, LivePlayer>();

            public LiveQuestion Current => Index >= 0 && Index < Questions.Count ? Questions[Index] : null;

            public int AnsweredCount
            {
                get {
                    var question = Current;
                    lock (Lock)
                    {
                        return question == null ? 0 : Players.Values.Count(p => p.Answers.ContainsKey(question.Id));
                    }
                }
            }
        }

        private class LiveQuestion
        {
            public long Id { get; set; }

            public string Text { get; set; }

            public string Explanation { get; set; }

            public long CorrectId { get; set; }

            public List<OptionModel> Options { get; set; }
        }

        private class LivePlayer
        {
            public PersonModel Person { get; set; }

            public Dictionary<long, LiveAnswer> Answers { get; } = new Dictionary<long, LiveAnswer>();

            public int Points => Answers.Values.Sum(a => a.Points);
        }

        private class LiveAnswer
        {
            public long OptionId { get; set; }

            public bool Correct { get; set; }

            public int Points { get; set; }
        }
    }
}
