namespace Tetas.Common.ViewModels
{
    using System.ComponentModel.DataAnnotations;

    public class ResetPasswordModel
    {
        [Required]
        [DataType(DataType.EmailAddress)]
        public string Email { get; set; }

        [Required]
        public string Token { get; set; }

        [Required(ErrorMessage = "Escribe la contraseña nueva.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Usa al menos {2} caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña nueva")]
        public string Password { get; set; }

        [Required(ErrorMessage = "Repite la contraseña nueva.")]
        [DataType(DataType.Password)]
        [Display(Name = "Repite la contraseña nueva")]
        [Compare("Password", ErrorMessage = "Las contraseñas no coinciden.")]
        public string Confirm { get; set; }
    }
}
