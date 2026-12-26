using System.Net;
using System.Text.RegularExpressions;
using Tetas.Tests.Support;

namespace Tetas.Tests;

public class QuizTests : IClassFixture<Classroom>
{
    private readonly Classroom _room;

    public QuizTests(Classroom room)
    {
        _room = room;
    }

    private List<(long Question, long Correct, long Wrong)> Answers(long quizId)
    {
        return _room.App.Query(db => db.QuizQuestions.Where(q => q.QuizId == quizId).OrderBy(q => q.Order).ToList()
            .Select(q => (q.Id, db.QuizOptions.First(o => o.QuestionId == q.Id && o.IsCorrect).Id,
                db.QuizOptions.First(o => o.QuestionId == q.Id && !o.IsCorrect).Id)).ToList());
    }

    private static async Task<long> StartAsync(Person person, long quizId)
    {
        return (await person.PostAsync($"/quizzes/{quizId}/empezar")).ExpectRedirect("/intentos/").Id;
    }

    [Fact]
    public async Task A_quiz_is_graded_on_the_server()
    {
        var quiz = await _room.CreateQuizAsync("Sumas");
        var answers = Answers(quiz);
        var attempt = await StartAsync(_room.Luis, quiz);

        (await _room.Luis.PostAsync($"/intentos/{attempt}/responder", ("pregunta", $"{answers[0].Question}"), ("opcion", $"{answers[0].Wrong}"))).Expect(HttpStatusCode.NoContent);
        (await _room.Luis.PostAsync($"/intentos/{attempt}/responder", ("pregunta", $"{answers[0].Question}"), ("opcion", $"{answers[0].Correct}"))).Expect(HttpStatusCode.NoContent);
        (await _room.Luis.PostAsync($"/intentos/{attempt}/responder", ("pregunta", $"{answers[1].Question}"), ("opcion", $"{answers[1].Wrong}"))).Expect(HttpStatusCode.NoContent);
        (await _room.Luis.PostAsync($"/intentos/{attempt}/responder", ("pregunta", $"{answers[1].Question}"), ("opcion", $"{answers[0].Correct}"))).Expect(HttpStatusCode.BadRequest);
        (await _room.Luis.PostAsync($"/intentos/{attempt}/terminar")).ExpectRedirect($"/intentos/{attempt}");
        (await _room.Luis.PostAsync($"/intentos/{attempt}/responder", ("pregunta", $"{answers[1].Question}"), ("opcion", $"{answers[1].Correct}"))).Expect(HttpStatusCode.BadRequest);

        var saved = _room.App.Query(db => db.QuizAttempts.Single(a => a.Id == attempt));
        Assert.Equal(1, saved.Correct);
        Assert.Equal(2, saved.Total);
        Assert.Contains("Dos y dos son cuatro.", (await _room.Luis.GetAsync($"/intentos/{attempt}")).Text);
    }

    [Fact]
    public async Task The_answers_are_not_in_the_page_while_answering()
    {
        var quiz = await _room.CreateQuizAsync("Sin pistas");
        var attempt = await StartAsync(_room.Carla, quiz);

        foreach (var path in new[] { $"/quizzes/{quiz}", $"/intentos/{attempt}" })
        {
            var html = (await _room.Carla.GetAsync(path)).Expect(HttpStatusCode.OK).Html;
            Assert.DoesNotContain("Dos y dos son cuatro", WebUtility.HtmlDecode(html));
            Assert.DoesNotMatch(new Regex("correct", RegexOptions.IgnoreCase), html);
        }

        (await _room.Carla.GetAsync($"/quizzes/{quiz}/editar")).ExpectDenied();
        (await _room.Carla.PostAsync($"/quizzes/{quiz}/eliminar")).ExpectDenied();
        (await _room.Carla.PostAsync($"/quizzes/{quiz}/publicar", ("publicado", "false"))).ExpectDenied();
        (await _room.Carla.PostAsync($"/quizzes/{quiz}/en-vivo")).ExpectDenied();
    }

