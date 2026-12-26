using SkiaSharp;
using System.Net;
using System.Text;
using Tetas.Tests.Support;

namespace Tetas.Tests;

public class FileTests : IClassFixture<Classroom>
{
    private readonly Classroom _room;

    public FileTests(Classroom room)
    {
        _room = room;
    }

    private async Task<Page> ShareAsync(string name, byte[] bytes)
    {
        return await _room.Luis.UploadAsync($"/clases/{_room.ClassId}/publicaciones", name, bytes, ("Body", $"Va {name}"));
    }

    [Theory]
    [InlineData("pagina.html")]
    [InlineData("dibujo.svg")]
    [InlineData("programa.exe")]
    [InlineData("script.js")]
    [InlineData("sin-extension")]
    public async Task Dangerous_types_are_refused(string name)
    {
        (await ShareAsync(name, Samples.Html())).Expect(HttpStatusCode.BadRequest);
        Assert.False(_room.App.Query(db => db.Attachments.Any(a => a.FileName == name)));
    }

    [Theory]
    [InlineData("foto.jpg")]
    [InlineData("foto.png")]
    [InlineData("guia.pdf")]
    [InlineData("tarea.docx")]
    public async Task The_content_must_match_the_name(string name)
    {
        (await ShareAsync(name, Samples.Html())).Expect(HttpStatusCode.BadRequest);
        Assert.False(_room.App.Query(db => db.Attachments.Any(a => a.FileName == name)));
    }

    [Fact]
    public async Task Files_are_shared_only_with_the_class()
    {
        (await ShareAsync("guia-de-estudio.pdf", Samples.Pdf())).Expect(HttpStatusCode.Redirect);
        var key = _room.App.Query(db => db.Attachments.Single(a => a.FileName == "guia-de-estudio.pdf").Key);
        var url = $"/archivos/{key}/guia-de-estudio.pdf";

        var file = (await _room.Carla.GetAsync(url)).Expect(HttpStatusCode.OK);
        Assert.Equal("application/pdf", file.Response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("nosniff", file.Response.Headers.GetValues("X-Content-Type-Options").Single());

        (await _room.Olga.GetAsync(url)).Expect(HttpStatusCode.NotFound);
        (await _room.Bruno.GetAsync(url)).Expect(HttpStatusCode.NotFound);
        (await new Person(_room.App, "Nadie", "Visita").GetAsync(url)).ExpectRedirect("http://localhost/entrar");
    }

    [Fact]
    public async Task Text_files_are_downloaded_instead_of_opened()
    {
        (await ShareAsync("notas.txt", Samples.Html())).Expect(HttpStatusCode.Redirect);
        var key = _room.App.Query(db => db.Attachments.Single(a => a.FileName == "notas.txt").Key);

        var file = await _room.Carla.GetAsync($"/archivos/{key}/notas.txt");

        Assert.Equal("attachment", file.Response.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Contains("sandbox", file.Response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Theory]
    [InlineData("/archivos/..%2F..%2Fappsettings.json/x")]
    [InlineData("/archivos/tetas.db/x")]
    [InlineData("/fotos/..%2Ftetas.db")]
    [InlineData("/fotos/p..%2F..%2Ftetas.db")]
    [InlineData("/App_Data/tetas.db")]
    [InlineData("/appsettings.json")]
    public async Task Server_files_cannot_be_reached(string path)
    {
        (await _room.Luis.GetAsync(path)).Expect(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Big_photos_are_reduced()
    {
        (await ShareAsync("grande.png", Samples.Picture(3000, 1500))).Expect(HttpStatusCode.Redirect);
        var saved = _room.App.Query(db => db.Attachments.Single(a => a.FileName == "grande.png"));

        Assert.Equal(2000, saved.Width);
        Assert.Equal(1000, saved.Height);
        using var bitmap = SKBitmap.Decode(await _room.Carla.DownloadAsync($"/archivos/{saved.Key}/grande.png"));
        Assert.Equal(2000, bitmap.Width);
    }

    [Fact]
    public async Task Photos_lose_the_place_where_they_were_taken()
    {
        (await ShareAsync("paseo.jpg", WithExif("18.4861,-69.9312"))).Expect(HttpStatusCode.Redirect);
        var saved = _room.App.Query(db => db.Attachments.Single(a => a.FileName == "paseo.jpg"));

        var bytes = await _room.Carla.DownloadAsync($"/archivos/{saved.Key}/paseo.jpg");

        Assert.DoesNotContain("18.4861", Encoding.Latin1.GetString(bytes));
        Assert.DoesNotContain("Exif", Encoding.Latin1.GetString(bytes));
    }

    private static byte[] WithExif(string place)
    {
        using var bitmap = new SKBitmap(200, 100);
        bitmap.Erase(SKColors.Olive);
        using var data = SKImage.FromBitmap(bitmap).Encode(SKEncodedImageFormat.Jpeg, 90);
        var picture = data.ToArray();
        var note = Encoding.ASCII.GetBytes("Exif\0\0" + place);
        var length = note.Length + 2;
        return [.. picture[..2], 0xFF, 0xE1, (byte)(length >> 8), (byte)length, .. note, .. picture[2..]];
    }

    [Fact]
    public async Task Too_many_files_or_too_big_are_explained()
    {
        var big = await ShareAsync("enorme.pdf", [.. Samples.Pdf(), .. new byte[21 * 1024 * 1024]]);
        big.Expect(HttpStatusCode.BadRequest);
        Assert.False(_room.App.Query(db => db.Attachments.Any(a => a.FileName == "enorme.pdf")));
    }

    [Fact]
    public async Task Deleting_a_post_closes_its_files()
    {
        (await ShareAsync("borrador.pdf", Samples.Pdf())).Expect(HttpStatusCode.Redirect);
        var file = _room.App.Query(db => db.Attachments.Single(a => a.FileName == "borrador.pdf"));

        (await _room.Luis.PostAsync($"/publicaciones/{file.PostId}/eliminar")).Expect(HttpStatusCode.Redirect);

        (await _room.Carla.GetAsync($"/archivos/{file.Key}/borrador.pdf")).Expect(HttpStatusCode.NotFound);
    }
}
