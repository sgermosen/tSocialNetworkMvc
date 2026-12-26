namespace Tetas.Web.Helpers
{
    using Microsoft.AspNetCore.Html;
    using System;
    using System.Text;
    using System.Text.Encodings.Web;
    using System.Text.RegularExpressions;
    using System.Text.Unicode;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Helpers;

    public static class TextHelper
    {
        private static readonly HtmlEncoder Encoder = HtmlEncoder.Create(UnicodeRanges.All);

        private static readonly Regex Links = new Regex(@"https?://[^\s<>""]+",
            RegexOptions.Compiled | RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(200));

        private static readonly Regex Spaces = new Regex(@"\s+", RegexOptions.Compiled);

        public static string Excerpt(string text, int length)
        {
            var line = Spaces.Replace(text ?? string.Empty, " ").Trim();
            if (line.Length <= length)
            {
                return line;
            }

            var end = char.IsHighSurrogate(line[length - 2]) ? length - 2 : length - 1;
            return line.Substring(0, end).TrimEnd() + "…";
        }

        public static IHtmlContent Rich(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return HtmlString.Empty;
            }

            var output = new StringBuilder();
            var position = 0;

            foreach (Match match in Links.Matches(text))
            {
                var url = match.Value.TrimEnd('.', ',', ';', ':', ')', ']', '!', '?');
                output.Append(Encoder.Encode(text.Substring(position, match.Index - position)));

                var safe = Encoder.Encode(url);
                output.Append($"<a href=\"{safe}\" target=\"_blank\" rel=\"noopener noreferrer nofollow\">{safe}</a>");
                position = match.Index + url.Length;
            }

            output.Append(Encoder.Encode(text.Substring(position)));
            return new HtmlString(output.ToString().Replace("&#xA;", "\n").Replace("&#xD;", ""));
        }

        public static string FileSize(long bytes)
        {
            if (bytes < 1024 * 1024)
            {
                return $"{Math.Max(1, bytes / 1024)} KB";
            }

            return $"{bytes / 1024d / 1024d:0.#} MB";
        }

        public static string Score(double? value)
        {
            return value == null ? "" : value.Value.ToString("0.##");
        }

        public static string Count(int value, string one, string many)
        {
            return $"{value} {(value == 1 ? one : many)}";
        }

        public static string Role(MemberType role)
        {
            return role switch
            {
                MemberType.Admin => "Docente",
                MemberType.Moderator => "Asistente",
                MemberType.Consultant => "Oyente",
                _ => "Estudiante"
            };
        }

        public static string Kind(PostKind kind)
        {
            return kind switch
            {
                PostKind.Announcement => "Aviso",
                PostKind.Material => "Material",
                PostKind.Question => "Pregunta",
                _ => null
            };
        }

        public static string Status(WorkStatus status)
        {
            return status switch
            {
                WorkStatus.Missing => "Atrasada",
                WorkStatus.Submitted => "Entregada",
                WorkStatus.SubmittedLate => "Entregada tarde",
                WorkStatus.Returned => "Por corregir",
                WorkStatus.Graded => "Calificada",
                _ => "Pendiente"
            };
        }

        public static (string Emoji, string Label) Reaction(ReactionType type)
        {
            return type switch
            {
                ReactionType.Love => ("❤️", "Me encanta"),
                ReactionType.Insightful => ("💡", "Me sirvió"),
                ReactionType.Celebrate => ("🎉", "¡Bravo!"),
                ReactionType.Curious => ("🤔", "Tengo dudas"),
                _ => ("👍", "Entendido")
            };
        }

        public static string OfficeDays(int days)
        {
            if (days == OfficeHours.WeekDays)
            {
                return "de lunes a viernes";
            }

            if (days == 127)
            {
                return "todos los días";
            }

            var names = new[] { "lun", "mar", "mié", "jue", "vie", "sáb", "dom" };
            var parts = new StringBuilder();
            for (var i = 0; i < names.Length; i++)
            {
                if ((days & (1 << i)) != 0)
                {
                    parts.Append(parts.Length == 0 ? names[i] : $", {names[i]}");
                }
            }

            return parts.ToString();
        }

        public static string OfficeSummary(Tetas.Domain.Entities.ApplicationUser user)
        {
            if (user == null || !user.OfficeHoursEnabled)
            {
                return null;
            }

            var from = DateTime.Today.AddMinutes(user.OfficeFrom).ToString("t").Replace('\u202f', '\u00a0').Replace(' ', '\u00a0');
            var to = DateTime.Today.AddMinutes(user.OfficeTo).ToString("t").Replace('\u202f', '\u00a0').Replace(' ', '\u00a0');
            return $"{OfficeDays(user.OfficeDays)}, de {from} a {to}";
        }
    }
}
