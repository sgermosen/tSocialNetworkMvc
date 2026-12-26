namespace Tetas.Web.Helpers
{
    using Microsoft.AspNetCore.Http;
    using Microsoft.Extensions.Options;
    using System;
    using System.Globalization;
    using Tetas.Domain.Helpers;

    public class UserClock : IUserClock
    {
        public const string Cookie = "tz";

        private readonly TimeZoneInfo _zone;

        public UserClock(IHttpContextAccessor accessor, IOptions<BrandOptions> brand)
        {
            var requested = accessor.HttpContext?.Request.Cookies[Cookie];
            _zone = OfficeHours.FindZone(requested, brand.Value.TimeZone);
        }

        public string ZoneId => _zone.Id;

        public DateTime Now => ToLocal(DateTime.UtcNow);

        public DateTime ToLocal(DateTime utc)
        {
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), _zone);
        }

        public DateTime? ToUtc(DateTime? local)
        {
            if (local == null)
            {
                return null;
            }

            var value = DateTime.SpecifyKind(local.Value, DateTimeKind.Unspecified);
            if (_zone.IsInvalidTime(value))
            {
                value = value.AddHours(1);
            }

            return TimeZoneInfo.ConvertTimeToUtc(value, _zone);
        }

        public string Ago(DateTime utc)
        {
            var elapsed = DateTime.UtcNow - DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            if (elapsed.TotalMinutes < 1)
            {
                return "ahora";
            }

            if (elapsed.TotalMinutes < 60)
            {
                return $"hace {(int)elapsed.TotalMinutes} min";
            }

            var local = ToLocal(utc);
            if (local.Date == Now.Date)
            {
                return $"hace {(int)elapsed.TotalHours} h";
            }

            return local.Date == Now.Date.AddDays(-1) ? "ayer" : ShortDay(local);
        }

        public string When(DateTime utc)
        {
            var local = ToLocal(utc);
            var days = (local.Date - Now.Date).Days;
            var day = days switch
            {
                0 => "hoy",
                1 => "mañana",
                -1 => "ayer",
                _ => ShortDay(local)
            };

            return $"{day}, {Clean(local.ToString("t", CultureInfo.CurrentCulture))}";
        }

        public string Opening(DateTime utc)
        {
            var local = ToLocal(utc);
            var day = (local.Date - Now.Date).Days switch
            {
                0 => "hoy",
                1 => "mañana",
                _ => $"el {local.ToString("dddd", CultureInfo.CurrentCulture)}"
            };
            var time = Time(utc);

            return $"{day} a {(time.StartsWith("1:", StringComparison.Ordinal) ? "la" : "las")} {time}";
        }

        public string Day(DateTime utc)
        {
            var local = ToLocal(utc);
            var days = (local.Date - Now.Date).Days;
            return days switch
            {
                0 => "Hoy",
                -1 => "Ayer",
                1 => "Mañana",
                _ => Capital(local.ToString(local.Year == Now.Year ? "dddd d 'de' MMMM" : "d 'de' MMMM 'de' yyyy", CultureInfo.CurrentCulture))
            };
        }

        public string Time(DateTime utc)
        {
            return Clean(ToLocal(utc).ToString("t", CultureInfo.CurrentCulture));
        }

        public string Input(DateTime? utc)
        {
            return utc == null ? null : ToLocal(utc.Value).ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
        }

        public string Iso(DateTime utc)
        {
            return DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        }

        private string ShortDay(DateTime local)
        {
            var format = local.Year == Now.Year ? "ddd d MMM" : "d MMM yyyy";
            return local.ToString(format, CultureInfo.CurrentCulture).Replace(".", "");
        }

        private static string Clean(string time)
        {
            return time.Replace('\u202f', '\u00a0').Replace(' ', '\u00a0');
        }

        public static string Capital(string text)
        {
            return string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0]) + text.Substring(1);
        }
    }
}
