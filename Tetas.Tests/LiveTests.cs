using Microsoft.AspNetCore.SignalR.Client;
using System.Collections.Concurrent;
using System.Net;
using Tetas.Common.ViewModels;
using Tetas.Tests.Support;

namespace Tetas.Tests;

public class LiveTests : IClassFixture<Classroom>
{
    private readonly Classroom _room;

    public LiveTests(Classroom room)
    {
        _room = room;
    }

    private class Player
    {
        public required HubConnection Hub { get; init; }

        public ConcurrentQueue<LiveStateModel> States { get; } = new();

        public async Task<LiveStateModel> WaitAsync(LivePhase phase, int number)
        {
            for (var i = 0; i < 100; i++)
            {
                var state = States.LastOrDefault();
                if (state != null && state.Phase == phase && state.Number == number)
                {
                    return state;
                }

                await Task.Delay(50);
            }

            throw new TimeoutException($"No llegó {phase} {number}");
        }
    }

    private async Task<Player> ConnectAsync(Person person)
    {
        var player = new Player { Hub = await (await Phone.OfAsync(_room.App, person)).ConnectAsync() };
        player.Hub.On<LiveStateModel>("quiz", player.States.Enqueue);
        return player;
    }

    [Fact]
    public async Task A_live_quiz_from_start_to_podium()
    {
        var quiz = await _room.CreateQuizAsync("En vivo", false);
        var luis = await ConnectAsync(_room.Luis);
        Assert.Null(await luis.Hub.InvokeAsync<LiveStateModel>("JoinQuiz", quiz));
        (await (await Phone.OfAsync(_room.App, _room.Luis)).PostAsync($"quizzes/{quiz}/live")).ExpectDenied();
        (await (await Phone.OfAsync(_room.App, _room.Ana)).PostAsync($"quizzes/{quiz}/live")).Expect(HttpStatusCode.NoContent);

        var ana = await ConnectAsync(_room.Ana);
        var carla = await ConnectAsync(_room.Carla);
        var olga = await ConnectAsync(_room.Olga);
        Assert.True((await ana.Hub.InvokeAsync<LiveStateModel>("JoinQuiz", quiz)).IsHost);
        Assert.Equal(LivePhase.Lobby, (await luis.Hub.InvokeAsync<LiveStateModel>("JoinQuiz", quiz)).Phase);
        await carla.Hub.InvokeAsync<LiveStateModel>("JoinQuiz", quiz);
        Assert.Null(await olga.Hub.InvokeAsync<LiveStateModel>("JoinQuiz", quiz));

        await luis.Hub.InvokeAsync("NextQuiz", quiz);
        Assert.DoesNotContain(luis.States, s => s.Phase == LivePhase.Question);

        await ana.Hub.InvokeAsync("NextQuiz", quiz);
        var asked = await luis.WaitAsync(LivePhase.Question, 1);
        Assert.Null(asked.Question.CorrectId);
        Assert.Null(asked.Question.Explanation);
        Assert.Null((await ana.WaitAsync(LivePhase.Question, 1)).Question.CorrectId);
        var right = asked.Question.Options.Single(o => o.Text == "4").Id;
        var wrong = asked.Question.Options.Single(o => o.Text == "3").Id;

        await luis.Hub.InvokeAsync("RevealQuiz", quiz);
        Assert.True(await luis.Hub.InvokeAsync<bool>("AnswerQuiz", quiz, asked.Question.Id, right));
        Assert.False(await luis.Hub.InvokeAsync<bool>("AnswerQuiz", quiz, asked.Question.Id, wrong));
        Assert.False(await olga.Hub.InvokeAsync<bool>("AnswerQuiz", quiz, asked.Question.Id, right));
        Assert.True(await carla.Hub.InvokeAsync<bool>("AnswerQuiz", quiz, asked.Question.Id, wrong));

        var shown = await luis.WaitAsync(LivePhase.Reveal, 1);
        Assert.Equal(right, shown.Question.CorrectId);
        Assert.InRange(shown.MyLastPoints!.Value, 500, 1000);
        Assert.Equal(1, shown.Me.Position);
        Assert.Equal(0, (await carla.WaitAsync(LivePhase.Reveal, 1)).MyLastPoints);

        await ana.Hub.InvokeAsync("NextQuiz", quiz);
        var second = await luis.WaitAsync(LivePhase.Question, 2);
        Assert.True(await luis.Hub.InvokeAsync<bool>("AnswerQuiz", quiz, second.Question.Id, second.Question.Options.Single(o => o.Text == "Verdadero").Id));
        await ana.Hub.InvokeAsync("RevealQuiz", quiz);
        await carla.WaitAsync(LivePhase.Reveal, 2);
        await ana.Hub.InvokeAsync("NextQuiz", quiz);

        var podium = await carla.WaitAsync(LivePhase.Finished, 2);
        Assert.Equal(_room.Luis.Id, podium.Players[0].Person.Id);
        Assert.Equal(2, podium.Me.Position);
        Assert.Empty(olga.States);
        _room.App.Query(db =>
        {
            var attempts = db.QuizAttempts.Where(a => a.QuizId == quiz).OrderByDescending(a => a.Correct).ToList();
            Assert.Equal([2, 0], attempts.Select(a => a.Correct));
            Assert.All(attempts, a => Assert.True(a.Live && a.FinishedAt != null));
            return true;
        });
    }

