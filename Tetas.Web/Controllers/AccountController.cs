namespace Tetas.Web.Controllers
{
    using Common.ViewModels;
    using Domain.Entities;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.RateLimiting;
    using System.Threading.Tasks;
    using Tetas.Domain.Helpers;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Config;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    public class AccountController : PsBaseController
    {
        private readonly AccountService _accounts;
        private readonly ClassService _classes;
        private readonly IModeration _moderation;
        private readonly IUserClock _clock;

        public AccountController(IUserHelper userHelper, AccountService accounts, ClassService classes,
            IModeration moderation, IUserClock clock) : base(userHelper)
        {
            _accounts = accounts;
            _classes = classes;
            _moderation = moderation;
            _clock = clock;
        }

        [AllowAnonymous]
        [HttpGet("/entrar")]
        public IActionResult Login(string returnUrl, string codigo)
        {
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToLocal(returnUrl);
            }

            return View(new LoginModel { ReturnUrl = returnUrl, Code = codigo });
        }

        [AllowAnonymous]
        [HttpPost("/entrar")]
        [EnableRateLimiting(RequestLimits.Access)]
        public async Task<IActionResult> Login(LoginModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await UserHelper.LoginAsync(model);
            if (result.Succeeded)
            {
                var user = await UserHelper.GetUserByEmailAsync(model.Email);
                RememberZone(user.TimeZoneId);
                return await ContinueAsync(user, model.Code, model.ReturnUrl);
            }

            ModelState.AddModelError(string.Empty, result.IsLockedOut
                ? "Bloqueamos la entrada por demasiados intentos. Espera 15 minutos o cambia tu contraseña."
                : "El correo o la contraseña no coinciden. Revísalos e inténtalo otra vez.");
            return View(model);
        }

        [AllowAnonymous]
        [HttpGet("/registro")]
        public IActionResult Register(string codigo, string soy)
        {
            if (User.Identity.IsAuthenticated)
            {
                return Redirect(string.IsNullOrEmpty(codigo) ? "/" : $"/unirse/{codigo}");
            }

            var model = new RegisterModel { Code = codigo };
            if (soy == "docente")
            {
                model.Kind = AccountKind.Teacher;
            }
            else if (soy == "estudiante" || !string.IsNullOrEmpty(codigo))
            {
                model.Kind = AccountKind.Student;
            }

            return View(model);
        }

        [AllowAnonymous]
        [HttpPost("/registro")]
        [EnableRateLimiting(RequestLimits.Access)]
        public async Task<IActionResult> Register(RegisterModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var (result, user) = await _accounts.RegisterAsync(model);
            if (!result.Succeeded)
            {
                AddErrors(result);
                return View(model);
            }

            await UserHelper.SignInAsync(user, true);
            await _accounts.SendConfirmationAsync(user);
            RememberZone(user.TimeZoneId);
            return await ContinueAsync(user, model.Code, null);
        }

        private async Task<IActionResult> ContinueAsync(ApplicationUser user, string code, string returnUrl)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return RedirectToLocal(returnUrl);
            }

            var joined = await _classes.JoinAsync(code, user);
            if (joined.Status != JoinStatus.Pending)
            {
                Toast(ClassService.Describe(joined));
            }

            return joined.Status == JoinStatus.Joined || joined.Status == JoinStatus.AlreadyMember
                ? Redirect($"/clases/{joined.GroupId}")
                : Redirect("/");
        }

        private void RememberZone(string zone)
        {
            if (!Request.Cookies.ContainsKey(UserClock.Cookie) && !string.IsNullOrEmpty(zone))
            {
                Response.Cookies.Append(UserClock.Cookie, zone, new CookieOptions
                {
                    MaxAge = System.TimeSpan.FromDays(365),
                    SameSite = SameSiteMode.Lax,
                    Secure = Request.IsHttps
                });
            }
        }

        [HttpPost("/salir")]
        public async Task<IActionResult> Logout()
        {
            await UserHelper.LogoutAsync();
            return Redirect("/");
        }

        [AllowAnonymous]
        [HttpGet("/olvide-mi-clave")]
        public IActionResult Forgot()
        {
            return View(new ForgotPasswordModel());
        }

        [AllowAnonymous]
        [HttpPost("/olvide-mi-clave")]
        [EnableRateLimiting(RequestLimits.Sensitive)]
        public async Task<IActionResult> Forgot(ForgotPasswordModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (!await _accounts.SendPasswordResetAsync(model.Email))
            {
                ModelState.AddModelError(string.Empty, "No pudimos enviar el correo ahora mismo. Inténtalo en unos minutos.");
                return View(model);
            }

            return View("ForgotSent", model);
        }

        [AllowAnonymous]
        [HttpGet("/restablecer")]
        public IActionResult Reset(string email, string token)
        {
            return View(new ResetPasswordModel { Email = email, Token = token });
        }

        [AllowAnonymous]
        [HttpPost("/restablecer")]
        [EnableRateLimiting(RequestLimits.Sensitive)]
        public async Task<IActionResult> Reset(ResetPasswordModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _accounts.ResetPasswordAsync(model);
            if (!result.Succeeded)
            {
                AddErrors(result);
                return View(model);
            }

            Toast("Tu contraseña cambió. Entra con la nueva.");
            return Redirect("/entrar");
        }

        [AllowAnonymous]
        [HttpGet("/confirmar-correo")]
        public async Task<IActionResult> ConfirmEmail(string id, string token)
        {
            var result = await _accounts.ConfirmEmailAsync(id, token);
            Toast(result.Succeeded
                ? "Tu correo quedó confirmado."
                : "Ese enlace ya se usó o venció. Pide otro desde tu cuenta.");
            return Redirect(User.Identity.IsAuthenticated ? "/cuenta" : "/entrar");
        }

        [HttpPost("/cuenta/confirmar-correo")]
        [EnableRateLimiting(RequestLimits.Sensitive)]
        public async Task<IActionResult> SendConfirmation()
        {
            var sent = await _accounts.SendConfirmationAsync(await CurrentUser());
            Toast(sent
                ? "Te enviamos un correo con el enlace para confirmar."
                : "No pudimos enviar el correo ahora mismo. Inténtalo en unos minutos.");
            return Redirect("/cuenta");
        }

        [HttpGet("/cuenta")]
        public async Task<IActionResult> Index()
        {
            return View(await BuildPageAsync(await CurrentUser()));
        }

        private async Task<AccountPage> BuildPageAsync(ApplicationUser user)
        {
            return new AccountPage
            {
                Person = PersonModel.From(user),
                Email = user.Email,
                EmailConfirmed = user.EmailConfirmed,
                CanSendMail = _accounts.CanSendMail,
                Profile = new ProfileForm
                {
                    Name = user.Name,
                    Lastname = user.Lastname,
                    NickName = user.NickName,
                    Bio = user.Bio,
                    Kind = user.Kind
                },
                Hours = AccountService.GetOfficeHours(user),
                ZoneId = _clock.ZoneId,
                Blocked = await _moderation.GetBlockedUsersAsync(user.Id)
            };
        }

        [HttpPost("/cuenta")]
        public async Task<IActionResult> Index([Bind(Prefix = "Profile")] ProfileForm profile)
        {
            var user = await CurrentUser();
            if (ModelState.IsValid)
            {
                var result = await _accounts.UpdateProfileAsync(user, profile);
                if (result.Succeeded)
                {
                    Toast("Guardamos tus datos.");
                    return Redirect("/cuenta");
                }

                AddErrors(result);
            }

            var page = await BuildPageAsync(user);
            page.Profile = profile;
            return View(page);
        }

        [HttpPost("/cuenta/horario")]
        public async Task<IActionResult> Hours([Bind(Prefix = "Hours")] OfficeHoursForm hours)
        {
            var user = await CurrentUser();
            if (ModelState.IsValid)
            {
                await _accounts.UpdateOfficeHoursAsync(user, hours, _clock.ZoneId);
                Toast(hours.Enabled ? "Tu horario de atención quedó activo." : "Quitaste tu horario de atención.");
                return Redirect("/cuenta#horario");
            }

            var page = await BuildPageAsync(user);
            page.Hours = hours;
            return View("Index", page);
        }

        [HttpPost("/cuenta/foto")]
        public async Task<IActionResult> Picture(IFormFile picture)
        {
            var result = await _accounts.SetPictureAsync(await CurrentUser(), picture);
            Toast(result.Succeeded ? "Tu foto quedó guardada." : result.Message);
            return GoTo("/cuenta");
        }

        [HttpPost("/cuenta/foto/quitar")]
        public async Task<IActionResult> RemovePicture()
        {
            await _accounts.RemovePictureAsync(await CurrentUser());
            Toast("Quitamos tu foto.");
            return Redirect("/cuenta");
        }

        [HttpGet("/cuenta/clave")]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordModel());
        }

        [HttpPost("/cuenta/clave")]
        [EnableRateLimiting(RequestLimits.Sensitive)]
        public async Task<IActionResult> ChangePassword(ChangePasswordModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await CurrentUser();
            var result = await _accounts.ChangePasswordAsync(user, model);
            if (!result.Succeeded)
            {
                AddErrors(result);
                return View(model);
            }

            await UserHelper.RefreshSignInAsync(user);
            Toast("Tu contraseña cambió. Cerramos la sesión en tus otros dispositivos.");
            return Redirect("/cuenta");
        }

        [HttpGet("/cuenta/eliminar")]
        public IActionResult Delete()
        {
            return View(new DeleteAccountForm());
        }

        [HttpPost("/cuenta/eliminar")]
        [EnableRateLimiting(RequestLimits.Sensitive)]
        public async Task<IActionResult> Delete(DeleteAccountForm model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _accounts.CloseAsync(await CurrentUser(), model.Password);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(nameof(model.Password), result.Message);
                return View(model);
            }

            await UserHelper.LogoutAsync();
            Toast("Eliminamos tu cuenta y tus datos. Gracias por haber estado aquí.");
            return Redirect("/");
        }

        private void AddErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                if (error.Code != nameof(IdentityErrorDescriber.DuplicateUserName))
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
        }

        private IActionResult RedirectToLocal(string returnUrl)
        {
            return Redirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
        }
    }
}
