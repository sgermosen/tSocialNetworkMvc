using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tetas.Tests.Support;

public record Reply(HttpStatusCode Status, string Text)
{
    public JsonElement Json => JsonDocument.Parse(Text).RootElement;

    public string Message => Json.GetProperty("message").GetString()!;

    public Reply Expect(HttpStatusCode status)
    {
        Assert.True(Status == status, $"Se esperaba {status} y llegó {Status}: {(Text.Length > 400 ? Text[..400] : Text)}");
        return this;
    }

    public Reply ExpectDenied()
    {
        Assert.True(Status is HttpStatusCode.NotFound or HttpStatusCode.Forbidden, $"Se esperaba un rechazo y llegó {Status}: {Text}");
        return this;
    }
}

public class Phone
{
    private readonly TetasApp _app;
    private readonly HttpClient _client;

    public Phone(TetasApp app)
    {
        _app = app;
        _client = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
    }

    public string? AccessToken { get; set; }

    public string? RefreshToken { get; set; }

    public static async Task<Phone> OfAsync(TetasApp app, Person person, string password = Person.Password)
    {
        var phone = new Phone(app);
        (await phone.LoginAsync(person.Email, password)).Expect(HttpStatusCode.OK);
        return phone;
    }

    public async Task<Reply> LoginAsync(string email, string password = Person.Password, string? code = null)
    {
        return Remember(await PostAsync("session", new { email, password, code }));
    }

    public Reply Remember(Reply reply)
    {
        if (reply.Status == HttpStatusCode.OK)
        {
            AccessToken = reply.Json.GetProperty("accessToken").GetString();
            RefreshToken = reply.Json.GetProperty("refreshToken").GetString();
        }

        return reply;
    }

    public Task<Reply> GetAsync(string path) => SendAsync(HttpMethod.Get, path);

    public Task<Reply> PostAsync(string path, object? body = null) => SendAsync(HttpMethod.Post, path, body == null ? null : JsonContent.Create(body));

    public Task<Reply> PutAsync(string path, object body) => SendAsync(HttpMethod.Put, path, JsonContent.Create(body));

    public Task<Reply> DeleteAsync(string path) => SendAsync(HttpMethod.Delete, path);

    public async Task<Reply> UploadAsync(string path, string? fileName, byte[]? bytes, params (string Name, string Value)[] fields)
    {
        var form = new MultipartFormDataContent();
        foreach (var (name, value) in fields)
        {
            form.Add(new StringContent(value), name);
        }

        if (bytes != null)
        {
            form.Add(new ByteArrayContent(bytes), path == "me/picture" ? "picture" : "files", fileName!);
        }

        return await SendAsync(HttpMethod.Post, path, form);
    }

    public async Task<Reply> SendAsync(HttpMethod method, string path, HttpContent? content = null)
    {
        var request = new HttpRequestMessage(method, path.StartsWith('/') ? path : $"/api/v1/{path}") { Content = content };
        if (AccessToken != null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
        }

        var response = await _client.SendAsync(request);
        return new Reply(response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    public async Task<HubConnection> ConnectAsync()
    {
        var hub = new HubConnectionBuilder()
            .WithUrl("http://localhost/hub", options =>
            {
                options.HttpMessageHandlerFactory = _ => _app.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;
                options.AccessTokenProvider = () => Task.FromResult(AccessToken);
            })
            .AddJsonProtocol(options =>
                options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)))
            .Build();
        await hub.StartAsync();
        return hub;
    }
}
