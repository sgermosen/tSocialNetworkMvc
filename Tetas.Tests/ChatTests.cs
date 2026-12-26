using System.Net;
using Tetas.Tests.Support;

namespace Tetas.Tests;

public class ChatTests : IClassFixture<Classroom>
{
    private readonly Classroom _room;

    public ChatTests(Classroom room)
    {
        _room = room;
    }

    private static async Task<long> OpenAsync(Person from, Person to)
    {
        var page = (await from.PostAsync($"/mensajes/con/{to.Id}")).Expect(HttpStatusCode.Redirect);
        return page.Location == "/mensajes/nuevo" ? 0 : page.Id;
    }

    [Fact]
    public async Task Only_people_who_share_a_class_can_write_to_each_other()
    {
        Assert.Equal(0, await OpenAsync(_room.Olga, _room.Luis));
        Assert.Equal(0, await OpenAsync(_room.Luis, _room.Olga));
        Assert.Equal(0, await OpenAsync(_room.Luis, _room.Bruno));
        Assert.Equal(0, await OpenAsync(_room.Luis, _room.Carla));
        Assert.Equal(0, await OpenAsync(_room.Luis, _room.Luis));
        Assert.NotEqual(0, await OpenAsync(_room.Luis, _room.Ana));

        var contacts = (await _room.Luis.GetAsync("/mensajes/nuevo")).Text;
        Assert.Contains("Ana Reyes", contacts);
        Assert.DoesNotContain("Carla Pérez", contacts);
        Assert.DoesNotContain("Olga Nieves", contacts);
    }

    [Fact]
    public async Task Classmates_can_talk_when_the_teacher_allows_it()
    {
        var room = await _room.CreateClassAsync(_room.Ana, "Con mensajes", ("StudentsCanMessage", "true"));
        var code = _room.CodeOf(room);
        var ines = await new Person(_room.App, "Inés", "Mota").RegisterAsync(code: code);
        var juan = await new Person(_room.App, "Juan", "Lara").RegisterAsync(code: code);
        var chat = await OpenAsync(ines, juan);
        (await ines.PostAsync($"/mensajes/{chat}", ("Body", "¿Estudiamos juntos?"))).Expect(HttpStatusCode.Redirect);

        (await _room.Ana.PostAsync($"/clases/{room}/ajustes", ("Name", "Con mensajes"), ("Color", "azul"), ("StudentsCanMessage", "false")))
            .Expect(HttpStatusCode.Redirect);

        (await ines.PostAsync($"/mensajes/{chat}", ("Body", "¿Sigues ahí?"))).ExpectDenied();
        Assert.Contains("¿Estudiamos juntos?", (await juan.GetAsync($"/mensajes/{chat}")).Text);
    }

    [Fact]
    public async Task A_conversation_belongs_to_two_people()
    {
        var chat = await OpenAsync(_room.Luis, _room.Ana);
        (await _room.Luis.UploadAsync($"/mensajes/{chat}", "excusa.pdf", Samples.Pdf(), ("Body", "Mañana llego tarde")))
            .Expect(HttpStatusCode.Redirect);
        var message = _room.App.Query(db => db.ChatMessages.Single(m => m.Body == "Mañana llego tarde").Id);
        var file = _room.App.Query(db => db.Attachments.Single(a => a.FileName == "excusa.pdf").Key);

        foreach (var other in new[] { _room.Carla, _room.Bruno, _room.Olga })
        {
            (await other.GetAsync($"/mensajes/{chat}")).Expect(HttpStatusCode.NotFound);
            (await other.GetAsync($"/mensajes/{chat}/anteriores?antes=99999")).Expect(HttpStatusCode.NotFound);
            (await other.GetAsync($"/mensajes/ver/{message}")).Expect(HttpStatusCode.NotFound);
            (await other.GetAsync($"/archivos/{file}/excusa.pdf")).Expect(HttpStatusCode.NotFound);
            (await other.PostAsync($"/mensajes/{chat}", ("Body", "Me cuelo"))).Expect(HttpStatusCode.NotFound);
            (await other.PostAsync($"/mensajes/{chat}/leido")).Expect(HttpStatusCode.NotFound);
            (await other.PostAsync($"/mensajes/eliminar/{message}")).Expect(HttpStatusCode.NotFound);
        }

        Assert.Null(_room.App.Query(db => db.ChatMessages.Single(m => m.Id == message).ReadAt));
        Assert.Contains("Mañana llego tarde", (await _room.Ana.GetAsync($"/mensajes/{chat}")).Text);
        Assert.NotNull(_room.App.Query(db => db.ChatMessages.Single(m => m.Id == message).ReadAt));

        (await _room.Ana.PostAsync($"/mensajes/eliminar/{message}")).Expect(HttpStatusCode.Forbidden);
        (await _room.Luis.PostAsync($"/mensajes/eliminar/{message}")).ExpectRedirect($"/mensajes/{chat}");
        Assert.DoesNotContain("Mañana llego tarde", (await _room.Ana.GetAsync($"/mensajes/{chat}")).Text);
        (await _room.Ana.GetAsync($"/archivos/{file}/excusa.pdf")).Expect(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_blocked_person_cannot_write()
    {
        var chat = await OpenAsync(_room.Carla, _room.Ana);
        (await _room.Carla.PostAsync($"/mensajes/{chat}", ("Body", "Hola, profe"))).Expect(HttpStatusCode.Redirect);
        (await _room.Ana.PostAsync($"/personas/{_room.Carla.Id}/bloquear")).Expect(HttpStatusCode.Redirect);

        (await _room.Carla.PostAsync($"/mensajes/{chat}", ("Body", "¿Me lee?"))).Expect(HttpStatusCode.Forbidden);
        Assert.False(_room.App.Query(db => db.ChatMessages.Any(m => m.Body == "¿Me lee?")));

        (await _room.Ana.PostAsync($"/personas/{_room.Carla.Id}/desbloquear")).Expect(HttpStatusCode.Redirect);
        (await _room.Carla.PostAsync($"/mensajes/{chat}", ("Body", "Gracias"))).Expect(HttpStatusCode.Redirect);
    }

    [Fact]
    public async Task Office_hours_are_shown_before_writing()
    {
        (await _room.Bruno.PostAsync("/cuenta/horario", ("Hours.Enabled", "true"), ("Hours.From", "08:00"), ("Hours.To", "14:00"),
            ("Hours.Days", "0"), ("Hours.Days", "1"), ("Hours.Days", "2"), ("Hours.Days", "3"), ("Hours.Days", "4"))).Expect(HttpStatusCode.Redirect);
        var student = await new Person(_room.App, "Kenia", "Ruiz").RegisterAsync(code: _room.CodeOf(_room.OtherClassId));
        var chat = await OpenAsync(student, _room.Bruno);

        Assert.Contains("de lunes a viernes, de 8:00", (await student.GetAsync($"/mensajes/{chat}")).Text);
    }
}
