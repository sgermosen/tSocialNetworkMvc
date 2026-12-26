using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Tetas.Common.ViewModels;
using Tetas.Domain.Entities;
using Tetas.Domain.Helpers;
using Tetas.Repositories.Contracts;
using Tetas.Tests.Support;
using Tetas.Web.Services;
using Tetas.Web.Services.Push;

namespace Tetas.Tests;

public class PushTests : IClassFixture<Classroom>
{
    private readonly Classroom _room;

    public PushTests(Classroom room)
    {
        _room = room;
    }

    private PushOffice Office => _room.App.PushOffice;

    private async Task<Subscriber> SubscribeAsync(Person person, Subscriber? subscriber = null)
    {
        subscriber ??= Office.Subscribe();
        (await person.PostAsync("/avisos/navegador", subscriber.Fields)).Expect(HttpStatusCode.NoContent);
        return subscriber;
    }

    private int DevicesOf(Person person)
    {
        var id = person.Id;
        return _room.App.Query(db => db.Devices.Count(d => d.UserId == id));
    }

    private async Task<Person> NewStudentAsync(string name, string lastname)
    {
        return await new Person(_room.App, name, lastname).RegisterAsync(code: _room.Code);
    }

    private async Task ReachEveryoneAsync()
    {
        var last = await NewStudentAsync("Última", Guid.NewGuid().ToString("N")[..8]);
        var subscriber = await SubscribeAsync(last);
        await _room.PublishAsync(_room.Ana, $"Cierre {Guid.NewGuid():N}", "Announcement");
        await Office.WaitAsync(subscriber);
    }

