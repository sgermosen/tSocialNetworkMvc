using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Tetas.Tests.Support;

namespace Tetas.Tests;

public class AssignmentTests : IClassFixture<Classroom>
{
    private readonly Classroom _room;

    public AssignmentTests(Classroom room)
    {
        _room = room;
    }

    [Fact]
    public async Task From_handing_in_to_the_grade()
    {
        var id = await _room.AssignAsync("Problemas de fracciones", DateTime.Now.AddDays(2));
        Assert.Contains("Problemas de fracciones", (await _room.Luis.GetAsync("/")).Text);

        (await _room.Luis.PostAsync($"/tareas/{id}/entregar")).Expect(HttpStatusCode.BadRequest);
        (await _room.Luis.UploadAsync($"/tareas/{id}/entregar", "cuaderno.png", Samples.Picture(), ("Body", "Aquí está"))).ExpectRedirect($"/tareas/{id}");
        Assert.Contains("Problemas de fracciones", (await _room.Ana.GetAsync("/")).Text);

        var grading = $"/tareas/{id}/entregas/{_room.Luis.Id}";
        (await _room.Ana.PostAsync(grading, ("Score", "21"))).Expect(HttpStatusCode.BadRequest);
        (await _room.Ana.PostAsync(grading, ("Score", "-1"))).Expect(HttpStatusCode.BadRequest);
        (await _room.Ana.PostAsync(grading, ("Score", "17.5"), ("Feedback", "Buen trabajo"))).Expect(HttpStatusCode.Redirect);

        var mine = (await _room.Luis.GetAsync($"/tareas/{id}")).Text;
        Assert.Contains("17.5", mine);
        Assert.Contains("Buen trabajo", mine);
        (await _room.Luis.PostAsync($"/tareas/{id}/entregar", ("Body", "Otra versión"))).ExpectDenied();
        Assert.Contains("\"Luis Medina\",\"17.5\"", (await _room.Ana.GetAsync($"/clases/{_room.ClassId}/notas.csv")).Text);
    }