    [Fact]
    public async Task Attempts_are_private_and_limited()
    {
        var quiz = await _room.CreateQuizAsync("Un solo intento");
        var attempt = await StartAsync(_room.Luis, quiz);
        var question = Answers(quiz)[0];

        foreach (var other in new[] { _room.Carla, _room.Olga, _room.Bruno, _room.Ana })
        {
            (await other.GetAsync($"/intentos/{attempt}")).Expect(HttpStatusCode.NotFound);
            (await other.PostAsync($"/intentos/{attempt}/responder", ("pregunta", $"{question.Question}"), ("opcion", $"{question.Wrong}"))).Expect(HttpStatusCode.NotFound);
            (await other.PostAsync($"/intentos/{attempt}/terminar")).Expect(HttpStatusCode.NotFound);
        }

        Assert.Equal(attempt, await StartAsync(_room.Luis, quiz));
        (await _room.Luis.PostAsync($"/intentos/{attempt}/terminar")).Expect(HttpStatusCode.Redirect);
        (await _room.Luis.PostAsync($"/quizzes/{quiz}/empezar")).ExpectRedirect($"/quizzes/{quiz}");

        (await _room.Ana.GetAsync($"/intentos/{attempt}")).Expect(HttpStatusCode.OK);
        (await _room.Carla.GetAsync($"/intentos/{attempt}")).Expect(HttpStatusCode.NotFound);
        (await _room.Olga.PostAsync($"/quizzes/{quiz}/empezar")).Expect(HttpStatusCode.NotFound);
        (await _room.Ana.PostAsync($"/quizzes/{quiz}/empezar")).ExpectRedirect($"/quizzes/{quiz}");
    }

    [Fact]
    public async Task Drafts_are_only_seen_by_the_teacher()
    {
        var quiz = await _room.CreateQuizAsync("Todavía en borrador", false);

        (await _room.Luis.GetAsync($"/quizzes/{quiz}")).Expect(HttpStatusCode.NotFound);
        (await _room.Luis.PostAsync($"/quizzes/{quiz}/empezar")).Expect(HttpStatusCode.NotFound);
        Assert.DoesNotContain("Todavía en borrador", (await _room.Luis.GetAsync($"/clases/{_room.ClassId}/quizzes")).Text);
        Assert.Contains("Todavía en borrador", (await _room.Ana.GetAsync($"/clases/{_room.ClassId}/quizzes")).Text);

        (await _room.Ana.PostAsync($"/quizzes/{quiz}/publicar", ("publicado", "true"))).Expect(HttpStatusCode.Redirect);
        (await _room.Luis.GetAsync($"/quizzes/{quiz}")).Expect(HttpStatusCode.OK);
        (await _room.Ana.PostAsync($"/quizzes/{quiz}/publicar", ("publicado", "false"))).Expect(HttpStatusCode.Redirect);
        (await _room.Luis.GetAsync($"/quizzes/{quiz}")).Expect(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Questions_do_not_change_after_the_first_answer()
    {
        var quiz = await _room.CreateQuizAsync("Con respuestas");
        var before = Answers(quiz);
        await StartAsync(_room.Luis, quiz);

        (await _room.Ana.PostAsync($"/quizzes/{quiz}/editar", ("Name", "Con respuestas y otro nombre"), ("Published", "true"), ("MaxAttempts", "2"),
            ("SecondsPerQuestion", "20"), ("Questions[0].Text", "Pregunta cambiada"), ("Questions[0].Options[0].Text", "Sí"),
            ("Questions[0].Options[0].IsCorrect", "true"), ("Questions[0].Options[1].Text", "No"), ("Questions[0].Options[1].IsCorrect", "false")))
            .Expect(HttpStatusCode.Redirect);

        Assert.Equal(before, Answers(quiz));
        Assert.Contains("Con respuestas y otro nombre", (await _room.Luis.GetAsync($"/quizzes/{quiz}")).Text);
    }

    [Fact]
    public async Task A_quiz_needs_a_right_answer_for_each_question()
    {
        var page = await _room.Ana.PostAsync($"/clases/{_room.ClassId}/quizzes/nuevo", ("Name", "Sin respuesta"), ("MaxAttempts", "1"),
            ("SecondsPerQuestion", "20"), ("Questions[0].Text", "¿Y ahora?"), ("Questions[0].Options[0].Text", "Sí"),
            ("Questions[0].Options[0].IsCorrect", "false"), ("Questions[0].Options[1].Text", "No"), ("Questions[0].Options[1].IsCorrect", "false"));

        page.Expect(HttpStatusCode.BadRequest);
        Assert.False(_room.App.Query(db => db.Quizzes.Any(q => q.Name == "Sin respuesta")));
    }
}
