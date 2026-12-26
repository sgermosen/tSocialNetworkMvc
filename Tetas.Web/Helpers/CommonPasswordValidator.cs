namespace Tetas.Web.Helpers
{
    using Microsoft.AspNetCore.Identity;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Tetas.Domain.Entities;

    public class CommonPasswordValidator : IPasswordValidator<ApplicationUser>
    {
        private static readonly HashSet<string> Common = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "12345678", "123456789", "1234567890", "0123456789", "87654321", "987654321", "9876543210", "11223344",
            "12341234", "123123123", "147258369", "1q2w3e4r", "1q2w3e4r5t", "1qaz2wsx", "q1w2e3r4", "qwerty12", "qwerty123",
            "qwerty1234", "qwerty12345", "qwertyuiop1", "asdf1234", "asdfg12345", "zxcvbnm1", "abcd1234", "abc12345",
            "abc123456", "a1234567", "a12345678", "a123456789", "aa123456", "password1", "password12", "password123",
            "passw0rd", "p4ssw0rd", "admin123", "admin1234", "administrador1", "welcome1", "welcome123", "letmein1",
            "iloveyou1", "iloveyou2", "teamo123", "teamo1234", "tequiero1", "tequiero123", "hola1234", "hola12345",
            "contrasena1", "contrasena123", "contraseña1", "contraseña123", "clave123", "clave1234", "miclave12",
            "miclave1", "miclave123", "estudiante1", "estudiante123", "profesor1", "profesor123", "maestra1",
            "maestra123", "escuela1", "escuela123", "colegio1", "colegio123", "dominicana1", "santodomingo1",
            "barcelona1", "realmadrid1", "america123", "mexico123", "colombia1", "football1", "futbol123",
            "pokemon1", "princesa1", "princess1", "superman1", "dragon123", "michael1", "jesus123", "jesus777",
            "dios1234", "diosesamor1", "diosteama1"
        };

        public Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user, string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                return Task.FromResult(IdentityResult.Success);
            }

            if (Common.Contains(password.Trim()))
            {
                return Failed("CommonPassword", "Esa contraseña es muy fácil de adivinar. Prueba con una frase corta y un número.");
            }

            var own = new[] { user.Email, user.Email?.Split('@')[0], user.Name, user.Lastname, user.Name + user.Lastname };
            var letters = new string(password.Where(char.IsLetter).ToArray());
            return own.Any(x => !string.IsNullOrWhiteSpace(x) && (Same(x, password) || Same(x, letters)))
                ? Failed("PersonalPassword", "No uses tu nombre ni tu correo como contraseña.")
                : Task.FromResult(IdentityResult.Success);
        }

        private static bool Same(string first, string second)
        {
            return string.Equals(first.Replace(" ", ""), second.Replace(" ", ""), StringComparison.OrdinalIgnoreCase);
        }

        private static Task<IdentityResult> Failed(string code, string description)
        {
            return Task.FromResult(IdentityResult.Failed(new IdentityError { Code = code, Description = description }));
        }
    }
}
