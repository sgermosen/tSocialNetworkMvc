using Microsoft.Extensions.DependencyInjection;
using System.Net;
using Tetas.Domain.Helpers;
using Tetas.Tests.Support;
using Tetas.Web.Config;
using Tetas.Web.Helpers;

namespace Tetas.Tests;

public class ModerationTests : IClassFixture<Classroom>
{
    private readonly Classroom _room;

    public ModerationTests(Classroom room)
    {
        _room = room;
    }

    private async Task<Person> NewAdminAsync()
    {
        var person = await new Person(_room.App, "Mario", "Admin").RegisterAsync();
        using (var scope = _room.App.Services.CreateScope())
        {
            var helper = scope.ServiceProvider.GetRequiredService<IUserHelper>();
            await helper.CheckRoleAsync(ConsoleTasks.AdminRole);
            await helper.AddUserToRoleAsync(await helper.GetUserByEmailAsync(person.Email), ConsoleTasks.AdminRole);
        }

        var admin = person.OnAnotherDevice();
        (await admin.LoginAsync()).ExpectRedirect("/");
        return admin;
    }

    private long ReportOf(long targetId, ReportTarget target)
    {
        return _room.App.Query(db => db.Reports.Single(r => r.TargetId == targetId.ToString() && r.Target == target).Id);
    }

    [Fact]
    public async Task Only_administrators_see_the_reports()
    {
        foreach (var person in new[] { _room.Ana, _room.Luis, _room.Olga })
        {
            (await person.GetAsync("/admin")).ExpectDeniedOrSent();
            (await person.PostAsync("/admin/denuncias/1", ("decision", "Dismissed"))).ExpectDeniedOrSent();
        }

        (await (await NewAdminAsync()).GetAsync("/admin")).Expect(HttpStatusCode.OK);
    }

