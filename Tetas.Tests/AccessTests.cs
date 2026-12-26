using System.Net;
using Tetas.Domain.Entities;
using Tetas.Domain.Helpers;
using Tetas.Tests.Support;

namespace Tetas.Tests;

public class AccessTests : IClassFixture<Classroom>
{
    private readonly Classroom _room;

    public AccessTests(Classroom room)
    {
        _room = room;
    }

    [Theory]
    [InlineData("")]
    [InlineData("/publicaciones?antes=99999")]
    [InlineData("/tareas")]
    [InlineData("/quizzes")]
    [InlineData("/personas")]
    [InlineData("/notas")]
    [InlineData("/notas.csv")]
    [InlineData("/ajustes")]
    [InlineData("/invitar")]
    [InlineData("/qr.svg")]
    [InlineData("/tareas/nueva")]
    [InlineData("/quizzes/nuevo")]
    public async Task People_outside_the_class_get_nothing(string path)
    {
        var url = $"/clases/{_room.ClassId}{path}";

        (await _room.Olga.GetAsync(url)).Expect(HttpStatusCode.NotFound);
        (await _room.Bruno.GetAsync(url)).Expect(HttpStatusCode.NotFound);
        (await new Person(_room.App, "Nadie", "Visita").GetAsync(url)).ExpectRedirect("http://localhost/entrar");
    }

