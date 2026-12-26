namespace Tetas.Common.ViewModels
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using Tetas.Domain.Helpers;

    public class ProfileModel
    {
        public PersonModel Person { get; set; }

        public AccountKind Kind { get; set; }

        public string NickName { get; set; }

       // [AllowHtml]
        [DataType(DataType.MultilineText)]
        public string Bio { get; set; }

        public DateTime CreatedAt { get; set; }

        public string OfficeHours { get; set; }

        public DateTime? OpensAt { get; set; }

        public List<GroupCardModel> SharedClasses { get; set; } = new List<GroupCardModel>();

        public bool IsMe { get; set; }

        public bool IsBlocked { get; set; }

        public bool CanMessage { get; set; }

        // public string FullName => $"{Name} {Lastname} ({NickName})";
    }

    public class ProfileForm
    {
        [Required(ErrorMessage = "Escribe tu nombre.")]
        [StringLength(50, ErrorMessage = "Usa menos de {1} caracteres.")]
        [Display(Name = "Nombre")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Escribe tu apellido.")]
        [StringLength(50, ErrorMessage = "Usa menos de {1} caracteres.")]
        [Display(Name = "Apellido")]
        public string Lastname { get; set; }

        [StringLength(50, ErrorMessage = "Usa menos de {1} caracteres.")]
        [Display(Name = "Cómo te dicen")]
        public string NickName { get; set; }

        [StringLength(500, ErrorMessage = "Usa menos de {1} caracteres.")]
        [Display(Name = "Sobre ti")]
        public string Bio { get; set; }

        [EnumDataType(typeof(AccountKind))]
        public AccountKind Kind { get; set; }
    }

    public class OfficeHoursForm : IValidatableObject
    {
        [Display(Name = "Usar horario de atención")]
        public bool Enabled { get; set; }

        [Required(ErrorMessage = "Elige a qué hora empiezas.")]
        [RegularExpression("^([01][0-9]|2[0-3]):[0-5][0-9]$", ErrorMessage = "Usa el formato 08:00.")]
        [Display(Name = "Desde")]
        public string From { get; set; } = "08:00";

        [Required(ErrorMessage = "Elige a qué hora terminas.")]
        [RegularExpression("^([01][0-9]|2[0-3]):[0-5][0-9]$", ErrorMessage = "Usa el formato 18:00.")]
        [Display(Name = "Hasta")]
        public string To { get; set; } = "18:00";

        public List<int> Days { get; set; } = new List<int>();

        public static int ToMinutes(string value)
        {
            return TimeSpan.TryParse(value, out var time) ? (int)time.TotalMinutes : 0;
        }

        public static string FromMinutes(int minutes)
        {
            return TimeSpan.FromMinutes(minutes).ToString(@"hh\:mm");
        }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!Enabled)
            {
                yield break;
            }

            if (ToMinutes(To) <= ToMinutes(From))
            {
                yield return new ValidationResult("La hora de cierre debe ser después de la de inicio.", new[] { nameof(To) });
            }

            if (Days == null || Days.Count == 0)
            {
                yield return new ValidationResult("Elige al menos un día.", new[] { nameof(Days) });
            }
        }
    }

    public class DeleteAccountForm
    {
        [Required(ErrorMessage = "Escribe tu contraseña para confirmar.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Password { get; set; }
    }

    public class AccountPage
    {
        public PersonModel Person { get; set; }

        public string Email { get; set; }

        public bool EmailConfirmed { get; set; }

        public bool CanSendMail { get; set; }

        public ProfileForm Profile { get; set; }

        public OfficeHoursForm Hours { get; set; }

        public string ZoneId { get; set; }

        public List<PersonModel> Blocked { get; set; } = new List<PersonModel>();
    }
}