    [Fact]
    public async Task A_reported_post_can_be_seen_and_removed()
    {
        (await _room.Luis.UploadAsync($"/clases/{_room.ClassId}/publicaciones", "burla.png", Samples.Picture(), ("Body", "Miren esta foto"))).Expect(HttpStatusCode.Redirect);
        var file = _room.App.Query(db => db.Attachments.Single(a => a.FileName == "burla.png"));
        var url = $"/archivos/{file.Key}/burla.png";
        var admin = await NewAdminAsync();
        (await admin.GetAsync(url)).Expect(HttpStatusCode.NotFound);

        (await _room.Carla.PostAsync("/denunciar", ("Target", "Post"), ("TargetId", $"{file.PostId}"), ("Reason", "Se burla de mí"))).Expect(HttpStatusCode.Redirect);

        var page = (await admin.GetAsync("/admin")).Text;
        Assert.Contains("Se burla de mí", page);
        Assert.Contains(url, page);
        (await admin.GetAsync(url)).Expect(HttpStatusCode.OK);

        var report = ReportOf(file.PostId!.Value, ReportTarget.Post);
        (await admin.PostAsync($"/admin/denuncias/{report}", ("decision", "ContentRemoved"))).ExpectRedirect("/admin");
        (await _room.Luis.GetAsync($"/publicaciones/{file.PostId}")).Expect(HttpStatusCode.NotFound);
        (await admin.GetAsync(url)).Expect(HttpStatusCode.NotFound);
        (await admin.PostAsync($"/admin/denuncias/{report}", ("decision", "Dismissed"))).Expect(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Administrators_know_when_something_is_reported()
    {
        var admin = await NewAdminAsync();
        var post = await _room.PublishAsync(_room.Luis, "Esto molesta a Carla");
        (string, string?)[] report = [("Target", "Post"), ("TargetId", $"{post}"), ("Reason", "Me molesta")];

        (await _room.Carla.PostAsync("/denunciar", report)).Expect(HttpStatusCode.Redirect);

        Assert.Contains("Denunciaron una publicación de Luis Medina", (await admin.GetAsync("/avisos")).Text);
        Assert.DoesNotContain("Denunciaron", (await _room.Ana.GetAsync("/avisos")).Text);
        Assert.DoesNotContain("Carla", _room.App.Query(db => db.Notifications.First(n => n.Kind == NotificationKind.Report).Message));

        await admin.GetAsync("/admin");
        var id = admin.Id;
        Assert.True(_room.App.Query(db => db.Notifications.Single(n => n.RecipientId == id).IsRead));
        (await _room.Carla.PostAsync("/denunciar", report)).Expect(HttpStatusCode.Redirect);
        Assert.Equal(1, _room.App.Query(db => db.Reports.Count(r => r.TargetId == post.ToString() && r.Target == ReportTarget.Post)));
    }

    [Fact]
    public async Task Insults_are_not_published()
    {
        var comment = await _room.PublishAsync(_room.Ana, "¿Quién trae el cono y la esfera?");

        var page = await _room.Luis.PostAsync($"/clases/{_room.ClassId}/publicaciones", ("Body", "Qué PÚTA tarea"));
        Assert.Contains(WordFilter.Message, page.Expect(HttpStatusCode.BadRequest).Text);
        Assert.False(_room.App.Query(db => db.Posts.Any(p => p.Body.Contains("PÚTA"))));

        var phone = await Phone.OfAsync(_room.App, _room.Luis);
        Assert.Equal(WordFilter.Message, (await phone.PostAsync($"posts/{comment}/comments", new { body = "Mierda" })).Expect(HttpStatusCode.BadRequest).Message);

        (await _room.Luis.PostAsync("/cuenta", ("Name", "Luis"), ("Lastname", "Medina"), ("Kind", "Student"), ("Bio", "Coño, soy yo"))).Expect(HttpStatusCode.OK);
        Assert.Contains(WordFilter.Message, (await new Person(_room.App, "Puto", "Amo").TryRegisterAsync()).Expect(HttpStatusCode.OK).Text);
    }

    [Fact]
    public async Task Suspending_closes_every_session()
    {
        var troll = await new Person(_room.App, "Tito", "Troll").RegisterAsync(code: _room.Code);
        var post = await _room.PublishAsync(troll, "Contenido que rompe las reglas");
        (await _room.Carla.PostAsync("/denunciar", ("Target", "Post"), ("TargetId", $"{post}"), ("Reason", "Rompe las reglas"))).Expect(HttpStatusCode.Redirect);
        var admin = await NewAdminAsync();

        (await admin.PostAsync($"/admin/denuncias/{ReportOf(post, ReportTarget.Post)}", ("decision", "UserSuspended"))).ExpectRedirect("/admin");

        var again = await troll.OnAnotherDevice().LoginAsync();
        Assert.Contains("suspendida", again.Expect(HttpStatusCode.OK).Text);
        Assert.DoesNotContain("suspendida", (await troll.OnAnotherDevice().LoginAsync("Equivocada#1")).Text);
        (await _room.Carla.GetAsync($"/publicaciones/{post}")).Expect(HttpStatusCode.NotFound);

        await troll.OnAnotherDevice().PostAsync("/olvide-mi-clave", ("Email", troll.Email));
        Assert.True(_room.App.Query(db => db.Users.Single(u => u.Email == troll.Email).LockoutEnd) > DateTimeOffset.UtcNow.AddYears(10));
    }

    [Fact]
    public async Task People_only_report_what_they_can_see()
    {
        var post = await _room.PublishAsync(_room.Luis, "Solo para la clase de Ana");

        (await _room.Olga.PostAsync("/denunciar", ("Target", "Post"), ("TargetId", $"{post}"), ("Reason", "No debería verlo"))).Expect(HttpStatusCode.NotFound);
        (await _room.Luis.PostAsync("/denunciar", ("Target", "Post"), ("TargetId", $"{post}"), ("Reason", "Es mío"))).Expect(HttpStatusCode.NotFound);
        (await _room.Carla.PostAsync("/denunciar", ("Target", "Post"), ("TargetId", $"{post}"), ("Reason", ""))).Expect(HttpStatusCode.OK);

        Assert.False(_room.App.Query(db => db.Reports.Any(r => r.TargetId == post.ToString())));
    }

    [Fact]
    public async Task Another_administrator_cannot_be_suspended()
    {
        var first = await NewAdminAsync();
        var second = await NewAdminAsync();
        await second.PostAsync("/comunidad", ("Body", "Hola desde administración"));
        var post = _room.App.Query(db => db.Posts.Single(p => p.Body == "Hola desde administración").Id);
        (await _room.Luis.PostAsync("/denunciar", ("Target", "Post"), ("TargetId", $"{post}"), ("Reason", "Por probar"))).Expect(HttpStatusCode.Redirect);

        await first.PostAsync($"/admin/denuncias/{ReportOf(post, ReportTarget.Post)}", ("decision", "UserSuspended"));

        (await second.OnAnotherDevice().LoginAsync()).ExpectRedirect("/");
    }

    [Fact]
    public async Task Blocking_hides_the_community_posts_of_that_person()
    {
        var pesado = await new Person(_room.App, "Pascual", "Peso").RegisterAsync(code: _room.Code);
        await pesado.PostAsync("/comunidad", ("Body", "Compren mi producto"));
        var post = _room.App.Query(db => db.Posts.Single(p => p.Body == "Compren mi producto").Id);
        Assert.Contains("Compren mi producto", (await _room.Luis.GetAsync("/comunidad")).Text);

        (await _room.Luis.PostAsync($"/personas/{pesado.Id}/bloquear")).Expect(HttpStatusCode.Redirect);

        Assert.DoesNotContain("Compren mi producto", (await _room.Luis.GetAsync("/comunidad")).Text);
        Assert.Contains("Compren mi producto", (await _room.Carla.GetAsync("/comunidad")).Text);
        (await pesado.GetAsync($"/publicaciones/{post}")).Expect(HttpStatusCode.OK);
        await _room.Luis.PostAsync("/comunidad", ("Body", "Esto no lo ve Pascual"));
        Assert.DoesNotContain("Esto no lo ve Pascual", (await pesado.GetAsync("/comunidad")).Text);
    }

    [Fact]
    public async Task Notifications_are_read_in_pages_and_only_by_their_owner()
    {
        var lector = await new Person(_room.App, "Lidia", "Lectora").RegisterAsync(code: _room.Code);
        var id = lector.Id;
        _room.App.Change(db => db.Notifications.AddRange(Enumerable.Range(1, 35).Select(i => new Domain.Entities.Notification
        {
            RecipientId = id, Kind = NotificationKind.Post, Message = $"Novedad número {i};", Url = "/clases", CreatedAt = DateTime.UtcNow
        })));

        var first = (await lector.GetAsync("/avisos")).Text;
        Assert.Contains("Novedad número 35;", first);
        Assert.DoesNotContain("Novedad número 5;", first);
        var before = _room.App.Query(db => db.Notifications.Single(n => n.RecipientId == id && n.Message == "Novedad número 6;").Id);
        Assert.Contains("Novedad número 5;", (await lector.GetAsync($"/avisos?antes={before}")).Text);

        await _room.Luis.GetAsync($"/avisos/{before}?a=/clases");
        Assert.Contains("\"notifications\":35", (await lector.GetAsync("/contadores")).Html);
        await lector.GetAsync($"/avisos/{before}?a=/clases");
        Assert.Contains("\"notifications\":34", (await lector.GetAsync("/contadores")).Html);
        await lector.PostAsync("/avisos/leer");
        Assert.Contains("\"notifications\":0", (await lector.GetAsync("/contadores")).Html);
    }
}
