namespace Tetas.Web.Helpers
{
    using Microsoft.Extensions.Configuration;
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;

    public class WordFilter
    {
        public const string Message = "Eso tiene palabras que no se permiten aquí. Cámbialas y vuelve a intentarlo.";

        private const char Tilde = '\u0303';

        private static readonly Regex Words = new Regex(@"[\p{L}\p{M}\p{Nd}@$]+", RegexOptions.Compiled);

        private static readonly Regex Stretched = new Regex(@"(.)\1{2,}", RegexOptions.Compiled);

        private readonly HashSet<string> _blocked;

        public WordFilter(IConfiguration configuration)
        {
            var words = configuration.GetSection("Community:BlockedWords").Get<string[]>() ?? Array.Empty<string>();
            _blocked = words.Select(Simplify).ToHashSet();
        }

        public bool Rejects(params string[] texts)
        {
            return texts.Where(t => !string.IsNullOrEmpty(t))
                .SelectMany(t => Words.Matches(t))
                .Any(m => _blocked.Contains(Simplify(m.Value)));
        }

        private static string Simplify(string word)
        {
            var letters = new StringBuilder();
            foreach (var letter in word.ToLowerInvariant().Normalize(NormalizationForm.FormD))
            {
                if (letter == Tilde || CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark)
                {
                    letters.Append(letter switch
                    {
                        '0' => 'o',
                        '1' => 'i',
                        '3' => 'e',
                        '4' or '@' => 'a',
                        '5' or '$' => 's',
                        _ => letter
                    });
                }
            }

            return Stretched.Replace(letters.ToString(), "$1");
        }
    }
}
