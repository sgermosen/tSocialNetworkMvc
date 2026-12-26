namespace Tetas.Common.ViewModels
{
    using System.Linq;
    using System.Text.Json.Serialization;
    using Tetas.Domain.Entities;

    public class PersonModel
    {
        public string Id { get; set; }

        [JsonIgnore]
        public string FirstName { get; set; }

        [JsonIgnore]
        public string LastName { get; set; }

        public string PictureUrl { get; set; }

        public string Name => $"{FirstName} {LastName}".Trim();

        public string Initials
        {
            get {
                var letters = new[] { FirstName, LastName }
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Select(x => char.ToUpperInvariant(x.Trim()[0]))
                    .ToArray();

                return letters.Length == 0 ? "?" : new string(letters);
            }
        }

        public int Tone => string.IsNullOrEmpty(Id) ? 0 : Id.Sum(x => x) % 8;

        public static PersonModel From(ApplicationUser user)
        {
            if (user == null)
            {
                return null;
            }

            return new PersonModel
            {
                Id = user.Id,
                FirstName = user.Name,
                LastName = user.Lastname,
                PictureUrl = user.PictureUrl
            };
        }
    }
}
