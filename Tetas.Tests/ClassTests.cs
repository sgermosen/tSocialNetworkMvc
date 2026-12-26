using System.Net;
using Tetas.Domain.Entities;
using Tetas.Domain.Helpers;
using Tetas.Tests.Support;

namespace Tetas.Tests;

public class ClassTests : IClassFixture<Classroom>
{
    private readonly Classroom _room;

    public ClassTests(Classroom room)
    {
        _room = room;
    }

    [Fact]
    public async Task A_request_waits_until_the_teacher_accepts_it()
    {
        var room = await _room.CreateClassAsync(_room.Ana, "Con permiso", ("RequireApproval", "true"));
        var rosa = await new Person(_room.App, "Rosa", "Núñez").RegisterAsync();
        (await rosa.PostAsync($"/unirse/{_room.CodeOf(room)}")).ExpectRedirect("/");

        (await rosa.GetAsync($"/clases/{room}")).Expect(HttpStatusCode.NotFound);
        Assert.Contains("Con permiso", (await rosa.GetAsync("/")).Text);
        Assert.Contains("Rosa Núñez quiere entrar a Con permiso", (await _room.Ana.GetAsync("/avisos")).Text);
        Assert.Contains("Rosa Núñez", (await _room.Ana.GetAsync($"/clases/{room}/personas")).Text);

        (await _room.Ana.PostAsync($"/clases/{room}/personas/{_room.MemberId(room, rosa)}/aprobar")).Expect(HttpStatusCode.Redirect);

        (await rosa.GetAsync($"/clases/{room}")).Expect(HttpStatusCode.OK);
        Assert.Contains("Te aceptaron en Con permiso", (await rosa.GetAsync("/avisos")).Text);
    }

