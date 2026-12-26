namespace Tetas.Web.Config
{
    using Data;
    using Helpers;
    using Microsoft.AspNetCore.Builder;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using System;
    using System.Threading.Tasks;
    using Tetas.Web.Services;

    public static class ConsoleTasks
    {
        public const string AdminRole = "Admin";

        public static async Task<bool> RunAsync(WebApplication app, string[] args)
        {
            if (args.Length == 0)
            {
                return false;
            }

            switch (args[0])
            {
                case "make-admin":
                    await MakeAdminAsync(app, args.Length > 1 ? args[1] : null);
                    return true;
                case "delete-account":
                    await DeleteAccountAsync(app, args.Length > 1 ? args[1] : null);
                    return true;
                case "seed-demo":
                    await SeedDemoAsync(app, args.Length > 1 ? args[1] : null);
                    return true;
                default:
                    return false;
            }
        }

        private static async Task MakeAdminAsync(WebApplication app, string email)
        {
            using var scope = app.Services.CreateScope();
            var helper = scope.ServiceProvider.GetRequiredService<IUserHelper>();
            var user = await helper.GetUserByEmailAsync(email);
            if (user == null)
            {
                Console.WriteLine("No hay ninguna cuenta con ese correo. Regístrate primero y vuelve a intentarlo.");
                return;
            }

            await helper.CheckRoleAsync(AdminRole);
            if (!await helper.IsUserInRoleAsync(user, AdminRole))
            {
                await helper.AddUserToRoleAsync(user, AdminRole);
            }

            Console.WriteLine($"{user.DisplayName} ya puede entrar a /admin. Si tenía la sesión abierta, el permiso le llega en un minuto.");
        }

        private static async Task DeleteAccountAsync(WebApplication app, string email)
        {
            using var scope = app.Services.CreateScope();
            var user = await scope.ServiceProvider.GetRequiredService<IUserHelper>().GetUserByEmailAsync(email);
            if (user == null)
            {
                Console.WriteLine("No hay ninguna cuenta con ese correo.");
                return;
            }

            await scope.ServiceProvider.GetRequiredService<AccountService>().CloseAsync(user);
            Console.WriteLine($"Eliminamos la cuenta {email} y sus datos.");
        }

        private static async Task SeedDemoAsync(WebApplication app, string password)
        {
            if (!app.Environment.IsDevelopment())
            {
                Console.WriteLine("Los datos de demostración solo se crean en el entorno Development.");
                return;
            }

            using var scope = app.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<DemoData>().CreateAsync(password);
        }
    }
}
