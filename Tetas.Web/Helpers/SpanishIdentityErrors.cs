namespace Tetas.Web.Helpers
{
    using Microsoft.AspNetCore.Identity;

    public class SpanishIdentityErrors : IdentityErrorDescriber
    {
        private static IdentityError Error(string code, string description)
        {
            return new IdentityError { Code = code, Description = description };
        }

        public override IdentityError DefaultError()
            => Error(nameof(DefaultError), "Algo salió mal. Inténtalo otra vez.");

        public override IdentityError ConcurrencyFailure()
            => Error(nameof(ConcurrencyFailure), "Tus datos cambiaron en otro lugar. Recarga la página e inténtalo otra vez.");

        public override IdentityError PasswordMismatch()
            => Error(nameof(PasswordMismatch), "La contraseña actual no es correcta.");

        public override IdentityError InvalidToken()
            => Error(nameof(InvalidToken), "El enlace ya se usó o venció. Pide uno nuevo.");

        public override IdentityError InvalidEmail(string email)
            => Error(nameof(InvalidEmail), "Ese correo no parece válido.");

        public override IdentityError InvalidUserName(string userName)
            => Error(nameof(InvalidUserName), "Ese correo tiene caracteres que no podemos usar.");

        public override IdentityError DuplicateEmail(string email)
            => Error(nameof(DuplicateEmail), "Ya hay una cuenta con ese correo.");

        public override IdentityError DuplicateUserName(string userName)
            => Error(nameof(DuplicateUserName), "Ya hay una cuenta con ese correo.");

        public override IdentityError PasswordTooShort(int length)
            => Error(nameof(PasswordTooShort), $"Usa al menos {length} caracteres.");

        public override IdentityError PasswordRequiresUniqueChars(int uniqueChars)
            => Error(nameof(PasswordRequiresUniqueChars), $"Usa al menos {uniqueChars} caracteres distintos.");

        public override IdentityError PasswordRequiresNonAlphanumeric()
            => Error(nameof(PasswordRequiresNonAlphanumeric), "Agrega un símbolo.");

        public override IdentityError PasswordRequiresDigit()
            => Error(nameof(PasswordRequiresDigit), "Agrega al menos un número.");

        public override IdentityError PasswordRequiresLower()
            => Error(nameof(PasswordRequiresLower), "Agrega una letra minúscula.");

        public override IdentityError PasswordRequiresUpper()
            => Error(nameof(PasswordRequiresUpper), "Agrega una letra mayúscula.");
    }
}
