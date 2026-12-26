using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using Tetas.Tests.Support;
using Tetas.Web;

namespace Tetas.Tests;

public class StartupTests
{
    private static string? Start(params (string Key, string Value)[] settings)
    {
        var folder = Path.Combine(Path.GetTempPath(), $"tetas-{Guid.NewGuid():N}");
        using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("ConnectionStrings:SqliteCnn", $"Data Source={Path.Combine(folder, "tetas.db")}");
            builder.UseSetting("DataProtection:Path", Path.Combine(folder, "llaves"));
            builder.UseSetting("Push:KeyPath", Path.Combine(folder, "avisos.key"));
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }
        });

        try
        {
            app.CreateClient().Dispose();
            return null;
        }
        catch (InvalidOperationException ex)
        {
            return ex.Message;
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }
    }

    [Fact]
    public void Production_does_not_start_without_its_own_key_and_address()
    {
        var key = new string('k', 40);

        Assert.Contains("Tokens:Key", Start(("Brand:UrlBase", "https://ejemplo.test")));
        Assert.Contains("Tokens:Key", Start(("Brand:UrlBase", "https://ejemplo.test"), ("Tokens:Key", "corta")));
        Assert.Contains("Brand:UrlBase", Start(("Tokens:Key", key)));
        Assert.Contains("Brand:UrlBase", Start(("Tokens:Key", key), ("Brand:UrlBase", "ejemplo")));
        Assert.Null(Start(("Tokens:Key", key), ("Brand:UrlBase", "https://ejemplo.test")));
    }

    [Fact]
    public async Task Trying_too_often_has_to_wait()
    {
        using var app = new TetasApp();
        app.Settings["Limits:Access"] = "5";
        app.Settings["Limits:Codes"] = "5";
        var thief = new Person(app, "Ladrón", "Rápido");

        for (var i = 0; i < 5; i++)
        {
            (await thief.LoginAsync("Equivocada#1")).Expect(HttpStatusCode.OK);
            (await thief.GetAsync($"/unirse/ABCDE{i}")).Expect(HttpStatusCode.OK);
        }

        var page = (await thief.LoginAsync("Equivocada#1")).Expect(HttpStatusCode.TooManyRequests);
        Assert.Equal("60", page.Response.Headers.GetValues("Retry-After").Single());
        Assert.Contains("Vas muy rápido", page.Text);
        (await thief.GetAsync("/unirse/ABCDE9")).Expect(HttpStatusCode.TooManyRequests);
        (await thief.GetAsync("/privacidad")).Expect(HttpStatusCode.OK);
    }

    [Fact]
    public async Task A_monitor_can_tell_if_the_site_is_working()
    {
        using var app = new TetasApp();
        var monitor = new Person(app, "Monitor", "Externo");

        Assert.Equal("Healthy", (await monitor.GetAsync("/salud")).Expect(HttpStatusCode.OK).Text);

        app.Query(db => db.Database.EnsureDeleted());
        Assert.Equal("Unhealthy", (await monitor.GetAsync("/salud")).Expect(HttpStatusCode.ServiceUnavailable).Text);
    }

    [Theory]
    [InlineData("/", HttpStatusCode.OK)]
    [InlineData("/privacidad", HttpStatusCode.OK)]
    [InlineData("/salud", HttpStatusCode.OK)]
    [InlineData("/clases", HttpStatusCode.Redirect)]
    [InlineData("/no-existe", HttpStatusCode.NotFound)]
    public async Task Links_can_be_checked_without_downloading_the_page(string path, HttpStatusCode expected)
    {
        using var app = new TetasApp();
        using var visitor = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var answer = await visitor.SendAsync(new HttpRequestMessage(HttpMethod.Head, path));

        Assert.Equal(expected, answer.StatusCode);
        Assert.Empty(await answer.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task The_site_uses_the_name_you_give_it()
    {
        using var app = new TetasApp();
        app.Settings["Brand:Name"] = "Mi Aula";
        var visitor = new Person(app, "Visita", "Curiosa");

        foreach (var path in new[] { "/", "/registro", "/entrar", "/privacidad", "/terminos", "/app.webmanifest" })
        {
            var page = (await visitor.GetAsync(path)).Expect(HttpStatusCode.OK);
            Assert.Contains("Mi Aula", page.Text);
            Assert.DoesNotContain("Tetas", page.Text);
        }

        Assert.Matches(@"© \d{4} Mi Aula", (await visitor.GetAsync("/privacidad")).Text);
    }
}
