using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Text.Encodings.Web;
using Tetas.Domain.Entities;
using Tetas.Domain.Helpers;
using Tetas.Web.Helpers;

namespace Tetas.Tests;

public class RulesTests
{
    private static ApplicationUser Teacher(int days = OfficeHours.WeekDays, string zone = "America/Santo_Domingo")
    {
        return new ApplicationUser { OfficeHoursEnabled = true, OfficeFrom = 8 * 60, OfficeTo = 14 * 60, OfficeDays = days, TimeZoneId = zone };
    }

    private static DateTime Utc(int day, int hour, int minute = 0)
    {
        return new DateTime(2026, 3, day, hour, minute, 0, DateTimeKind.Utc);
    }

    [Theory]
    [InlineData(2, 12, 0, true)]
    [InlineData(2, 11, 59, false)]
    [InlineData(2, 17, 59, true)]
    [InlineData(2, 18, 0, false)]
    [InlineData(1, 15, 0, false)]
    [InlineData(7, 15, 0, false)]
    public void Office_hours_follow_the_clock_of_the_teacher(int day, int hour, int minute, bool open)
    {
        Assert.Equal(open, OfficeHours.IsOpen(Teacher(), Utc(day, hour, minute)));
    }

    [Fact]
    public void After_friday_comes_monday()
    {
        Assert.Equal(Utc(9, 12), OfficeHours.NextOpening(Teacher(), Utc(6, 19)));
        Assert.Equal(Utc(3, 12), OfficeHours.NextOpening(Teacher(), Utc(2, 23)));
        Assert.Null(OfficeHours.NextOpening(Teacher(), Utc(2, 13)));
        Assert.Null(OfficeHours.NextOpening(new ApplicationUser(), Utc(1, 3)));
    }

    [Fact]
    public void The_weekend_is_part_of_the_break()
    {
        Assert.Equal((Utc(6, 18), Utc(9, 12)), OfficeHours.LastBreak(Teacher(), Utc(9, 12, 5)));
        Assert.Equal((Utc(2, 18), Utc(3, 12)), OfficeHours.LastBreak(Teacher(), Utc(3, 17)));
        Assert.Equal((Utc(2, 18), Utc(9, 12)), OfficeHours.LastBreak(Teacher(1), Utc(9, 13)));
        Assert.Null(OfficeHours.LastBreak(Teacher(), Utc(9, 11)));
        Assert.Null(OfficeHours.LastBreak(new ApplicationUser(), Utc(9, 13)));
    }

    [Fact]
    public void The_opening_is_said_the_way_people_speak()
    {
        CultureInfo.CurrentCulture = new CultureInfo("es-DO");
        var clock = new UserClock(new HttpContextAccessor(), Options.Create(new BrandOptions()));
        string Opening(int days, int hour) => clock.Opening(clock.ToUtc(clock.Now.Date.AddDays(days).AddHours(hour))!.Value).Replace('\u00a0', ' ');

        Assert.Equal("hoy a las 8:00 a. m.", Opening(0, 8));
        Assert.Equal("mañana a la 1:00 p. m.", Opening(1, 13));
        Assert.Matches("^el [a-záé]+ a las 11:00 a. m.$", Opening(3, 11));
    }

    [Fact]
    public void An_opening_inside_the_clock_change_is_moved()
    {
        var teacher = Teacher(127, "America/New_York");
        teacher.OfficeFrom = 2 * 60 + 30;

        Assert.Equal(Utc(8, 7, 30), OfficeHours.NextOpening(teacher, Utc(8, 5)));
    }

    [Theory]
    [InlineData("Eres una puta", true)]
    [InlineData("PÚTA!!!", true)]
    [InlineData("puuuuta", true)]
    [InlineData("m1erd@", true)]
    [InlineData("¡Coño!", true)]
    [InlineData("El volumen del cono", false)]
    [InlineData("La computadora disputa el cálculo", false)]
    [InlineData("Níger y Nigeria", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_whole_insults_are_rejected(string? text, bool rejected)
    {
        var settings = new ConfigurationBuilder().AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json")).Build();

        Assert.Equal(rejected, new WordFilter(settings).Rejects(text));
    }

    [Fact]
    public void Links_are_clickable_and_everything_else_is_text()
    {
        var html = Write(TextHelper.Rich("Mira https://ejemplo.test/a?b=1&c=2. <b>No</b> javascript:alert(1)\n\"fin\""));

        Assert.Contains("<a href=\"https://ejemplo.test/a?b=1&amp;c=2\" target=\"_blank\" rel=\"noopener noreferrer nofollow\">", html);
        Assert.Contains("</a>. &lt;b&gt;No&lt;/b&gt; javascript:alert(1)\n&quot;fin&quot;", html);
        Assert.Single(html.Split("<a "), part => part.StartsWith("href="));
    }

    private static string Write(IHtmlContent content)
    {
        using var writer = new StringWriter();
        content.WriteTo(writer, HtmlEncoder.Default);
        return writer.ToString();
    }
}