    [Fact]
    public async Task Messages_and_notices_arrive_at_once()
    {
        var phone = await Phone.OfAsync(_room.App, _room.Ana);
        var received = new ConcurrentQueue<string>();
        var luis = await ConnectAsync(_room.Luis);
        var carla = await ConnectAsync(_room.Carla);
        luis.Hub.On<System.Text.Json.JsonElement>("message", m => received.Enqueue(m.GetProperty("body").GetString()!));
        luis.Hub.On<System.Text.Json.JsonElement>("notify", n => received.Enqueue(n.GetProperty("message").GetString()!));
        carla.Hub.On<System.Text.Json.JsonElement>("message", _ => received.Enqueue("Lo vio Carla"));

        var chat = (await phone.PostAsync($"chats/with/{_room.Luis.Id}")).Expect(HttpStatusCode.OK).Json.GetProperty("id").GetInt64();
        (await phone.UploadAsync($"chats/{chat}/messages", null, null, ("Body", "Trae el cuaderno mañana"))).Expect(HttpStatusCode.OK);
        (await phone.UploadAsync($"classes/{_room.ClassId}/posts", null, null, ("Body", "Hay reunión"), ("Kind", "announcement"))).Expect(HttpStatusCode.OK);

        for (var i = 0; i < 100 && received.Count < 2; i++)
        {
            await Task.Delay(50);
        }

        Assert.Contains("Trae el cuaderno mañana", received);
        Assert.Contains("Ana Reyes publicó un aviso en Matemáticas", received);
        Assert.DoesNotContain("Lo vio Carla", received);
    }

    [Fact]
    public async Task Whoever_is_removed_from_a_class_finds_out_at_once()
    {
        var room = await _room.CreateClassAsync(_room.Ana, "Con cambios");
        var iris = await new Person(_room.App, "Iris", "Paz").RegisterAsync(code: _room.CodeOf(room));
        var member = _room.MemberId(room, iris);
        var changes = new ConcurrentQueue<string>();
        var seat = await ConnectAsync(iris);
        seat.Hub.On<System.Text.Json.JsonElement>("class", c => changes.Enqueue($"{c.GetProperty("id").GetInt64()} {c.GetProperty("isMember").GetBoolean()}"));

        (await _room.Ana.PostAsync($"/clases/{room}/personas/{member}/rol", ("rol", nameof(Tetas.Domain.Helpers.MemberType.Moderator)))).Expect(HttpStatusCode.Redirect);
        (await _room.Ana.PostAsync($"/clases/{room}/personas/{member}/quitar")).Expect(HttpStatusCode.Redirect);

        for (var i = 0; i < 100 && changes.Count < 2; i++)
        {
            await Task.Delay(50);
        }

        Assert.Equal([$"{room} True", $"{room} False"], changes);
    }

    [Fact]
    public async Task The_hub_accepts_the_key_in_the_address_only_when_it_is_valid()
    {
        var phone = await Phone.OfAsync(_room.App, _room.Luis);
        var nobody = new Phone(_room.App);

        (await nobody.PostAsync($"/hub/negotiate?negotiateVersion=1&access_token={phone.AccessToken}")).Expect(HttpStatusCode.OK);
        (await nobody.PostAsync("/hub/negotiate?negotiateVersion=1&access_token=falso")).Expect(HttpStatusCode.Unauthorized);
        (await nobody.GetAsync($"/api/v1/me?access_token={phone.AccessToken}")).Expect(HttpStatusCode.Unauthorized);
    }
}
