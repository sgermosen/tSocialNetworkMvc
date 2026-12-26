using System.Net;
using System.Text.RegularExpressions;
using Tetas.Tests.Support;

namespace Tetas.Tests;

public class AccountTests : IClassFixture<Classroom>
{
    private readonly Classroom _room;

    public AccountTests(Classroom room)
    {
        _room = room;
    }

    private Person NewPerson(string name = "Pedro")
    {
        return new Person(_room.App, name, "Matos");
    }

    [Fact]
    public async Task Registering_with_a_code_ends_inside_the_class()
    {
        var pedro = NewPerson();

        (await pedro.TryRegisterAsync(code: _room.Code.ToLowerInvariant())).ExpectRedirect($"/clases/{_room.ClassId}");
        (await pedro.GetAsync($"/clases/{_room.ClassId}")).Expect(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("12345678", "fácil de adivinar")]
    [InlineData("Pedro12345", "No uses tu nombre")]
    [InlineData("corta1", "8 caracteres")]
    [InlineData("sinnumeros", "número")]
    public async Task Weak_passwords_are_explained(string password, string reason)
    {
        var pedro = NewPerson();
        var page = (await pedro.TryRegisterAsync(password: password)).Expect(HttpStatusCode.OK);

        Assert.Contains(reason, page.Text);
        Assert.False(_room.App.Query(db => db.Users.Any(u => u.Email == pedro.Email)));
    }

    [Fact]
    public async Task A_mistake_is_read_together_with_its_field()
    {
        var page = (await NewPerson().TryRegisterAsync(password: "corta1")).Expect(HttpStatusCode.OK);

        var field = Regex.Match(page.Text, "<input[^>]*id=\"Password\"[^>]*>").Value;
        Assert.Contains("aria-invalid=\"true\"", field);
        Assert.Contains("aria-describedby=\"password-hint Password-error\"", field);
        Assert.Matches("id=\"Password-error\"[^>]*>[^<]*8 caracteres", page.Text);
        Assert.DoesNotContain("aria-invalid", Regex.Match(page.Text, "<input[^>]*id=\"Email\"[^>]*>").Value);
    }

    [Theory]
    [InlineData("https://sitio.malo/robar")]
    [InlineData("//sitio.malo")]
    [InlineData("/\\sitio.malo")]
    [InlineData("javascript:alert(1)")]
    public async Task Signing_in_never_leaves_the_site(string returnUrl)
    {
        var pedro = await NewPerson().RegisterAsync();

        var page = await pedro.OnAnotherDevice().LoginAsync(returnUrl: returnUrl);

        Assert.Equal("/", page.ExpectRedirect("/").Location);
        Assert.Equal("/avisos", (await pedro.GetAsync($"/avisos/1?a={Uri.EscapeDataString(returnUrl)}")).Location);
    }

    [Fact]
    public async Task Signing_in_returns_to_the_page_that_was_asked_for()
    {
        var pedro = await NewPerson().RegisterAsync();

        var asked = await pedro.OnAnotherDevice().GetAsync("/cuenta");
        Assert.Contains("returnUrl=%2Fcuenta", asked.ExpectRedirect("http://localhost/entrar").Location);
        (await pedro.OnAnotherDevice().LoginAsync(returnUrl: "/cuenta")).ExpectRedirect("/cuenta");
    }

    [Fact]
    public async Task Five_wrong_passwords_lock_the_account()
    {
        var pedro = await NewPerson().RegisterAsync();
        var thief = pedro.OnAnotherDevice();

        for (var i = 0; i < 5; i++)
        {
            (await thief.LoginAsync("Equivocada#1")).Expect(HttpStatusCode.OK);
        }

        Assert.Contains("demasiados intentos", (await thief.LoginAsync()).Expect(HttpStatusCode.OK).Text);
        (await pedro.GetAsync("/cuenta")).Expect(HttpStatusCode.OK);
    }

    [Fact]
    public async Task The_same_answer_is_given_for_unknown_emails()
    {
        var pedro = await NewPerson().RegisterAsync();
        var known = await NewPerson().PostAsync("/olvide-mi-clave", ("Email", pedro.Email));
        var unknown = await NewPerson().PostAsync("/olvide-mi-clave", ("Email", "nadie@ejemplo.test"));

        Assert.Equal(known.Main.Replace(pedro.Email, ""), unknown.Main.Replace("nadie@ejemplo.test", ""));
        Assert.DoesNotContain(_room.App.Mailbox.Mails, m => m.To == "nadie@ejemplo.test");

        var wrong = await pedro.OnAnotherDevice().LoginAsync("Equivocada#1");
        var missing = await NewPerson().LoginAsync();
        Assert.Contains("El correo o la contraseña no coinciden", wrong.Text);
        Assert.Contains("El correo o la contraseña no coinciden", missing.Text);
    }

    [Fact]
    public async Task Recovering_the_password_unlocks_the_account_and_closes_other_sessions()
    {
        var pedro = await NewPerson().RegisterAsync();
        var visitor = pedro.OnAnotherDevice();
        for (var i = 0; i < 6; i++)
        {
            await visitor.LoginAsync("Equivocada#1");
        }

        await visitor.PostAsync("/olvide-mi-clave", ("Email", pedro.Email));
        var link = new Uri(_room.App.Mailbox.Last(pedro.Email, "Cambia tu contraseña").Url);
        var token = System.Web.HttpUtility.ParseQueryString(link.Query)["token"];
        (string, string?)[] fields = [("Email", pedro.Email), ("Token", token), ("Password", "Pizarra#2027"), ("Confirm", "Pizarra#2027")];

        (await visitor.PostAsync("/restablecer", fields)).ExpectRedirect("/entrar");
        (await visitor.LoginAsync("Pizarra#2027")).ExpectRedirect("/");
        (await visitor.PostAsync("/restablecer", fields)).Expect(HttpStatusCode.OK);
        (await pedro.OnAnotherDevice().LoginAsync()).Expect(HttpStatusCode.OK);
    }

    [Fact]
    public async Task The_links_of_the_emails_use_the_configured_address()
    {
        var pedro = await NewPerson().RegisterAsync();
        var request = new HttpRequestMessage(HttpMethod.Get, "/privacidad");
        request.Headers.Host = "sitio.malo";
        await pedro.SendAsync(request);

        Assert.StartsWith("http://localhost/confirmar-correo", _room.App.Mailbox.Last(pedro.Email, "Confirma tu correo").Url);
    }

    [Fact]
    public async Task Confirming_the_email_needs_the_link_of_that_account()
    {
        var pedro = await NewPerson().RegisterAsync();
        var maria = await NewPerson("María").RegisterAsync();
        var link = new Uri(_room.App.Mailbox.Last(maria.Email, "Confirma tu correo").Url).PathAndQuery;

        await pedro.GetAsync(link.Replace(maria.Id, pedro.Id));
        Assert.False(_room.App.Query(db => db.Users.Single(u => u.Email == pedro.Email).EmailConfirmed));

        await maria.GetAsync(link);
        Assert.True(_room.App.Query(db => db.Users.Single(u => u.Email == maria.Email).EmailConfirmed));
    }

    [Fact]
    public async Task Changing_the_password_asks_for_the_current_one()
    {
        var pedro = await NewPerson().RegisterAsync();

        var wrong = await pedro.PostAsync("/cuenta/clave", ("OldPassword", "Equivocada#1"), ("NewPassword", "Pizarra#2027"), ("Confirm", "Pizarra#2027"));
        wrong.Expect(HttpStatusCode.OK);
        (await pedro.OnAnotherDevice().LoginAsync()).ExpectRedirect("/");

        (await pedro.PostAsync("/cuenta/clave", ("OldPassword", Person.Password), ("NewPassword", "Pizarra#2027"), ("Confirm", "Pizarra#2027")))
            .ExpectRedirect("/cuenta");
        (await pedro.OnAnotherDevice().LoginAsync()).Expect(HttpStatusCode.OK);
        (await pedro.GetAsync("/cuenta")).Expect(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Anyone_can_read_how_to_delete_an_account()
    {
        var visitor = NewPerson();

        var page = (await visitor.GetAsync("/cuenta/eliminar")).Expect(HttpStatusCode.OK);

        Assert.Contains("Elimina tu cuenta de Tetas", page.Text);
        Assert.Contains("/entrar?returnUrl=%2Fcuenta%2Feliminar", page.Html);
        Assert.DoesNotContain("name=\"Password\"", page.Html);
        (await visitor.PostAsync("/cuenta/eliminar", ("Password", Person.Password))).ExpectRedirect("http://localhost/entrar");
    }

    [Fact]
    public async Task Deleting_the_account_removes_the_person()
    {
        var pedro = await NewPerson("Teodoro").RegisterAsync(code: _room.Code);
        await _room.PublishAsync(pedro, "Un recuerdo de Teodoro");
        (await pedro.UploadAsync("/cuenta/foto", "yo.png", Samples.Picture(), [])).Expect(HttpStatusCode.Redirect);
        var id = pedro.Id;
        var email = pedro.Email;

        (await pedro.PostAsync("/cuenta/eliminar", ("Password", "Equivocada#1"))).Expect(HttpStatusCode.OK);
        Assert.True(_room.App.Query(db => db.Users.Any(u => u.Email == email)));

        (await pedro.PostAsync("/cuenta/eliminar", ("Password", Person.Password))).ExpectRedirect("/");

        (await pedro.GetAsync("/cuenta")).ExpectRedirect("http://localhost/entrar");
        (await pedro.OnAnotherDevice().LoginAsync()).Expect(HttpStatusCode.OK);
        Assert.DoesNotContain("Teodoro", (await _room.Ana.GetAsync($"/clases/{_room.ClassId}")).Text);
        Assert.DoesNotContain("Teodoro", (await _room.Ana.GetAsync($"/clases/{_room.ClassId}/personas")).Text);
        _room.App.Query(db =>
        {
            var user = db.Users.Single(u => u.Id == id);
            Assert.True(user.Closed);
            Assert.Null(user.PasswordHash);
            Assert.Null(user.PictureUrl);
            Assert.NotEqual(email, user.Email);
            Assert.False(db.GroupMembers.Any(m => m.UserId == id));
            return true;
        });
        await NewPerson("Teodoro").RegisterAsync();
    }
}