    [Theory]
    [InlineData("/notas.csv")]
    [InlineData("/ajustes")]
    [InlineData("/invitar")]
    [InlineData("/qr.svg")]
    [InlineData("/tareas/nueva")]
    [InlineData("/quizzes/nuevo")]
    public async Task Students_cannot_open_the_screens_of_the_teacher(string path)
    {
        (await _room.Luis.GetAsync($"/clases/{_room.ClassId}{path}")).ExpectDenied();
        (await _room.Ana.GetAsync($"/clases/{_room.ClassId}{path}")).Expect(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Students_cannot_run_the_class()
    {
        var url = $"/clases/{_room.ClassId}";
        var carla = _room.MemberId(_room.ClassId, _room.Carla);

        (await _room.Luis.PostAsync($"{url}/ajustes", ("Name", "Tomada"), ("Color", "rojo"))).ExpectDenied();
        (await _room.Luis.PostAsync($"{url}/archivar", ("archivada", "true"))).ExpectDenied();
        (await _room.Luis.PostAsync($"{url}/codigo")).ExpectDenied();
        (await _room.Luis.PostAsync($"{url}/tareas/nueva", ("Name", "Falsa"), ("MaxScore", "10"))).ExpectDenied();
        await _room.Luis.PostAsync($"{url}/personas/{carla}/quitar");
        await _room.Luis.PostAsync($"{url}/personas/{carla}/bloquear");
        await _room.Luis.PostAsync($"{url}/personas/{_room.MemberId(_room.ClassId, _room.Luis)}/rol", ("rol", "Admin"));

        _room.App.Query(db =>
        {
            var group = db.Groups.Single(g => g.Id == _room.ClassId);
            Assert.Equal("Matemáticas", group.Name);
            Assert.False(group.Archived);
            Assert.Equal(_room.Code, group.Code);
            Assert.False(db.Assignments.Any(a => a.Name == "Falsa"));
            Assert.All(db.GroupMembers.Where(m => m.GroupId == group.Id && m.UserId != group.OwnerId).ToList(), m =>
            {
                Assert.True(m.State);
                Assert.False(m.Banned);
                Assert.Equal(MemberType.Publisher, m.MemberType);
            });
            return true;
        });
    }

    [Fact]
    public async Task A_teacher_cannot_touch_the_members_of_another_class()
    {
        var luis = _room.MemberId(_room.ClassId, _room.Luis);

        foreach (var action in new[] { "aprobar", "quitar", "bloquear", "desbloquear", "rol" })
        {
            (await _room.Bruno.PostAsync($"/clases/{_room.ClassId}/personas/{luis}/{action}", ("rol", "Consultant"))).ExpectDenied();
            (await _room.Bruno.PostAsync($"/clases/{_room.OtherClassId}/personas/{luis}/{action}", ("rol", "Consultant"))).ExpectDenied();
        }

        var member = _room.App.Query(db => db.GroupMembers.Single(m => m.Id == luis));
        Assert.True(member.State && !member.Banned && member.MemberType == MemberType.Publisher);
    }

    [Fact]
    public async Task Only_the_author_edits_and_only_the_author_or_the_teacher_deletes()
    {
        var id = await _room.PublishAsync(_room.Luis, "¿Entra la página 50?");
        var url = $"/publicaciones/{id}";

        foreach (var other in new[] { _room.Carla, _room.Ana, _room.Bruno, _room.Olga })
        {
            (await other.GetAsync($"{url}/editar")).ExpectDenied();
            (await other.PostAsync($"{url}/editar", ("Body", "Cambiado"))).ExpectDenied();
        }

        foreach (var other in new[] { _room.Carla, _room.Bruno, _room.Olga })
        {
            (await other.PostAsync($"{url}/eliminar")).ExpectDenied();
        }

        Assert.Equal("¿Entra la página 50?", _room.App.Query(db => db.Posts.Single(p => p.Id == id).Body));

        (await _room.Ana.PostAsync($"{url}/eliminar")).ExpectRedirect($"/clases/{_room.ClassId}");
        (await _room.Luis.GetAsync(url)).Expect(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Comments_belong_to_their_author()
    {
        var post = await _room.PublishAsync(_room.Ana, "Lean el capítulo 3.", "Announcement");
        (await _room.Luis.PostAsync($"/publicaciones/{post}/comentarios", ("Body", "Listo, profe."))).Expect(HttpStatusCode.Redirect);
        var id = _room.App.Query(db => db.PostComments.Single(c => c.PostId == post).Id);

        (await _room.Carla.PostAsync($"/comentarios/{id}/editar", ("Body", "Otra cosa"), ("OwnerId", _room.Carla.Id))).ExpectDenied();
        (await _room.Carla.PostAsync($"/comentarios/{id}/eliminar")).ExpectDenied();
        (await _room.Olga.PostAsync($"/publicaciones/{post}/comentarios", ("Body", "Hola"))).ExpectDenied();
        (await _room.Olga.PostAsync($"/publicaciones/{post}/reaccion", ("tipo", "Like"))).ExpectDenied();
        (await _room.Olga.GetAsync($"/publicaciones/{post}/comentarios")).ExpectDenied();
        (await _room.Luis.GetAsync($"/publicaciones/{post}/vistos")).ExpectDenied();

        Assert.Equal("Listo, profe.", _room.App.Query(db => db.PostComments.Single(c => c.PostId == post).Body));
    }

    [Fact]
    public async Task Only_the_teacher_writes_announcements_and_pins()
    {
        var id = await _room.PublishAsync(_room.Carla, "Soy el docente, no hay clase", "Announcement");

        Assert.Equal(PostKind.General, _room.App.Query(db => db.Posts.Single(p => p.Id == id).Kind));
        (await _room.Carla.PostAsync($"/publicaciones/{id}/fijar")).ExpectDenied();
        (await _room.Ana.PostAsync($"/publicaciones/{id}/fijar")).Expect(HttpStatusCode.Redirect);
        Assert.True(_room.App.Query(db => db.Posts.Single(p => p.Id == id).Pinned));
    }

    [Fact]
    public async Task Nothing_changes_with_a_link()
    {
        var luis = _room.MemberId(_room.ClassId, _room.Luis);
        var paths = new[]
        {
            $"/clases/{_room.ClassId}/archivar?archivada=true", $"/clases/{_room.ClassId}/codigo",
            $"/clases/{_room.ClassId}/personas/{luis}/quitar", $"/clases/{_room.ClassId}/salir", "/salir",
            $"/personas/{_room.Luis.Id}/bloquear", "/avisos/leer"
        };

        foreach (var path in paths)
        {
            (await _room.Ana.GetAsync(path)).Expect(HttpStatusCode.MethodNotAllowed);
        }

        Assert.True(_room.App.Query(db => db.GroupMembers.Single(m => m.Id == luis).State));
    }

    [Theory]
    [InlineData("/clases/nueva")]
    [InlineData("/comunidad")]
    [InlineData("/salir")]
    [InlineData("/cuenta")]
    [InlineData("/entrar")]
    [InlineData("/registro")]
    public async Task Forms_sent_from_other_sites_are_refused(string path)
    {
        var form = new FormUrlEncodedContent(new Dictionary<string, string> { ["Name"] = "Ajena", ["Body"] = "Ajena" });

        (await _room.Ana.SendAsync(new HttpRequestMessage(HttpMethod.Post, path) { Content = form })).Expect(HttpStatusCode.BadRequest);
        Assert.False(_room.App.Query(db => db.Groups.Any(g => g.Name == "Ajena") || db.Posts.Any(p => p.Body == "Ajena")));
    }

    [Fact]
    public async Task Scripts_written_by_people_are_shown_as_text()
    {
        const string script = "<script>alert('hola')</script><img src=x onerror=alert(1)>";
        var room = await _room.CreateClassAsync(_room.Ana, script, ("Section", script), ("Description", script));
        var intruder = await new Person(_room.App, "Eva", "Intrusa").RegisterAsync(code: _room.CodeOf(room));
        (await intruder.PostAsync("/cuenta", ("Profile.Name", "<b>Eva</b>"), ("Profile.Lastname", "\"><script>1</script>"),
            ("Profile.Bio", script), ("Profile.Kind", "Student"))).ExpectRedirect("/cuenta");
        (await intruder.PostAsync($"/clases/{room}/publicaciones", ("Body", script + " javascript:alert(1) https://x.test/\"onclick=alert(1)")))
            .Expect(HttpStatusCode.Redirect);
        (await _room.Ana.PostAsync($"/clases/{room}/tareas/nueva", ("Name", script), ("Instructions", script), ("MaxScore", "10")))
            .Expect(HttpStatusCode.Redirect);

        foreach (var path in new[] { "/", "/clases", $"/clases/{room}", $"/clases/{room}/personas", $"/clases/{room}/tareas",
                     $"/clases/{room}/notas", $"/clases/{room}/ajustes", $"/personas/{intruder.Id}" })
        {
            var html = (await _room.Ana.GetAsync(path)).Expect(HttpStatusCode.OK).Html;
            Assert.DoesNotContain("<script>alert", html);
            Assert.DoesNotContain("<script>1", html);
            Assert.DoesNotContain("<img src=x", html);
            Assert.DoesNotContain("<b>Eva", html);
            Assert.DoesNotContain("\"onclick=", html);
        }
    }

    [Fact]
    public async Task Every_page_is_sent_with_a_strict_policy()
    {
        var page = await _room.Ana.GetAsync("/");
        var policy = page.Response.Headers.GetValues("Content-Security-Policy").Single();

        Assert.Contains("default-src 'self'", policy);
        Assert.Contains("frame-ancestors 'none'", policy);
        Assert.DoesNotContain("unsafe-inline", policy);
        Assert.Equal("nosniff", page.Response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.DoesNotMatch("<script(?![^>]* src=)", page.Html);
        Assert.DoesNotMatch("\\sstyle=\"", page.Html);
    }

    [Fact]
    public async Task Nobody_sees_the_email_of_anyone_else()
    {
        await _room.PublishAsync(_room.Luis, "Buenos días a todos");
        var emails = _room.App.Query(db => db.Users.Select(u => u.Email!).ToList());

        foreach (var person in new[] { _room.Ana, _room.Luis })
        {
            foreach (var path in new[] { "/", $"/clases/{_room.ClassId}", $"/clases/{_room.ClassId}/personas", $"/personas/{_room.Carla.Id}",
                         $"/personas/{_room.Ana.Id}", "/mensajes/nuevo", "/comunidad" })
            {
                var html = (await person.GetAsync(path)).Html;
                Assert.All(emails.Where(e => e != person.Email), e => Assert.DoesNotContain(e, html));
            }
        }
    }

    [Fact]
    public async Task The_profile_of_a_stranger_is_not_public()
    {
        (await _room.Olga.GetAsync($"/personas/{_room.Luis.Id}")).Expect(HttpStatusCode.NotFound);
        (await _room.Luis.GetAsync($"/personas/{_room.Olga.Id}")).Expect(HttpStatusCode.NotFound);
        (await _room.Luis.GetAsync($"/personas/{_room.Carla.Id}")).Expect(HttpStatusCode.OK);
    }
}
