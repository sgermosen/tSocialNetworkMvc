using System.Net;

namespace Tetas.Tests.Support;

public class Classroom : IAsyncLifetime
{
    public TetasApp App { get; } = new();

    public Person Ana { get; private set; } = null!;

    public Person Bruno { get; private set; } = null!;

    public Person Luis { get; private set; } = null!;

    public Person Carla { get; private set; } = null!;

    public Person Olga { get; private set; } = null!;

    public long ClassId { get; private set; }

    public long OtherClassId { get; private set; }

    public string Code { get; private set; } = "";

    public async Task InitializeAsync()
    {
        Ana = await new Person(App, "Ana", "Reyes").RegisterAsync("Teacher");
        Bruno = await new Person(App, "Bruno", "Soto").RegisterAsync("Teacher");
        ClassId = await CreateClassAsync(Ana, "Matemáticas");
        OtherClassId = await CreateClassAsync(Bruno, "Historia");
        Code = CodeOf(ClassId);
        Luis = await new Person(App, "Luis", "Medina").RegisterAsync(code: Code);
        Carla = await new Person(App, "Carla", "Pérez").RegisterAsync(code: Code);
        Olga = await new Person(App, "Olga", "Nieves").RegisterAsync();
    }

    public Task DisposeAsync()
    {
        App.Dispose();
        return Task.CompletedTask;
    }

    public string CodeOf(long classId)
    {
        return App.Query(db => db.Groups.Single(g => g.Id == classId).Code);
    }

    public long MemberId(long classId, Person person)
    {
        var userId = person.Id;
        return App.Query(db => db.GroupMembers.Single(m => m.GroupId == classId && m.UserId == userId).Id);
    }

    public async Task<long> CreateClassAsync(Person teacher, string name, params (string Name, string? Value)[] options)
    {
        var fields = new List<(string, string?)> { ("Name", name), ("Color", "azul"), ("CodeEnabled", "true"), ("StudentsCanPost", "true") };
        fields.RemoveAll(f => options.Any(o => o.Name == f.Item1));
        return (await teacher.PostAsync("/clases/nueva", fields.Concat(options).ToArray())).ExpectRedirect("/clases/").Id;
    }

    public async Task<long> PublishAsync(Person author, string body, string kind = "General")
    {
        (await author.PostAsync($"/clases/{ClassId}/publicaciones", ("Body", body), ("Kind", kind))).Expect(HttpStatusCode.Redirect);
        return App.Query(db => db.Posts.Single(p => p.Body == body).Id);
    }

    public async Task<long> AssignAsync(string title, DateTime? due = null, bool allowLate = true)
    {
        return (await Ana.PostAsync($"/clases/{ClassId}/tareas/nueva", ("Name", title), ("Instructions", "Haz los ejercicios."),
            ("DueAt", due?.ToString("yyyy-MM-ddTHH:mm")), ("MaxScore", "20"), ("AllowLate", allowLate ? "true" : "false")))
            .ExpectRedirect("/tareas/").Id;
    }

    public async Task<long> CreateQuizAsync(string title, bool published = true, int attempts = 1)
    {
        return (await Ana.PostAsync($"/clases/{ClassId}/quizzes/nuevo", ("Name", title), ("Published", published ? "true" : "false"),
            ("MaxAttempts", attempts.ToString()), ("SecondsPerQuestion", "20"), ("ShuffleQuestions", "false"),
            ("Questions[0].Text", "¿Cuánto es 2 + 2?"), ("Questions[0].Explanation", "Dos y dos son cuatro."),
            ("Questions[0].Options[0].Text", "3"), ("Questions[0].Options[0].IsCorrect", "false"),
            ("Questions[0].Options[1].Text", "4"), ("Questions[0].Options[1].IsCorrect", "true"),
            ("Questions[1].Text", "La Tierra gira alrededor del Sol."),
            ("Questions[1].Options[0].Text", "Verdadero"), ("Questions[1].Options[0].IsCorrect", "true"),
            ("Questions[1].Options[1].Text", "Falso"), ("Questions[1].Options[1].IsCorrect", "false")))
            .ExpectRedirect("/quizzes/").Id;
    }
}