    [Fact]
    public async Task Work_is_only_seen_by_its_author_and_the_teacher()
    {
        var id = await _room.AssignAsync("Diario personal");
        (await _room.Luis.UploadAsync($"/tareas/{id}/entregar", "secreto.pdf", Samples.Pdf(), ("Body", "Texto secreto de Luis"))).Expect(HttpStatusCode.Redirect);
        var file = _room.App.Query(db => db.Attachments.Single(a => a.FileName == "secreto.pdf").Key);
        var grading = $"/tareas/{id}/entregas/{_room.Luis.Id}";

        foreach (var other in new[] { _room.Carla, _room.Olga, _room.Bruno })
        {
            Assert.DoesNotContain("Texto secreto", (await other.GetAsync($"/tareas/{id}")).Text);
            (await other.GetAsync(grading)).ExpectDenied();
            (await other.PostAsync(grading, ("Score", "0"))).ExpectDenied();
            (await other.GetAsync($"/archivos/{file}/secreto.pdf")).Expect(HttpStatusCode.NotFound);
        }

        (await _room.Luis.PostAsync(grading, ("Score", "20"))).ExpectDenied();
        Assert.Null(_room.App.Query(db => db.Submissions.Single(s => s.AssignmentId == id).Score));
        (await _room.Ana.GetAsync($"/archivos/{file}/secreto.pdf")).Expect(HttpStatusCode.OK);
        (await _room.Luis.GetAsync($"/archivos/{file}/secreto.pdf")).Expect(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Late_work_is_marked_or_refused()
    {
        var open = await _room.AssignAsync("Acepta tarde", DateTime.Now.AddDays(1));
        var closed = await _room.AssignAsync("No acepta tarde", DateTime.Now.AddDays(1), false);
        _room.App.Change(db =>
        {
            foreach (var item in db.Assignments.Where(a => a.Id == open || a.Id == closed))
            {
                item.DueAt = DateTime.UtcNow.AddHours(-1);
            }
        });

        (await _room.Carla.PostAsync($"/tareas/{open}/entregar", ("Body", "Perdón"))).Expect(HttpStatusCode.Redirect);
        (await _room.Carla.PostAsync($"/tareas/{closed}/entregar", ("Body", "Perdón"))).ExpectDenied();

        Assert.Contains("Entregada tarde", (await _room.Carla.GetAsync($"/tareas/{open}")).Text);
        Assert.False(_room.App.Query(db => db.Submissions.Any(s => s.AssignmentId == closed)));
    }

    [Fact]
    public async Task Returned_work_can_be_sent_again()
    {
        var id = await _room.AssignAsync("Con correcciones");
        var grading = $"/tareas/{id}/entregas/{_room.Carla.Id}";
        (await _room.Carla.PostAsync($"/tareas/{id}/entregar", ("Body", "Primera"))).Expect(HttpStatusCode.Redirect);

        (await _room.Ana.PostAsync(grading, ("Return", "true"), ("Feedback", "Falta el ejercicio 3"))).Expect(HttpStatusCode.Redirect);
        Assert.Contains("Falta el ejercicio 3", (await _room.Carla.GetAsync($"/tareas/{id}")).Text);
        (await _room.Carla.PostAsync($"/tareas/{id}/entregar", ("Body", "Segunda"))).Expect(HttpStatusCode.Redirect);

        Assert.Contains("Nueva versión", (await _room.Ana.GetAsync($"/tareas/{id}")).Text);
        var page = (await _room.Ana.GetAsync(grading)).Text;
        Assert.Contains("Antes de esta versión le escribiste", page);
        Assert.Matches(@"<textarea[^>]*name=""Feedback""[^>]*>\s*</textarea>", page);
        (await _room.Ana.PostAsync(grading, ("Score", "20"))).Expect(HttpStatusCode.Redirect);

        var saved = _room.App.Query(db => db.Submissions.Single(s => s.AssignmentId == id));
        Assert.Equal("Segunda", saved.Body);
        Assert.Equal(20, saved.Score);
        Assert.Null(saved.Feedback);
    }

    [Fact]
    public async Task A_comment_without_a_grade_waits_in_its_box()
    {
        var id = await _room.AssignAsync("Con comentario");
        var grading = $"/tareas/{id}/entregas/{_room.Carla.Id}";
        (await _room.Carla.PostAsync($"/tareas/{id}/entregar", ("Body", "Mi trabajo"))).Expect(HttpStatusCode.Redirect);

        (await _room.Ana.PostAsync(grading, ("Feedback", "Voy por la mitad"))).Expect(HttpStatusCode.Redirect);

        var page = (await _room.Ana.GetAsync(grading)).Text;
        Assert.DoesNotContain("Antes de esta versión", page);
        Assert.Matches(@"<textarea[^>]*name=""Feedback""[^>]*>Voy por la mitad</textarea>", page);
        Assert.Contains("Calificar", (await _room.Ana.GetAsync($"/tareas/{id}")).Text);
    }

    [Fact]
    public async Task Replacing_a_file_removes_the_old_one_from_the_disk()
    {
        var id = await _room.AssignAsync("Con foto nueva");
        await _room.Luis.UploadAsync($"/tareas/{id}/entregar", "vieja.png", Samples.Picture(), ("Body", ""));
        var old = _room.App.Query(db => db.Attachments.Single(a => a.Submission.AssignmentId == id).Key);
        await _room.Luis.UploadAsync($"/tareas/{id}/entregar", "nueva.png", Samples.Picture(), ("Body", ""));

        Assert.Equal("nueva.png", _room.App.Query(db => db.Attachments.Single(a => a.Submission.AssignmentId == id).FileName));
        Assert.False(File.Exists(Path.Combine(_room.App.FilesFolder, old)));
    }

    [Fact]
    public async Task An_archived_class_asks_for_nothing()
    {
        const string badge = "title=\"Por entregar\"";
        var room = await _room.CreateClassAsync(_room.Bruno, "Curso que termina");
        var student = await new Person(_room.App, "Sara", "Luna").RegisterAsync(code: _room.CodeOf(room));
        (await _room.Bruno.PostAsync($"/clases/{room}/tareas/nueva", ("Name", "Se quedó pendiente"), ("MaxScore", "10"))).Expect(HttpStatusCode.Redirect);
        Assert.Contains(badge, (await student.GetAsync($"/clases/{room}")).Text);

        (await _room.Bruno.PostAsync($"/clases/{room}/archivar", ("archivada", "true"))).Expect(HttpStatusCode.Redirect);

        Assert.DoesNotContain(badge, (await student.GetAsync($"/clases/{room}")).Text);
    }

    [Fact]
    public async Task Students_only_see_their_own_grades()
    {
        var id = await _room.AssignAsync("Notas privadas");
        await _room.Luis.PostAsync($"/tareas/{id}/entregar", ("Body", "Mi parte"));
        await _room.Ana.PostAsync($"/tareas/{id}/entregas/{_room.Luis.Id}", ("Score", "13.25"));

        Assert.Contains("13.25", (await _room.Luis.GetAsync($"/clases/{_room.ClassId}/notas")).Text);
        var other = (await _room.Carla.GetAsync($"/clases/{_room.ClassId}/notas")).Text;
        Assert.DoesNotContain("13.25", other);
        Assert.DoesNotContain("Luis Medina", other);
    }

    [Fact]
    public async Task Names_cannot_become_formulas_in_excel()
    {
        var room = await _room.CreateClassAsync(_room.Ana, "Hoja de cálculo");
        var eva = await new Person(_room.App, "=1+1", "Gómez").RegisterAsync(code: _room.CodeOf(room));
        await _room.Ana.PostAsync($"/clases/{room}/tareas/nueva", ("Name", "@SUM(A1)"), ("MaxScore", "10"));

        var csv = (await _room.Ana.GetAsync($"/clases/{room}/notas.csv")).Text;
        Assert.Contains("\"'=1+1 Gómez\"", csv);
        Assert.Contains("\"'@SUM(A1) (10)\"", csv);
        Assert.NotNull(eva);
    }

    [Fact]
    public async Task Whoever_has_not_handed_in_is_reminded_once()
    {
        var id = await _room.AssignAsync("Para mañana", DateTime.Now.AddDays(20));
        await _room.Luis.PostAsync($"/tareas/{id}/entregar", ("Body", "Lista"));
        var noon = new DateTime(2031, 5, 14, 16, 0, 0, DateTimeKind.Utc);
        _room.App.Change(db => db.Assignments.Single(a => a.Id == id).DueAt = noon.AddHours(5));

        await Reminders.RunOnceAsync(noon);
        await Reminders.RunOnceAsync(noon);

        Assert.Equal([_room.Carla.Email], RemindedOf(id));
    }

    [Fact]
    public async Task Nobody_is_reminded_in_the_middle_of_the_night()
    {
        var id = await _room.AssignAsync("Hasta medianoche", DateTime.Now.AddDays(20));
        var midnight = new DateTime(2031, 6, 11, 3, 59, 0, DateTimeKind.Utc);
        _room.App.Change(db => db.Assignments.Single(a => a.Id == id).DueAt = midnight);

        await Reminders.RunOnceAsync(midnight.AddHours(-23.5));
        await Reminders.RunOnceAsync(midnight.AddHours(-16));
        Assert.Empty(RemindedOf(id));

        await Reminders.RunOnceAsync(midnight.AddHours(-15.9));
        Assert.Equal(2, RemindedOf(id).Count);
    }

    private Web.Services.ReminderService Reminders =>
        _room.App.Services.GetServices<IHostedService>().OfType<Web.Services.ReminderService>().Single();

    private List<string?> RemindedOf(long id)
    {
        return _room.App.Query(db => db.Notifications
            .Where(n => n.TargetId == id && n.Kind == Domain.Helpers.NotificationKind.AssignmentDue)
            .Select(n => n.Recipient.Email).ToList());
    }
}