    [Fact]
    public async Task A_notice_reaches_a_closed_browser_sealed_and_signed()
    {
        var luis = await SubscribeAsync(_room.Luis);
        var post = await _room.PublishAsync(_room.Ana, "Mañana hay examen\nTraigan   lápiz", "Announcement");
        var delivery = await Office.WaitAsync(luis);

        Assert.Equal("Matemáticas", delivery.Content.GetProperty("title").GetString());
        Assert.Equal("Ana Reyes: Mañana hay examen Traigan lápiz", delivery.Content.GetProperty("body").GetString());
        Assert.Equal($"/publicaciones/{post}", delivery.Content.GetProperty("url").GetString());

        Assert.Equal("vapid", delivery.Scheme, true);
        Assert.Contains($"data-push-key=\"{delivery.Key}\"", (await _room.Luis.GetAsync("/avisos")).Html);

        var parts = delivery.Token.Split('.');
        var claims = JsonDocument.Parse(WebEncoders.Base64UrlDecode(parts[1])).RootElement;
        Assert.Equal("https://fcm.googleapis.com", claims.GetProperty("aud").GetString());
        Assert.InRange(claims.GetProperty("exp").GetInt64(), DateTimeOffset.UtcNow.ToUnixTimeSeconds(), DateTimeOffset.UtcNow.AddHours(24).ToUnixTimeSeconds());

        var point = WebEncoders.Base64UrlDecode(delivery.Key);
        using var key = ECDsa.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = point[1..33], Y = point[33..65] }
        });
        Assert.True(key.VerifyData(Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"), WebEncoders.Base64UrlDecode(parts[2]), HashAlgorithmName.SHA256));
    }

    [Fact]
    public async Task A_message_says_who_wrote_and_what()
    {
        var student = await NewStudentAsync("Rosa", "Mejía");
        var ana = await SubscribeAsync(_room.Ana);
        var chat = (await student.PostAsync($"/mensajes/con/{_room.Ana.Id}")).Expect(HttpStatusCode.Redirect).Id;

        (await student.PostAsync($"/mensajes/{chat}", ("Body", "Profe, ¿qué entra en el examen?"))).Expect(HttpStatusCode.Redirect);
        var text = (await Office.WaitAsync(ana)).Content;
        Assert.Equal("Rosa Mejía", text.GetProperty("title").GetString());
        Assert.Equal("Profe, ¿qué entra en el examen?", text.GetProperty("body").GetString());
        Assert.Equal($"/mensajes/{chat}", text.GetProperty("url").GetString());
        Assert.True(text.GetProperty("renotify").GetBoolean());

        (await student.UploadAsync($"/mensajes/{chat}", "excusa.pdf", Samples.Pdf(), ("Body", ""))).Expect(HttpStatusCode.Redirect);
        Assert.Equal("Te envió un archivo", (await Office.WaitAsync(ana, 2)).Content.GetProperty("body").GetString());
    }

    [Fact]
    public async Task What_was_already_seen_does_not_ring()
    {
        var student = await NewStudentAsync("Saúl", "Vega");
        await SubscribeAsync(student);
        var post = await _room.PublishAsync(_room.Ana, "Para mirar enseguida");
        var notice = new PushNotice { UserIds = [student.Id, _room.Olga.Id], Url = $"/publicaciones/{post}" };

        using var scope = _room.App.Services.CreateScope();
        var devices = scope.ServiceProvider.GetRequiredService<IDevice>();
        Assert.Single(await devices.GetUnawareAsync(notice));

        await student.GetAsync(notice.Url);
        Assert.Empty(await devices.GetUnawareAsync(notice));
    }

    [Fact]
    public async Task Nothing_rings_outside_office_hours()
    {
        var teacher = await new Person(_room.App, "Tomás", "Peralta").RegisterAsync("Teacher");
        var room = await _room.CreateClassAsync(teacher, "De noche");
        var student = await new Person(_room.App, "Uriel", "Cruz").RegisterAsync(code: _room.CodeOf(room));
        var phone = await SubscribeAsync(teacher);
        CloseTheOffice(teacher);

        var chat = (await student.PostAsync($"/mensajes/con/{teacher.Id}")).Expect(HttpStatusCode.Redirect).Id;
        (await student.PostAsync($"/mensajes/{chat}", ("Body", "¿Está despierto?"))).Expect(HttpStatusCode.Redirect);
        await ReachEveryoneAsync();
        Assert.Empty(Office.For(phone));
    }

    private DateTime CloseTheOffice(Person person)
    {
        var id = person.Id;
        _room.App.Change(db =>
        {
            var user = db.Users.Single(u => u.Id == id);
            var now = DateTime.UtcNow;
            user.TimeZoneId = "UTC";
            user.OfficeHoursEnabled = true;
            user.OfficeDays = 127;
            user.OfficeFrom = now.Hour < 12 ? 20 * 60 : 60;
            user.OfficeTo = now.Hour < 12 ? 21 * 60 : 120;
        });

        return _room.App.Query(db => OfficeHours.NextOpening(db.Users.Single(u => u.Id == id), DateTime.UtcNow))!.Value;
    }

    [Fact]
    public async Task What_arrived_outside_office_hours_is_told_when_they_begin()
    {
        var teacher = await new Person(_room.App, "Berta", "Olivo").RegisterAsync("Teacher");
        var room = await _room.CreateClassAsync(teacher, "De día");
        var student = await new Person(_room.App, "Igor", "Matos").RegisterAsync(code: _room.CodeOf(room));
        var phone = await SubscribeAsync(teacher);
        var opening = CloseTheOffice(teacher);
        var reminders = _room.App.Services.GetServices<IHostedService>().OfType<ReminderService>().Single();

        var chat = (await student.PostAsync($"/mensajes/con/{teacher.Id}")).Expect(HttpStatusCode.Redirect).Id;
        await student.PostAsync($"/mensajes/{chat}", ("Body", "Buenas noches"));
        await student.PostAsync($"/mensajes/{chat}", ("Body", "¿Mañana hay clase?"));
        (await student.PostAsync($"/clases/{room}/publicaciones", ("Body", "¿Alguien sabe si mañana hay clase?"), ("Kind", "Question")))
            .Expect(HttpStatusCode.Redirect);

        await reminders.RunOnceAsync(opening.AddMinutes(-1));
        await ReachEveryoneAsync();
        Assert.Empty(Office.For(phone));

        await reminders.RunOnceAsync(opening);
        await reminders.RunOnceAsync(opening.AddMinutes(1));
        var text = (await Office.WaitAsync(phone)).Content;
        Assert.Equal("Fuera de tu horario llegaron 2 mensajes y 1 aviso.", text.GetProperty("body").GetString());
        Assert.Equal("/", text.GetProperty("url").GetString());

        await ReachEveryoneAsync();
        Assert.Single(Office.For(phone));
    }

    [Fact]
    public async Task A_muted_class_only_rings_for_what_matters()
    {
        var student = await NewStudentAsync("Vera", "Luna");
        var phone = await SubscribeAsync(student);
        (await student.PostAsync($"/clases/{_room.ClassId}/silenciar", ("silenciada", "true"))).ExpectRedirect($"/clases/{_room.ClassId}");
        Assert.Contains("Volver a recibir todos los avisos", (await student.GetAsync($"/clases/{_room.ClassId}")).Html);

        await _room.PublishAsync(_room.Luis, "¿Alguien hizo el 4?", "Question");
        var important = await _room.PublishAsync(_room.Ana, "Mañana no hay clase", "Announcement");
        var assignment = await _room.AssignAsync("Lo que sí importa");
        await ReachEveryoneAsync();

        var urls = Office.For(phone).Select(d => d.Content.GetProperty("url").GetString()).ToList();
        Assert.Equal([$"/publicaciones/{important}", $"/tareas/{assignment}"], urls.Take(2));

        (await _room.Olga.PostAsync($"/clases/{_room.ClassId}/silenciar", ("silenciada", "true"))).Expect(HttpStatusCode.NotFound);
        (await student.PostAsync($"/clases/{_room.ClassId}/silenciar", ("silenciada", "false"))).Expect(HttpStatusCode.Redirect);
        var heard = Office.For(phone).Count;
        await _room.PublishAsync(_room.Luis, "¿Y el 5?", "Question");
        Assert.Equal("Luis Medina: ¿Y el 5?", (await Office.WaitAsync(phone, heard + 1)).Content.GetProperty("body").GetString());
    }

    [Fact]
    public async Task A_blocked_classmate_stops_sending_notices()
    {
        var pesado = await NewStudentAsync("Wilson", "Báez");
        var student = await NewStudentAsync("Ximena", "Polanco");
        (await student.PostAsync($"/personas/{pesado.Id}/bloquear")).Expect(HttpStatusCode.Redirect);
        var post = await _room.PublishAsync(pesado, "Mírame", "Question");

        Assert.False(_room.App.Query(db => db.Notifications.Any(n => n.TargetId == post && n.Recipient.Email == student.Email)));
        Assert.True(_room.App.Query(db => db.Notifications.Any(n => n.TargetId == post && n.Recipient.Email == _room.Carla.Email)));
    }

    [Fact]
    public async Task Forty_submissions_are_one_notice()
    {
        var teacher = await new Person(_room.App, "Yolanda", "Rijo").RegisterAsync("Teacher");
        var room = await _room.CreateClassAsync(teacher, "Llena");
        var phone = await SubscribeAsync(teacher);
        var task = (await teacher.PostAsync($"/clases/{room}/tareas/nueva", ("Name", "Ensayo"), ("MaxScore", "20"), ("AllowLate", "true")))
            .ExpectRedirect("/tareas/").Id;

        foreach (var name in new[] { "Uno", "Dos", "Tres" })
        {
            var student = await new Person(_room.App, name, "Entrega").RegisterAsync(code: _room.CodeOf(room));
            (await student.PostAsync($"/tareas/{task}/entregar", ("Body", "Listo"))).Expect(HttpStatusCode.Redirect);
        }

        var id = teacher.Id;
        var notice = _room.App.Query(db => db.Notifications.Single(n => n.RecipientId == id && n.Kind == NotificationKind.Assignment));
        Assert.Equal("Tres Entrega y 2 más entregaron «Ensayo»", notice.Message);
        Assert.Equal($"/tareas/{task}", notice.Url);

        await ReachEveryoneAsync();
        Assert.Equal("Uno Entrega entregó «Ensayo»", Assert.Single(Office.For(phone)).Content.GetProperty("body").GetString());

        await teacher.GetAsync($"/tareas/{task}/entregas/{_room.App.Query(db => db.Submissions.First(s => s.AssignmentId == task).StudentId)}");
        Assert.True(_room.App.Query(db => db.Notifications.Single(n => n.Id == notice.Id).IsRead));
    }

    [Fact]
    public async Task A_browser_that_left_is_forgotten()
    {
        var student = await NewStudentAsync("Zoe", "Lantigua");
        var gone = await SubscribeAsync(student);
        gone.Gone = true;
        await _room.PublishAsync(_room.Ana, "Se fue el navegador");
        await ReachEveryoneAsync();
        Assert.Equal(0, DevicesOf(student));
    }

    [Fact]
    public async Task A_shared_browser_belongs_to_the_last_person()
    {
        var first = await NewStudentAsync("Alma", "Ortiz");
        var second = await NewStudentAsync("Beto", "Marte");
        var browser = await SubscribeAsync(first);
        await SubscribeAsync(second, browser);
        Assert.Equal(0, DevicesOf(first));
        Assert.Equal(1, DevicesOf(second));

        (await first.PostAsync("/avisos/navegador/quitar", ("endpoint", browser.Endpoint))).Expect(HttpStatusCode.NoContent);
        Assert.Equal(1, DevicesOf(second));
        (await second.PostAsync("/avisos/navegador/quitar", ("endpoint", browser.Endpoint))).Expect(HttpStatusCode.NoContent);
        Assert.Equal(0, DevicesOf(second));
    }

    [Theory]
    [InlineData("http://fcm.googleapis.com/fcm/send/1")]
    [InlineData("https://fcm.googleapis.com:8443/fcm/send/1")]
    [InlineData("https://yo@fcm.googleapis.com/fcm/send/1")]
    [InlineData("https://fcm.googleapis.com.ejemplo.test/fcm/send/1")]
    [InlineData("https://push.apple.com.ejemplo.test/1")]
    [InlineData("https://127.0.0.1/interno")]
    [InlineData("https://localhost/interno")]
    [InlineData("/interno")]
    public async Task The_server_only_calls_known_push_services(string endpoint)
    {
        var fields = Office.Subscribe().Fields;
        fields[0] = ("Endpoint", endpoint);
        (await _room.Olga.PostAsync("/avisos/navegador", fields)).Expect(HttpStatusCode.BadRequest);
        Assert.Equal(0, DevicesOf(_room.Olga));
    }

    [Fact]
    public async Task Damaged_keys_are_rejected()
    {
        foreach (var (name, value) in new[] { ("PublicKey", "corta"), ("PublicKey", "¡no es base64!"), ("Secret", "corta"), ("Secret", "") })
        {
            var fields = Office.Subscribe().Fields.Select(f => f.Item1 == name ? (name, value) : f).ToArray();
            (await _room.Olga.PostAsync("/avisos/navegador", fields)).Expect(HttpStatusCode.BadRequest);
        }
    }

    [Fact]
    public async Task Changing_the_password_or_closing_the_account_forgets_the_devices()
    {
        var student = await NewStudentAsync("César", "Tejada");
        await SubscribeAsync(student);
        var phone = await Phone.OfAsync(_room.App, student);
        (await phone.PostAsync("me/phone", new { installationId = "cT0-instalacion" })).Expect(HttpStatusCode.NoContent);
        Assert.Equal(2, DevicesOf(student));

        (await phone.PostAsync("me/phone/remove", new { installationId = "cT0-instalacion" })).Expect(HttpStatusCode.NoContent);
        Assert.Equal(1, DevicesOf(student));

        (await student.PostAsync("/cuenta/clave", ("OldPassword", Person.Password), ("NewPassword", "Otra#Clave2026"), ("Confirm", "Otra#Clave2026")))
            .Expect(HttpStatusCode.Redirect);
        Assert.Equal(0, DevicesOf(student));

        await SubscribeAsync(student);
        (await student.PostAsync("/cuenta/eliminar", ("Password", "Otra#Clave2026"))).Expect(HttpStatusCode.Redirect);
        Assert.Empty(_room.App.Query(db => db.Devices.Where(d => d.User.Closed).ToList()));
    }

    [Fact]
    public async Task Only_the_last_ten_devices_are_kept()
    {
        var student = await NewStudentAsync("Dalia", "Féliz");
        for (var i = 0; i < 12; i++)
        {
            await SubscribeAsync(student);
        }

        Assert.Equal(10, DevicesOf(student));
    }

    [Fact]
    public async Task Phones_are_reached_through_firebase()
    {
        var google = new GoogleOffice();
        var app = FirebaseApp.Create(new AppOptions
        {
            Credential = GoogleCredential.FromAccessToken("prueba"),
            ProjectId = "tetas-prueba",
            HttpClientFactory = google
        }, $"prueba-{Guid.NewGuid():N}");
        var sender = new PhonePushSender(FirebaseMessaging.GetMessaging(app));
        var device = new Device { Kind = DeviceKind.Phone, Address = "cT0-instalacion" };
        var notice = new PushNotice { Title = "Matemáticas", Body = "Nueva tarea: «Fracciones»", Url = "/tareas/7" };

        Assert.True(await sender.SendAsync(device, notice, CancellationToken.None));
        Assert.Equal("https://fcm.googleapis.com/v1/projects/tetas-prueba/messages:send", google.Url);
        var message = JsonDocument.Parse(google.Body).RootElement.GetProperty("message");
        Assert.Equal("cT0-instalacion", message.GetProperty("fid").GetString());
        Assert.Equal("Matemáticas", message.GetProperty("notification").GetProperty("title").GetString());
        Assert.Equal("Nueva tarea: «Fracciones»", message.GetProperty("notification").GetProperty("body").GetString());
        Assert.Equal("/tareas/7", message.GetProperty("data").GetProperty("url").GetString());
        Assert.Equal("high", message.GetProperty("android").GetProperty("priority").GetString(), true);

        google.Status = HttpStatusCode.NotFound;
        Assert.False(await sender.SendAsync(device, notice, CancellationToken.None));
    }

    [Fact]
    public async Task The_app_knows_whether_phones_can_be_reached()
    {
        var site = (await new Phone(_room.App).GetAsync("site")).Expect(HttpStatusCode.OK).Json;
        Assert.False(site.GetProperty("phoneNotices").GetBoolean());
    }

    [Fact]
    public async Task The_service_worker_shows_and_opens_notices()
    {
        var worker = (await _room.Luis.GetAsync("/sw.js")).Expect(HttpStatusCode.OK).Html;
        Assert.Matches(new Regex("addEventListener\\('push'"), worker);
        Assert.Matches(new Regex("addEventListener\\('notificationclick'"), worker);
        Assert.Equal(HttpStatusCode.OK, (await _room.Luis.GetAsync("/img/icon-aviso.png")).Status);
    }

    private class GoogleOffice : HttpClientFactory
    {
        public string Url { get; private set; } = "";

        public string Body { get; private set; } = "";

        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        protected override HttpMessageHandler CreateHandler(CreateHttpClientArgs args)
        {
            return new Handler(this);
        }

        private class Handler(GoogleOffice office) : HttpMessageHandler
        {
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                office.Url = request.RequestUri!.AbsoluteUri;
                var body = await request.Content!.ReadAsStreamAsync(cancellationToken);
                if (request.Content.Headers.ContentEncoding.Contains("gzip"))
                {
                    body = new System.IO.Compression.GZipStream(body, System.IO.Compression.CompressionMode.Decompress);
                }

                office.Body = await new StreamReader(body).ReadToEndAsync(cancellationToken);
                var answer = office.Status == HttpStatusCode.OK
                    ? "{\"name\":\"projects/tetas-prueba/messages/1\"}"
                    : "{\"error\":{\"code\":404,\"status\":\"NOT_FOUND\",\"message\":\"Requested entity was not found.\",\"details\":"
                      + "[{\"@type\":\"type.googleapis.com/google.firebase.fcm.v1.FcmError\",\"errorCode\":\"UNREGISTERED\"}]}}";
                return new HttpResponseMessage(office.Status) { Content = new StringContent(answer, Encoding.UTF8, "application/json") };
            }
        }
    }
}
