using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;

namespace Tetas.Tests.Support;

public class Person
{
    public const string Password = "Cuaderno#2026";

    private readonly TetasApp _app;
    private readonly HttpClient _client;
    private string? _token;

    public Person(TetasApp app, string name, string lastname)
    {
        _app = app;
        _client = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Name = name;
        Lastname = lastname;
        Email = $"persona-{Guid.NewGuid():N}@ejemplo.test";
    }

    public string Name { get; }

    public string Lastname { get; }

    public string Email { get; }

    public string Id => _app.Query(db => db.Users.Single(u => u.Email == Email).Id);

    public Person OnAnotherDevice()
    {
        return new Person(_app, this);
    }

    private Person(TetasApp app, Person same) : this(app, same.Name, same.Lastname)
    {
        Email = same.Email;
    }

    public async Task<Person> RegisterAsync(string kind = "Student", string? code = null)
    {
        (await TryRegisterAsync(kind, code)).Expect(HttpStatusCode.Redirect);
        return this;
    }

    public async Task<Page> TryRegisterAsync(string kind = "Student", string? code = null, string password = Password)
    {
        return await PostAsync("/registro", ("Kind", kind), ("FirstName", Name), ("LastName", Lastname),
            ("Email", Email), ("Password", password), ("AcceptTerms", "true"), ("Code", code));
    }

    public async Task<Page> LoginAsync(string password = Password, string? returnUrl = null)
    {
        return await PostAsync("/entrar", ("Email", Email), ("Password", password), ("ReturnUrl", returnUrl));
    }

    public async Task<Page> GetAsync(string path)
    {
        return await SendAsync(new HttpRequestMessage(HttpMethod.Get, path));
    }

    public async Task<Page> PostAsync(string path, params (string Name, string? Value)[] fields)
    {
        var values = fields.Where(f => f.Value != null).Select(f => new KeyValuePair<string, string>(f.Name, f.Value!))
            .Append(new KeyValuePair<string, string>("__RequestVerificationToken", await TokenAsync()));

        var page = await SendAsync(new HttpRequestMessage(HttpMethod.Post, path) { Content = new FormUrlEncodedContent(values) });
        if (path is "/entrar" or "/registro" or "/salir" or "/cuenta/eliminar" or "/cuenta/clave")
        {
            _token = null;
        }

        return page;
    }

    public async Task<Page> UploadAsync(string path, string fileName, byte[] bytes, params (string Name, string? Value)[] fields)
    {
        var form = new MultipartFormDataContent { { new StringContent(await TokenAsync()), "__RequestVerificationToken" } };
        foreach (var (name, value) in fields)
        {
            form.Add(new StringContent(value ?? ""), name);
        }

        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, path == "/cuenta/foto" ? "picture" : "archivos", fileName);
        return await SendAsync(new HttpRequestMessage(HttpMethod.Post, path) { Content = form });
    }

    public async Task<Page> SendAsync(HttpRequestMessage request)
    {
        var response = await _client.SendAsync(request);
        return new Page(response.StatusCode, response.Headers.Location?.OriginalString,
            await response.Content.ReadAsStringAsync(), response);
    }

    public async Task<byte[]> DownloadAsync(string path)
    {
        return await _client.GetByteArrayAsync(path);
    }

    private async Task<string> TokenAsync()
    {
        if (_token == null)
        {
            var page = await GetAsync("/privacidad");
            _token = Regex.Match(page.Html, "__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        }

        return _token;
    }
}