    [Fact]
    public async Task A_banned_person_cannot_come_back()
    {
        var room = await _room.CreateClassAsync(_room.Ana, "Con reglas");
        var raul = await new Person(_room.App, "Raúl", "Vega").RegisterAsync(code: _room.CodeOf(room));
        (await _room.Ana.PostAsync($"/clases/{room}/personas/{_room.MemberId(room, raul)}/bloquear")).Expect(HttpStatusCode.Redirect);

        (await raul.GetAsync($"/clases/{room}")).Expect(HttpStatusCode.NotFound);
        await raul.PostAsync($"/clases/{room}/salir");
        await raul.PostAsync($"/unirse/{_room.CodeOf(room)}");
        (await raul.GetAsync($"/clases/{room}")).Expect(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task An_old_code_stops_working()
    {
        var room = await _room.CreateClassAsync(_room.Ana, "Con código nuevo");
        var old = _room.CodeOf(room);
        (await _room.Ana.PostAsync($"/clases/{room}/codigo")).Expect(HttpStatusCode.Redirect);

        Assert.NotEqual(old, _room.CodeOf(room));
        (await _room.Olga.PostAsync($"/unirse/{old}")).ExpectRedirect("/unirse");
        (await _room.Olga.GetAsync($"/clases/{room}")).Expect(HttpStatusCode.NotFound);

        (await _room.Ana.PostAsync($"/clases/{room}/ajustes", ("Name", "Cerrada"), ("Color", "azul"), ("CodeEnabled", "false")))
            .Expect(HttpStatusCode.Redirect);
        (await _room.Olga.PostAsync($"/unirse/{_room.CodeOf(room)}")).ExpectRedirect("/");
        (await _room.Olga.GetAsync($"/clases/{room}")).Expect(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Each_role_can_do_its_part()
    {
        var room = await _room.CreateClassAsync(_room.Ana, "Con ayuda");
        var code = _room.CodeOf(room);
        var helper = await new Person(_room.App, "Hilda", "Mora").RegisterAsync(code: code);
        var listener = await new Person(_room.App, "Omar", "Lora").RegisterAsync(code: code);
        var student = await new Person(_room.App, "Nora", "Gil").RegisterAsync(code: code);
        (await _room.Ana.PostAsync($"/clases/{room}/personas/{_room.MemberId(room, helper)}/rol", ("rol", "Moderator"))).Expect(HttpStatusCode.Redirect);
        (await _room.Ana.PostAsync($"/clases/{room}/personas/{_room.MemberId(room, listener)}/rol", ("rol", "Consultant"))).Expect(HttpStatusCode.Redirect);

        (await helper.PostAsync($"/clases/{room}/tareas/nueva", ("Name", "De la asistente"), ("MaxScore", "10"))).ExpectRedirect("/tareas/");
        await helper.PostAsync($"/clases/{room}/personas/{_room.MemberId(room, student)}/rol", ("rol", "Moderator"));
        await helper.PostAsync($"/clases/{room}/personas/{_room.MemberId(room, _room.Ana)}/quitar");
        (await helper.PostAsync($"/clases/{room}/archivar", ("archivada", "true"))).ExpectDenied();

        (await listener.GetAsync($"/clases/{room}")).Expect(HttpStatusCode.OK);
        (await listener.PostAsync($"/clases/{room}/publicaciones", ("Body", "Solo escucho"))).ExpectDenied();

        _room.App.Query(db =>
        {
            Assert.Equal(MemberType.Publisher, db.GroupMembers.Single(m => m.GroupId == room && m.User.Name == "Nora").MemberType);
            Assert.True(db.GroupMembers.Single(m => m.GroupId == room && m.User.Name == "Ana").State);
            Assert.False(db.Groups.Single(g => g.Id == room).Archived);
            return true;
        });
    }

    [Fact]
    public async Task An_archived_class_can_be_read_but_not_changed()
    {
        var room = await _room.CreateClassAsync(_room.Ana, "Del año pasado");
        var student = await new Person(_room.App, "Tomás", "Rey").RegisterAsync(code: _room.CodeOf(room));
        (await _room.Ana.PostAsync($"/clases/{room}/publicaciones", ("Body", "Último aviso"), ("Kind", "Announcement"))).Expect(HttpStatusCode.Redirect);
        var post = _room.App.Query(db => db.Posts.Single(p => p.GroupId == room).Id);
        (await _room.Ana.PostAsync($"/clases/{room}/archivar", ("archivada", "true"))).Expect(HttpStatusCode.Redirect);

        Assert.Contains("Último aviso", (await student.GetAsync($"/clases/{room}")).Text);
        foreach (var person in new[] { _room.Ana, student })
        {
            (await person.PostAsync($"/clases/{room}/publicaciones", ("Body", "Tarde"))).ExpectDenied();
            (await person.PostAsync($"/publicaciones/{post}/comentarios", ("Body", "Tarde"))).ExpectDenied();
        }

        (await _room.Ana.PostAsync($"/clases/{room}/tareas/nueva", ("Name", "Tarde"), ("MaxScore", "10"))).ExpectDenied();
        (await _room.Ana.PostAsync($"/clases/{room}/archivar", ("archivada", "false"))).Expect(HttpStatusCode.Redirect);
        (await student.PostAsync($"/publicaciones/{post}/comentarios", ("Body", "A tiempo"))).Expect(HttpStatusCode.Redirect);
    }

    [Fact]
    public async Task The_teacher_knows_who_has_read_an_announcement()
    {
        var post = await _room.PublishAsync(_room.Ana, "Mañana no hay clase", "Announcement");
        Assert.DoesNotContain("Luis Medina", Readers((await _room.Ana.GetAsync($"/publicaciones/{post}/vistos")).Text));

        await _room.Luis.GetAsync($"/clases/{_room.ClassId}");

        var readers = Readers((await _room.Ana.GetAsync($"/publicaciones/{post}/vistos")).Text);
        Assert.Contains("Luis Medina", readers);
        Assert.DoesNotContain("Carla Pérez", readers);
    }

    [Fact]
    public async Task The_list_of_readers_is_a_window_or_a_whole_page()
    {
        var post = await _room.PublishAsync(_room.Ana, "Traigan regla y compás", "Announcement");
        var request = new HttpRequestMessage(HttpMethod.Get, $"/publicaciones/{post}/vistos");
        request.Headers.Add("X-Requested-With", "fetch");

        var window = (await _room.Ana.SendAsync(request)).Expect(HttpStatusCode.OK);
        var page = (await _room.Ana.GetAsync($"/publicaciones/{post}/vistos")).Expect(HttpStatusCode.OK);

        Assert.Empty(window.Main);
        Assert.Contains(window.Text.Trim(), page.Main);
        Assert.Contains($"href=\"/publicaciones/{post}\"", page.Main);
    }

    private static string Readers(string text)
    {
        var start = text.IndexOf("Ya la vieron", StringComparison.Ordinal);
        return start < 0 ? "" : text[start..];
    }

    [Fact]
    public async Task Everyone_in_the_class_hears_about_an_announcement()
    {
        await _room.PublishAsync(_room.Ana, "Traigan calculadora", "Announcement");

        Assert.Contains("Ana Reyes", (await _room.Luis.GetAsync("/avisos")).Text);
        var carla = _room.Carla.Id;
        var olga = _room.Olga.Id;
        _room.App.Query(db =>
        {
            var post = db.Posts.Single(p => p.Body == "Traigan calculadora");
            Assert.Equal(1, db.Notifications.Count(n => n.RecipientId == carla && n.Kind == NotificationKind.Post && n.TargetId == post.Id));
            Assert.False(db.Notifications.Any(n => n.RecipientId == olga));
            return true;
        });
    }

    [Fact]
    public async Task Students_only_post_when_the_teacher_allows_it()
    {
        var room = await _room.CreateClassAsync(_room.Ana, "Solo avisos", ("StudentsCanPost", "false"));
        var student = await new Person(_room.App, "Iván", "Paz").RegisterAsync(code: _room.CodeOf(room));

        (await student.PostAsync($"/clases/{room}/publicaciones", ("Body", "¿Puedo?"))).ExpectDenied();
        (await _room.Ana.PostAsync($"/clases/{room}/publicaciones", ("Body", "Yo sí"))).Expect(HttpStatusCode.Redirect);
    }
}
