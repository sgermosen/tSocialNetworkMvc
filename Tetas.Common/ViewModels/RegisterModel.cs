namespace Tetas.Common.ViewModels
{
    using System.ComponentModel.DataAnnotations;
    using Tetas.Domain.Helpers;

    public class RegisterModel
    {
        [Required(ErrorMessage = "Dinos si eres docente o estudiante.")]
        [EnumDataType(typeof(AccountKind), ErrorMessage = "Dinos si eres docente o estudiante.")]
        public AccountKind? Kind { get; set; }

        [Required(ErrorMessage = "Escribe tu nombre.")]
        [StringLength(50, ErrorMessage = "Usa menos de {1} caracteres.")]
        [Display(Name = "Nombre")]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "Escribe tu apellido.")]
        [StringLength(50, ErrorMessage = "Usa menos de {1} caracteres.")]
        [Display(Name = "Apellido")]
        public string LastName { get; set; }

        [Required(ErrorMessage = "Escribe tu correo.")]
        [EmailAddress(ErrorMessage = "Ese correo no parece válido.")]
        [StringLength(256, ErrorMessage = "Ese correo es demasiado largo.")]
        [DataType(DataType.EmailAddress)]
        [Display(Name = "Correo")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Crea una contraseña.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Usa al menos {2} caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Password { get; set; }

        [Range(typeof(bool), "true", "true", ErrorMessage = "Necesitamos que aceptes los términos para crear la cuenta.")]
        public bool AcceptTerms { get; set; }

        [StringLength(64)]
        public string TimeZoneId { get; set; }

        [StringLength(12)]
        public string Code { get; set; }

    }
}
