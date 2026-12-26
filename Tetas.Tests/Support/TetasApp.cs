using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Security.Cryptography;
using Tetas.Infraestructure;
using Tetas.Web;
using Tetas.Web.Helpers;
using Tetas.Web.Services.Push;

namespace Tetas.Tests.Support;

public class TetasApp : WebApplicationFactory<Program>
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"tetas-{Guid.NewGuid():N}");
    private readonly string? _sqlServer = Environment.GetEnvironmentVariable("TETAS_TEST_SQLSERVER");
    private bool _closed;

    public TetasApp()
    {
        Settings = new Dictionary<string, string>
        {
            ["DatabaseProvider"] = "Sqlite",
            ["ConnectionStrings:SqliteCnn"] = $"Data Source={Path.Combine(_folder, "tetas.db")}",
            ["Storage:Path"] = Path.Combine(_folder, "archivos"),
            ["DataProtection:Path"] = Path.Combine(_folder, "llaves"),
            ["Push:KeyPath"] = Path.Combine(_folder, "avisos.key"),
            ["Push:DelaySeconds"] = "0",
            ["Tokens:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)),
            ["Limits:Access"] = "0",
            ["Limits:Sensitive"] = "0",
            ["Limits:Codes"] = "0",
            ["Limits:General"] = "0",
            ["Logging:LogLevel:Default"] = "None"
        };

        if (!string.IsNullOrEmpty(_sqlServer))
        {
            Settings["DatabaseProvider"] = "SqlServer";
            Settings["ConnectionStrings:sGDatabaseCnn"] = $"{_sqlServer};Database=Tetas_{Guid.NewGuid():N}";
        }
    }

    public Dictionary<string, string> Settings { get; }

    public Mailbox Mailbox { get; } = new();

    public PushOffice PushOffice { get; } = new();

    public string FilesFolder => Settings["Storage:Path"];

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        foreach (var (key, value) in Settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IMailHelper>();
            services.AddSingleton<IMailHelper>(Mailbox);
            services.AddHttpClient(BrowserPushSender.ClientName).ConfigurePrimaryHttpMessageHandler(() => PushOffice);
        });
    }

    public T Query<T>(Func<ApplicationDbContext, T> query)
    {
        using var scope = Services.CreateScope();
        return query(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    public void Change(Action<ApplicationDbContext> change)
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        change(context);
        context.SaveChanges();
    }

    protected override void Dispose(bool disposing)
    {
        if (_closed || !disposing)
        {
            base.Dispose(disposing);
            return;
        }

        _closed = true;
        if (!string.IsNullOrEmpty(_sqlServer))
        {
            Query(db => db.Database.EnsureDeleted());
        }

        base.Dispose(true);

        if (Directory.Exists(_folder))
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Directory.Delete(_folder, true);
        }
    }
}
