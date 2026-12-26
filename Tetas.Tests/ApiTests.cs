using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Tetas.Tests.Support;
using Tetas.Web.Helpers;

namespace Tetas.Tests;

public class ApiTests : IClassFixture<Classroom>
{
    private readonly Classroom _room;

    public ApiTests(Classroom room)
    {
        _room = room;
    }

    private Task<Phone> PhoneOf(Person person)
    {
        return Phone.OfAsync(_room.App, person);
    }

    private List<(string Method, string Path, bool Open)> Endpoints()
    {
        return _room.App.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText!.StartsWith("api/v1"))
            .Select(e => (e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods[0],
                "/" + Regex.Replace(e.RoutePattern.RawText!, @"\{[^}]+\}", "1"),
                e.Metadata.GetMetadata<IAllowAnonymous>() != null))
            .ToList();
    }

    [Fact]
    public async Task Every_endpoint_asks_for_a_session()
    {
        var nobody = new Phone(_room.App);
        var endpoints = Endpoints();
        Assert.True(endpoints.Count > 60, $"Solo hay {endpoints.Count}");
        Assert.Equal(["/api/v1/join/1", "/api/v1/session", "/api/v1/session/forgot", "/api/v1/session/refresh", "/api/v1/session/register", "/api/v1/site"],
            endpoints.Where(e => e.Open).Select(e => e.Path).Order());

        foreach (var (method, path, _) in endpoints.Where(e => !e.Open))
        {
            var reply = await nobody.SendAsync(new HttpMethod(method), path);
            Assert.True(reply.Status == HttpStatusCode.Unauthorized, $"{method} {path} respondió {reply.Status}");
        }
    }

    [Fact]
    public async Task The_cookie_of_the_site_is_not_enough()
    {
        (await _room.Ana.GetAsync("/api/v1/me")).Expect(HttpStatusCode.Unauthorized);
        var form = new StringContent("{\"name\":\"Ajena\",\"color\":\"azul\"}", Encoding.UTF8, "application/json");
        (await _room.Ana.SendAsync(new HttpRequestMessage(HttpMethod.Post, "/api/v1/classes") { Content = form })).Expect(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task An_invitation_shows_the_class_before_signing_up()
    {
        var teacher = await PhoneOf(_room.Bruno);
        (await teacher.UploadAsync("me/picture", "yo.png", Samples.Picture())).Expect(HttpStatusCode.OK);
        var code = _room.CodeOf(_room.OtherClassId);

        var nobody = new Phone(_room.App);
        var seen = (await nobody.GetAsync($"join/{code.ToLowerInvariant()}")).Expect(HttpStatusCode.OK).Json;
        Assert.Equal("Historia", seen.GetProperty("name").GetString());
        Assert.Equal("Bruno Soto", seen.GetProperty("owner").GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, seen.GetProperty("owner").GetProperty("pictureUrl").ValueKind);
        (await nobody.GetAsync("join/ZZZZZZ")).Expect(HttpStatusCode.NotFound);
        (await nobody.PostAsync($"join/{code}")).Expect(HttpStatusCode.Unauthorized);

        var signedIn = (await (await PhoneOf(_room.Olga)).GetAsync($"join/{code}")).Expect(HttpStatusCode.OK).Json;
        Assert.NotNull(signedIn.GetProperty("owner").GetProperty("pictureUrl").GetString());
    }

    [Fact]
    public async Task Registering_with_a_code_opens_the_class()
    {
        var phone = new Phone(_room.App);
        var reply = phone.Remember(await phone.PostAsync("session/register", new
        {
            kind = "student", firstName = "Pilar", lastName = "Díaz", email = $"pilar-{Guid.NewGuid():N}@ejemplo.test",
            password = Person.Password, acceptTerms = true, timeZoneId = "America/Bogota", code = _room.Code
        })).Expect(HttpStatusCode.OK);

        Assert.Equal("joined", reply.Json.GetProperty("joined").GetProperty("status").GetString());
        Assert.Equal("America/Bogota", reply.Json.GetProperty("account").GetProperty("zoneId").GetString());
        var today = (await phone.GetAsync("today")).Expect(HttpStatusCode.OK).Json;
        Assert.Equal(_room.ClassId, today.GetProperty("groups")[0].GetProperty("id").GetInt64());
        Assert.False(today.GetProperty("isTeacher").GetBoolean());
    }

    [Fact]
    public async Task Mistakes_are_explained_in_spanish()
    {
        var phone = new Phone(_room.App);
        Assert.Contains("no coinciden", (await phone.LoginAsync(_room.Ana.Email, "Equivocada#1")).Expect(HttpStatusCode.BadRequest).Message);
        Assert.Contains("no coinciden", (await phone.LoginAsync("nadie@ejemplo.test")).Expect(HttpStatusCode.BadRequest).Message);
        Assert.Equal("Escribe tu correo.", (await phone.PostAsync("session", new { password = "x" })).Expect(HttpStatusCode.BadRequest).Message);

        phone = await PhoneOf(_room.Ana);
        Assert.Equal("Escribe el nombre de la clase.", (await phone.PostAsync("classes", new { color = "azul" })).Expect(HttpStatusCode.BadRequest).Message);
        Assert.Equal("Eso ya no existe o no tienes acceso.", (await phone.GetAsync("classes/99999")).Expect(HttpStatusCode.NotFound).Message);
        var broken = new StringContent("{\"name\": [1", Encoding.UTF8, "application/json");
        Assert.Equal("Revisa los datos.", (await phone.SendAsync(HttpMethod.Post, "classes", broken)).Expect(HttpStatusCode.BadRequest).Message);
    }

    [Fact]
    public async Task A_session_is_renewed_only_once_with_each_key()
    {
        var phone = await PhoneOf(_room.Luis);
        var old = phone.RefreshToken;
        phone.Remember(await phone.PostAsync("session/refresh", new { refreshToken = old })).Expect(HttpStatusCode.OK);
        Assert.NotEqual(old, phone.RefreshToken);
        Assert.False(_room.App.Query(db => db.RefreshTokens.Any(t => t.TokenHash == phone.RefreshToken)));

        (await phone.PostAsync("session/refresh", new { refreshToken = old })).Expect(HttpStatusCode.Unauthorized);
        var again = phone.Remember(await phone.PostAsync("session/refresh", new { refreshToken = phone.RefreshToken })).Expect(HttpStatusCode.OK);
        Assert.Equal(_room.Luis.Email, again.Json.GetProperty("account").GetProperty("email").GetString());

        _room.App.Change(db =>
        {
            foreach (var token in db.RefreshTokens.Where(t => t.RevokedAt != null))
            {
                token.RevokedAt = DateTime.UtcNow.AddMinutes(-5);
            }
        });
        (await phone.PostAsync("session/refresh", new { refreshToken = old })).Expect(HttpStatusCode.Unauthorized);
        (await phone.PostAsync("session/refresh", new { refreshToken = phone.RefreshToken })).Expect(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Signing_out_closes_only_that_phone()
    {
        var first = await PhoneOf(_room.Carla);
        var second = await PhoneOf(_room.Carla);

        (await first.PostAsync("session/close", new { refreshToken = first.RefreshToken })).Expect(HttpStatusCode.NoContent);

        (await first.PostAsync("session/refresh", new { refreshToken = first.RefreshToken })).Expect(HttpStatusCode.Unauthorized);
        (await second.PostAsync("session/refresh", new { refreshToken = second.RefreshToken })).Expect(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Changing_the_password_closes_the_other_phones()
    {
        var person = await new Person(_room.App, "Zoe", "Luna").RegisterAsync();
        var mine = await PhoneOf(person);
        var lost = await PhoneOf(person);
        var body = new { oldPassword = Person.Password, newPassword = "Pizarra#2027", confirm = "Pizarra#2027" };

        mine.Remember(await mine.PutAsync("me/password", body)).Expect(HttpStatusCode.OK);

        (await mine.GetAsync("me")).Expect(HttpStatusCode.OK);
        (await lost.GetAsync("me")).Expect(HttpStatusCode.Unauthorized);
        (await lost.PostAsync("session/refresh", new { refreshToken = lost.RefreshToken })).Expect(HttpStatusCode.Unauthorized);
        (await lost.GetAsync("/archivos/x/y")).Expect(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_suspended_account_loses_its_phone()
    {
        var person = await new Person(_room.App, "Saúl", "Ríos").RegisterAsync();
        var phone = await PhoneOf(person);
        using (var scope = _room.App.Services.CreateScope())
        {
            var helper = scope.ServiceProvider.GetRequiredService<IUserHelper>();
            await helper.SuspendAsync(await helper.GetUserByEmailAsync(person.Email));
        }

        (await phone.GetAsync("me")).Expect(HttpStatusCode.Unauthorized);
        (await phone.PostAsync("session/refresh", new { refreshToken = phone.RefreshToken })).Expect(HttpStatusCode.Unauthorized);
        Assert.Contains("suspendida", (await phone.LoginAsync(person.Email)).Expect(HttpStatusCode.BadRequest).Message);
    }

    [Fact]
    public async Task Outsiders_get_nothing_from_a_class()
    {
        var post = await _room.PublishAsync(_room.Ana, "Solo para la clase, por la API");
        var work = await _room.AssignAsync("Solo para la clase, por la API");
        var quiz = await _room.CreateQuizAsync("Solo para la clase, por la API");
        var member = _room.MemberId(_room.ClassId, _room.Luis);

        foreach (var person in new[] { _room.Olga, _room.Bruno })
        {
            var phone = await PhoneOf(person);
            var room = $"classes/{_room.ClassId}";
            foreach (var path in new[] { room, $"{room}/posts", $"{room}/assignments", $"{room}/quizzes", $"{room}/members", $"{room}/grades",
                         $"posts/{post}", $"posts/{post}/readers", $"assignments/{work}", $"quizzes/{quiz}", $"quizzes/{quiz}/form", $"quizzes/{quiz}/report" })
            {
                (await phone.GetAsync(path)).Expect(HttpStatusCode.NotFound);
            }

            (await phone.PutAsync(room, new { name = "Tomada", color = "rojo" })).Expect(HttpStatusCode.NotFound);
            (await phone.PostAsync($"{room}/members/{member}/remove")).Expect(HttpStatusCode.NotFound);
            (await phone.UploadAsync($"{room}/posts", null, null, ("Body", "Hola"))).Expect(HttpStatusCode.NotFound);
            (await phone.UploadAsync($"{room}/assignments", null, null, ("Name", "Falsa"), ("MaxScore", "10"))).Expect(HttpStatusCode.NotFound);
            (await phone.UploadAsync($"assignments/{work}/submission", null, null, ("Body", "Hola"))).Expect(HttpStatusCode.NotFound);
            (await phone.PostAsync($"quizzes/{quiz}/attempts")).Expect(HttpStatusCode.NotFound);
            (await phone.PostAsync($"quizzes/{quiz}/live")).Expect(HttpStatusCode.NotFound);
            (await phone.DeleteAsync($"posts/{post}")).Expect(HttpStatusCode.NotFound);
        }
    }

    [Fact]
    public async Task Students_get_only_their_part()
    {
        var work = await _room.AssignAsync("Trabajo por la API", DateTime.Now.AddDays(3));
        var luis = await PhoneOf(_room.Luis);
        var carla = await PhoneOf(_room.Carla);
        var ana = await PhoneOf(_room.Ana);
        (await luis.UploadAsync($"assignments/{work}/submission", "hoja.pdf", Samples.Pdf(), ("Body", "Respuesta privada de Luis"))).Expect(HttpStatusCode.OK);

        var seen = (await carla.GetAsync($"assignments/{work}")).Expect(HttpStatusCode.OK);
        Assert.DoesNotContain("Respuesta privada", seen.Text);
        Assert.Equal(0, seen.Json.GetProperty("submissions").GetArrayLength());
        (await carla.PostAsync($"assignments/{work}/submissions/{_room.Luis.Id}", new { score = 1 })).ExpectDenied();
        (await carla.PostAsync($"assignments/{work}/submissions/{_room.Carla.Id}", new { score = 20 })).ExpectDenied();
        (await carla.GetAsync($"quizzes/{await _room.CreateQuizAsync("Reporte privado")}/report")).Expect(HttpStatusCode.Forbidden);

        Assert.Contains("Respuesta privada", (await ana.GetAsync($"assignments/{work}")).Text);
        (await ana.PostAsync($"assignments/{work}/submissions/{_room.Luis.Id}", new { score = 19.5, feedback = "Muy bien" })).Expect(HttpStatusCode.OK);
        Assert.Equal(19.5, (await luis.GetAsync($"assignments/{work}")).Json.GetProperty("mySubmission").GetProperty("score").GetDouble());
        Assert.Single((await luis.GetAsync($"classes/{_room.ClassId}/grades")).Json.GetProperty("rows").EnumerateArray());
        Assert.DoesNotContain(_room.Code, (await luis.GetAsync($"classes/{_room.ClassId}")).Text);
        Assert.Contains($"/unirse/{_room.Code}", (await ana.GetAsync($"classes/{_room.ClassId}")).Text);
    }

    [Fact]
    public async Task Answers_are_hidden_until_the_end()
    {
        var quiz = await _room.CreateQuizAsync("Por la API");
        var phone = await PhoneOf(_room.Carla);

        var attempt = (await phone.PostAsync($"quizzes/{quiz}/attempts")).Expect(HttpStatusCode.OK);
        Assert.DoesNotContain("Dos y dos son cuatro", attempt.Text);
        Assert.DoesNotContain("isCorrect", attempt.Text);
        var question = attempt.Json.GetProperty("questions")[0];
        Assert.Equal(System.Text.Json.JsonValueKind.Null, question.GetProperty("correctId").ValueKind);
        var id = attempt.Json.GetProperty("id").GetInt64();
        var four = question.GetProperty("options").EnumerateArray().Single(o => o.GetProperty("text").GetString() == "4").GetProperty("id").GetInt64();
        (await phone.PostAsync($"attempts/{id}/answers?questionId={question.GetProperty("id")}&optionId={four}")).Expect(HttpStatusCode.NoContent);

        var done = (await phone.PostAsync($"attempts/{id}/finish")).Expect(HttpStatusCode.OK).Json;
        Assert.Equal(1, done.GetProperty("correct").GetInt32());
        Assert.Equal(four, done.GetProperty("questions")[0].GetProperty("correctId").GetInt64());
        Assert.Contains("usaste todos tus intentos", (await phone.PostAsync($"quizzes/{quiz}/attempts")).Expect(HttpStatusCode.Forbidden).Message);
    }

    [Fact]
    public async Task Dates_travel_in_universal_time()
    {
        var phone = await PhoneOf(_room.Ana);
        var due = new DateTime(2030, 5, 20, 3, 59, 0, DateTimeKind.Utc);

        var work = (await phone.UploadAsync($"classes/{_room.ClassId}/assignments", null, null,
            ("Name", "Con fecha"), ("MaxScore", "20"), ("DueAt", "2030-05-20T03:59:00.000Z"))).Expect(HttpStatusCode.OK).Json;

        Assert.EndsWith("Z", work.GetProperty("dueAt").GetString());
        Assert.EndsWith("Z", work.GetProperty("createdAt").GetString());
        Assert.Equal(due, work.GetProperty("dueAt").GetDateTime());
        Assert.Equal(due, _room.App.Query(db => db.Assignments.Single(a => a.Name == "Con fecha").DueAt));
    }

    [Fact]
    public async Task A_file_is_opened_outside_the_app_with_a_short_link()
    {
        var phone = await PhoneOf(_room.Luis);
        var post = (await phone.UploadAsync($"classes/{_room.ClassId}/posts", "resumen.pdf", Samples.Pdf(), ("Body", "Mi resumen"), ("Kind", "material"))).Expect(HttpStatusCode.OK).Json;
        var file = post.GetProperty("attachments")[0];
        var key = file.GetProperty("key").GetString();
        (await phone.GetAsync(file.GetProperty("url").GetString()!)).Expect(HttpStatusCode.OK);

        var link = (await phone.PostAsync($"files/{key}/ticket")).Expect(HttpStatusCode.OK).Json.GetProperty("url").GetString()!;
        var nobody = new Phone(_room.App);
        Assert.StartsWith("%PDF", (await nobody.GetAsync(new Uri(link).PathAndQuery)).Expect(HttpStatusCode.OK).Text);
        (await nobody.GetAsync(new Uri(link).PathAndQuery.Replace("/descargas/", "/descargas/x"))).Expect(HttpStatusCode.NotFound);
        (await (await PhoneOf(_room.Olga)).PostAsync($"files/{key}/ticket")).Expect(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task The_teacher_can_run_the_class_from_the_phone()
    {
        var phone = await PhoneOf(_room.Bruno);
        var room = (await phone.PostAsync("classes", new { name = "Desde el móvil", color = "verde", requireApproval = true, codeEnabled = true, studentsCanPost = true }))
            .Expect(HttpStatusCode.OK).Json;
        var id = room.GetProperty("id").GetInt64();
        var student = await PhoneOf(_room.Olga);

        Assert.Equal("Desde el móvil", (await student.GetAsync($"join/{_room.CodeOf(id)}")).Expect(HttpStatusCode.OK).Json.GetProperty("name").GetString());
        Assert.Equal("pending", (await student.PostAsync($"join/{_room.CodeOf(id)}")).Expect(HttpStatusCode.OK).Json.GetProperty("status").GetString());
        (await student.GetAsync($"classes/{id}")).Expect(HttpStatusCode.NotFound);
        (await phone.PostAsync($"classes/{id}/members/{_room.MemberId(id, _room.Olga)}/approve")).Expect(HttpStatusCode.OK);
        (await student.GetAsync($"classes/{id}")).Expect(HttpStatusCode.OK);
        (await phone.PostAsync($"classes/{id}/members/{_room.MemberId(id, _room.Olga)}/role?role=consultant")).Expect(HttpStatusCode.OK);
        (await student.UploadAsync($"classes/{id}/posts", null, null, ("Body", "Solo escucho"))).Expect(HttpStatusCode.Forbidden);

        var quiz = (await phone.PostAsync($"classes/{id}/quizzes", new
        {
            name = "Del móvil", secondsPerQuestion = 20, maxAttempts = 1, published = false,
            questions = new[] { new { text = "¿Sí?", options = new[] { new { text = "Sí", isCorrect = true }, new { text = "No", isCorrect = false } } } }
        })).Expect(HttpStatusCode.OK).Json.GetProperty("id").GetInt64();
        Assert.True((await phone.GetAsync($"quizzes/{quiz}/form")).Json.GetProperty("form").GetProperty("questions")[0].GetProperty("options")[0].GetProperty("isCorrect").GetBoolean());
        Assert.True((await phone.PostAsync($"quizzes/{quiz}/publish?published=true")).Expect(HttpStatusCode.OK).Json.GetProperty("published").GetBoolean());

        Assert.True((await phone.PostAsync($"classes/{id}/archive?archived=true")).Expect(HttpStatusCode.OK).Json.GetProperty("archived").GetBoolean());
        (await phone.UploadAsync($"classes/{id}/posts", null, null, ("Body", "Tarde"))).Expect(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task The_account_is_managed_from_the_phone()
    {
        var person = await new Person(_room.App, "Noel", "Vargas").RegisterAsync(code: _room.Code);
        var phone = await PhoneOf(person);

        var me = (await phone.PutAsync("me", new { name = "Noelia", lastname = "Vargas", bio = "Me gusta leer", kind = "student" })).Expect(HttpStatusCode.OK).Json;
        Assert.Equal("Noelia Vargas", me.GetProperty("person").GetProperty("name").GetString());
        me = (await phone.PutAsync("me/hours", new { enabled = true, from = "08:00", to = "12:00", days = new[] { 0, 2 }, timeZoneId = "America/Lima" })).Expect(HttpStatusCode.OK).Json;
        Assert.Equal("America/Lima", me.GetProperty("zoneId").GetString());
        me = (await phone.UploadAsync("me/picture", "yo.png", Samples.Picture())).Expect(HttpStatusCode.OK).Json;
        (await phone.GetAsync(me.GetProperty("person").GetProperty("pictureUrl").GetString()!)).Expect(HttpStatusCode.OK);

        Assert.Contains("contraseña no es correcta", (await phone.PostAsync("me/delete", new { password = "Equivocada#1" })).Expect(HttpStatusCode.BadRequest).Message);
        (await phone.PostAsync("me/delete", new { password = Person.Password })).Expect(HttpStatusCode.NoContent);
        (await phone.GetAsync("me")).Expect(HttpStatusCode.Unauthorized);
        Assert.False(_room.App.Query(db => db.Users.Any(u => u.Email == person.Email)));
    }

    [Fact]
    public async Task Nobody_gets_the_email_of_anyone_else()
    {
        var phone = await PhoneOf(_room.Ana);
        await _room.PublishAsync(_room.Luis, "Buenas, desde la API");

        foreach (var path in new[] { "today", $"classes/{_room.ClassId}", $"classes/{_room.ClassId}/members", $"classes/{_room.ClassId}/posts",
                     $"people/{_room.Luis.Id}", "contacts", "chats", "notifications" })
        {
            Assert.DoesNotContain("@ejemplo.test", (await phone.GetAsync(path)).Expect(HttpStatusCode.OK).Text);
        }
    }
}
