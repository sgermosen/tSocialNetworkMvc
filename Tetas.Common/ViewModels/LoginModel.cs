namespace Tetas.Common.ViewModels
{
    using System.ComponentModel.DataAnnotations;

    public class LoginModel
    {
        [Required(ErrorMessage = "Escribe tu correo.")]
        [EmailAddress(ErrorMessage = "Ese correo no parece válido.")]
        [Display(Name = "Correo")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Escribe tu contraseña.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Password { get; set; }
        
        [Display(Name = "Mantener la sesión abierta")]
        public bool RememberMe { get; set; } = true;

        public string ReturnUrl { get; set; }

        public string Code { get; set; }
    }
}
