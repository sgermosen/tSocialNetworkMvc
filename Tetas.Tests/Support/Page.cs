using System.Net;
using System.Text.RegularExpressions;

namespace Tetas.Tests.Support;

public record Page(HttpStatusCode Status, string? Location, string Html, HttpResponseMessage Response)
{
    public string Text => WebUtility.HtmlDecode(Html);

    public string Main => Regex.Match(Text, "<main.*</main>", RegexOptions.Singleline).Value;

    public long Id => long.Parse(Regex.Match(Location ?? "", @"\d+").Value);

    public Page Expect(HttpStatusCode status)
    {
        Assert.True(Status == status, $"Se esperaba {status} y llegó {Status}: {Location} {Summary()}");
        return this;
    }

    public Page ExpectDenied()
    {
        Assert.True(Status is HttpStatusCode.NotFound or HttpStatusCode.Forbidden,
            $"Se esperaba un rechazo y llegó {Status}: {Location} {Summary()}");
        return this;
    }

    public Page ExpectDeniedOrSent()
    {
        return Status == HttpStatusCode.Redirect ? ExpectRedirect("http://localhost/error/403") : ExpectDenied();
    }

    public Page ExpectRedirect(string start)
    {
        Assert.True(Status == HttpStatusCode.Redirect && Location != null && Location.StartsWith(start),
            $"Se esperaba ir a {start} y llegó {Status}: {Location} {Summary()}");
        return this;
    }

    private string Summary()
    {
        var text = Regex.Replace(Regex.Replace(Text, "<[^>]+>", " "), @"\s+", " ").Trim();
        return text.Length > 400 ? text[..400] : text;
    }
}
