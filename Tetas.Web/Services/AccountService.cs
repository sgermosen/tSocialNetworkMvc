namespace Tetas.Web.Services
{
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.AspNetCore.WebUtilities;
    using Microsoft.Extensions.Options;
    using System;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Helpers;

    public class AccountService
    {
        private const long MaxPicture = 10 * 1024 * 1024;

        private readonly IUserHelper _userHelper;
        private readonly IAccount _accounts;
        private readonly IGroup _groups;
        private readonly IChat _chats;
        private readonly IModeration _moderation;
        private readonly IPost _posts;
        private readonly IFileHelper _files;
        private readonly IMailHelper _mailHelper;
        private readonly IHttpContextAccessor _http;
        private readonly WordFilter _words;
        private readonly BrandOptions _brand;

        public AccountService(IUserHelper userHelper, IAccount accounts, IGroup groups, IChat chats, IModeration moderation,
            IPost posts, IFileHelper files, IMailHelper mailHelper, IHttpContextAccessor http, WordFilter words,
            IOptions<BrandOptions> brand)
        {
            _userHelper = userHelper;
            _accounts = accounts;
            _groups = groups;
            _chats = chats;
            _moderation = moderation;
            _posts = posts;
            _files = files;
            _mailHelper = mailHelper;
            _http = http;
            _words = words;
            _brand = brand.Value;
        }

        public bool CanSendMail => _mailHelper.CanDeliver;

        public async Task<string> ExplainRejectionAsync(LoginModel model, SignInResult result)
        {
            const string wrong = "El correo o la contraseña no coinciden. Revísalos e inténtalo otra vez.";
            if (!result.IsLockedOut)
            {
                return wrong;
            }

            var user = await _userHelper.GetUserByEmailAsync(model.Email);
            if (user.LockoutEnd < DateTimeOffset.UtcNow.AddYears(1))
            {
                return "Bloqueamos la entrada por demasiados intentos. Espera 15 minutos o cambia tu contraseña.";
            }

            if (!await _userHelper.OwnsPasswordAsync(user, model.Password))
            {
                return wrong;
            }

            var contact = string.IsNullOrWhiteSpace(_brand.ContactEmail) ? "" : $" Si crees que es un error, escribe a {_brand.ContactEmail}.";
            return $"Esta cuenta está suspendida porque rompió las reglas.{contact}";
        }

        public async Task<(IdentityResult Result, ApplicationUser User)> RegisterAsync(RegisterModel model)
        {
            if (_words.Rejects(model.FirstName, model.LastName))
            {
                return (NotAllowed(), null);
            }

            var email = model.Email.Trim();
            var user = new ApplicationUser
            {
                Name = model.FirstName.Trim(),
                Lastname = model.LastName.Trim(),
                Email = email,
                UserName = email,
                Kind = model.Kind.Value,
                TimeZoneId = OfficeHours.FindZone(model.TimeZoneId, _brand.TimeZone).Id,
                OfficeFrom = 8 * 60,
                OfficeTo = 18 * 60,
                OfficeDays = OfficeHours.WeekDays,
                CreatedAt = DateTime.UtcNow
            };

            return (await _userHelper.AddUserAsync(user, model.Password), user);
        }

        public async Task<bool> SendConfirmationAsync(ApplicationUser user)
        {
            if (!_mailHelper.CanDeliver)
            {
                return false;
            }

            var token = Encode(await _userHelper.GenerateEmailConfirmationTokenAsync(user));
            return await _mailHelper.SendMailAsync(user.Email, "Confirma tu correo", $"Hola, {user.Name}",
                "Confirma que este correo es tuyo. Lo usamos para que puedas recuperar tu cuenta si olvidas la contraseña.",
                "Confirmar mi correo", Link($"/confirmar-correo?id={Uri.EscapeDataString(user.Id)}&token={token}"));
        }

        public async Task<IdentityResult> ConfirmEmailAsync(string userId, string token)
        {
            var user = await _userHelper.GetUserByIdAsync(userId);
            return user == null
                ? IdentityResult.Failed(new SpanishIdentityErrors().InvalidToken())
                : await _userHelper.ConfirmEmailAsync(user, Decode(token));
        }

        public async Task<bool> SendPasswordResetAsync(string email)
        {
            if (!_mailHelper.CanDeliver)
            {
                return false;
            }

            var user = await _userHelper.GetUserByEmailAsync(email);
            if (user == null || user.Closed)
            {
                return true;
            }

            var token = Encode(await _userHelper.GeneratePasswordResetTokenAsync(user));
            return await _mailHelper.SendMailAsync(user.Email, "Cambia tu contraseña", "¿Olvidaste tu contraseña?",
                "Toca el botón para crear una nueva. El enlace sirve por 3 horas. Si no fuiste tú, ignora este mensaje: tu cuenta sigue igual.",
                "Crear contraseña nueva", Link($"/restablecer?email={Uri.EscapeDataString(user.Email)}&token={token}"));
        }

        public async Task<IdentityResult> ResetPasswordAsync(ResetPasswordModel model)
        {
            var user = await _userHelper.GetUserByEmailAsync(model.Email);
            if (user == null || user.Closed)
            {
                return IdentityResult.Failed(new SpanishIdentityErrors().InvalidToken());
            }

            var result = await _userHelper.ResetPasswordAsync(user, Decode(model.Token), model.Password);
            if (result.Succeeded)
            {
                await _accounts.RevokeRefreshTokensAsync(user.Id);
            }

            return result;
        }

        public async Task<IdentityResult> ChangePasswordAsync(ApplicationUser user, ChangePasswordModel model)
        {
            var result = await _userHelper.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);
            if (result.Succeeded)
            {
                await _accounts.RevokeRefreshTokensAsync(user.Id);
            }

            return result;
        }

        public async Task<AccountPage> GetPageAsync(ApplicationUser user, string zoneId)
        {
            return new AccountPage
            {
                Person = PersonModel.From(user),
                Email = user.Email,
                EmailConfirmed = user.EmailConfirmed,
                CanSendMail = CanSendMail,
                Profile = new ProfileForm
                {
                    Name = user.Name,
                    Lastname = user.Lastname,
                    NickName = user.NickName,
                    Bio = user.Bio,
                    Kind = user.Kind
                },
                Hours = GetOfficeHours(user),
                ZoneId = zoneId,
                Blocked = await _moderation.GetBlockedUsersAsync(user.Id)
            };
        }

        private static IdentityResult NotAllowed()
        {
            return IdentityResult.Failed(new IdentityError { Code = nameof(WordFilter), Description = WordFilter.Message });
        }

        public async Task<IdentityResult> UpdateProfileAsync(ApplicationUser user, ProfileForm form)
        {
            if (_words.Rejects(form.Name, form.Lastname, form.NickName, form.Bio))
            {
                return NotAllowed();
            }

            user.Name = form.Name.Trim();
            user.Lastname = form.Lastname.Trim();
            user.NickName = form.NickName?.Trim();
            user.Bio = form.Bio?.Trim();
            user.Kind = form.Kind;
            return await _userHelper.UpdateUserAsync(user);
        }

        public async Task<IdentityResult> UpdateOfficeHoursAsync(ApplicationUser user, OfficeHoursForm form, string timeZoneId)
        {
            user.OfficeHoursEnabled = form.Enabled;
            user.OfficeFrom = OfficeHoursForm.ToMinutes(form.From);
            user.OfficeTo = OfficeHoursForm.ToMinutes(form.To);
            user.OfficeDays = (form.Days ?? new System.Collections.Generic.List<int>())
                .Where(d => d >= 0 && d < 7).Distinct().Sum(d => 1 << d);
            user.TimeZoneId = OfficeHours.FindZone(timeZoneId, _brand.TimeZone).Id;
            user.CaughtUpAt = DateTime.UtcNow;
            return await _userHelper.UpdateUserAsync(user);
        }

        public static OfficeHoursForm GetOfficeHours(ApplicationUser user)
        {
            return new OfficeHoursForm
            {
                Enabled = user.OfficeHoursEnabled,
                From = OfficeHoursForm.FromMinutes(user.OfficeFrom),
                To = OfficeHoursForm.FromMinutes(user.OfficeTo),
                Days = Enumerable.Range(0, 7).Where(d => (user.OfficeDays & (1 << d)) != 0).ToList()
            };
        }

        public async Task<Result> SetPictureAsync(ApplicationUser user, IFormFile picture)
        {
            if (picture == null || picture.Length == 0)
            {
                return Result.Invalid("Elige una foto.");
            }

            if (picture.Length > MaxPicture)
            {
                return Result.Invalid("Esa foto pesa más de 10 MB.");
            }

            string key;
            try
            {
                key = await _files.SavePictureAsync(picture);
            }
            catch (FileException ex)
            {
                return Result.Invalid(ex.Message);
            }

            var old = user.PictureUrl;
            user.PictureUrl = $"/fotos/{key}";
            await _userHelper.UpdateUserAsync(user);
            DeletePicture(old);
            return Result.Ok();
        }

        public async Task RemovePictureAsync(ApplicationUser user)
        {
            var old = user.PictureUrl;
            user.PictureUrl = null;
            await _userHelper.UpdateUserAsync(user);
            DeletePicture(old);
        }

        private void DeletePicture(string url)
        {
            if (!string.IsNullOrEmpty(url))
            {
                _files.Delete(new[] { Path.GetFileName(url) });
            }
        }

        public async Task<Result> CloseAsync(ApplicationUser user, string password)
        {
            var check = await _userHelper.ValidatePasswordAsync(user, password);
            if (!check.Succeeded)
            {
                return Result.Invalid(check.IsLockedOut
                    ? "Demasiados intentos. Espera 15 minutos y vuelve a probar."
                    : "Esa contraseña no es correcta.");
            }

            await CloseAsync(user);
            return Result.Ok();
        }

        public async Task CloseAsync(ApplicationUser user)
        {
            _files.Delete(await _accounts.CloseAsync(user));
        }

        public async Task<Result<ProfileModel>> GetProfileAsync(string id, string userId)
        {
            var user = await _userHelper.GetUserByIdAsync(id);
            if (user == null || user.Closed)
            {
                return Result<ProfileModel>.NotFound();
            }

            var isMe = id == userId;
            var shared = isMe
                ? (await _groups.GetMyGroupsAsync(userId)).Where(g => !g.Archived).ToList()
                : await _groups.GetSharedGroupsAsync(userId, id);

            if (!isMe)
            {
                var known = shared.Count > 0 || (await _posts.GetCommunityAsync(userId, null, 1, id)).Count > 0;
                var blockedMe = await _moderation.IsBlockedAsync(id, userId);
                var blockedByMe = await _moderation.IsBlockedAsync(userId, id);
                if ((!known || blockedMe) && !blockedByMe)
                {
                    return Result<ProfileModel>.NotFound();
                }
            }

            return new ProfileModel
            {
                Person = PersonModel.From(user),
                Kind = user.Kind,
                NickName = user.NickName,
                Bio = user.Bio,
                CreatedAt = user.CreatedAt,
                OfficeHours = TextHelper.OfficeSummary(user),
                OpensAt = OfficeHours.NextOpening(user, DateTime.UtcNow),
                SharedClasses = shared,
                IsMe = isMe,
                IsBlocked = !isMe && await _moderation.IsBlockedAsync(userId, id),
                CanMessage = !isMe && await _chats.CanMessageAsync(userId, id)
            };
        }

        private string Link(string path)
        {
            return _brand.Link(_http.HttpContext.Request, path);
        }

        private static string Encode(string token)
        {
            return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        }

        private static string Decode(string token)
        {
            try
            {
                return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token ?? string.Empty));
            }
            catch (FormatException)
            {
                return string.Empty;
            }
        }
    }
}
