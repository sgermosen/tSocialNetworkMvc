namespace Tetas.Common.ViewModels
{
    using System.ComponentModel.DataAnnotations;

    public class ChangePasswordModel
    {
        [Required(ErrorMessage = "Escribe tu contraseña actual.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña actual")]
        public string OldPassword { get; set; }

        [Required(ErrorMessage = "Escribe la contraseña nueva.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Usa al menos {2} caracteres.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña nueva")]
        public string NewPassword { get; set; }

        [Required(ErrorMessage = "Repite la contraseña nueva.")]
        [DataType(DataType.Password)]
        [Display(Name = "Repite la contraseña nueva")]
        [Compare("NewPassword", ErrorMessage = "Las contraseñas no coinciden.")]
        public string Confirm { get; set; }
    }
}
