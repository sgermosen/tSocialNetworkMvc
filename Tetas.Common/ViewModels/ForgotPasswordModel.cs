namespace Tetas.Common.ViewModels
{
    using System.ComponentModel.DataAnnotations;

    public class ForgotPasswordModel
    {
        [Required(ErrorMessage = "Escribe tu correo.")]
        [EmailAddress(ErrorMessage = "Ese correo no parece válido.")]
        [DataType(DataType.EmailAddress)]
        [Display(Name = "Correo")]
        public string Email { get; set; }
    }
}
