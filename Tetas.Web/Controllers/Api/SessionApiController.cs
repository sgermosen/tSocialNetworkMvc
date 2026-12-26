namespace Tetas.Web.Controllers.Api
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.RateLimiting;
    using Microsoft.Extensions.Options;
    using System;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Web.Config;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;
    using Tetas.Web.Services.Push;

    public class SessionApiController : ApiBaseController
    {
        private readonly AccountService _accounts;
        private readonly ClassService _classes;
        private readonly PostService _posts;
        private readonly ITokenHelper _tokens;
        private readonly DeviceService _devices;
        private readonly BrandOptions _brand;

        public SessionApiController(IUserHelper userHelper, AccountService accounts, ClassService classes, PostService posts,
            ITokenHelper tokens, DeviceService devices, IOptions<BrandOptions> brand) : base(userHelper)
        {
            _accounts = accounts;
            _classes = classes;
            _posts = posts;
            _tokens = tokens;
            _devices = devices;
            _brand = brand.Value;
        }

        [AllowAnonymous]
        [HttpGet("site")]
        public IActionResult Site()
        {
            return Ok(new SiteModel
            {
                Name = _brand.Name,
                Url = _brand.Link(Request, ""),
                ContactEmail = _brand.ContactEmail,
                CanSendMail = _accounts.CanSendMail,
                Community = _posts.CommunityEnabled,
                PhoneNotices = _devices.PhonesEnabled
            });
        }

        [AllowAnonymous]
        [HttpPost("session")]
        [EnableRateLimiting(RequestLimits.Access)]
        public async Task<IActionResult> Login(LoginModel model)
        {
            var user = await UserHelper.GetUserByEmailAsync(model.Email);
            var result = user == null
                ? Microsoft.AspNetCore.Identity.SignInResult.Failed
                : await UserHelper.ValidatePasswordAsync(user, model.Password);

            return result.Succeeded
                ? Ok(await OpenAsync(user, model.Code))
                : Reject(await _accounts.ExplainRejectionAsync(model, result));
        }

        [AllowAnonymous]
        [HttpPost("session/register")]
        [EnableRateLimiting(RequestLimits.Access)]
        public async Task<IActionResult> Register(RegisterModel model)
        {
            var (result, user) = await _accounts.RegisterAsync(model);
            if (!result.Succeeded)
            {
                return Reject(result);
            }

            await _accounts.SendConfirmationAsync(user);
            return Ok(await OpenAsync(user, model.Code));
        }

        [AllowAnonymous]
        [HttpPost("session/refresh")]
        [EnableRateLimiting(RequestLimits.Access)]
        public async Task<IActionResult> Refresh(RefreshForm form)
        {
            var (tokens, user) = await _tokens.RefreshAsync(form.RefreshToken);
            return tokens == null
                ? StatusCode(StatusCodes.Status401Unauthorized, new { message = "Tu sesión terminó. Entra otra vez." })
                : Ok(await DescribeAsync(tokens, user));
        }

        [HttpPost("session/close")]
        public async Task<IActionResult> Logout(RefreshForm form)
        {
            await _tokens.RevokeAsync(UserId, form.RefreshToken);
            return NoContent();
        }

        [AllowAnonymous]
        [HttpPost("session/forgot")]
        [EnableRateLimiting(RequestLimits.Sensitive)]
        public async Task<IActionResult> Forgot(ForgotPasswordModel model)
        {
            return await _accounts.SendPasswordResetAsync(model.Email)
                ? NoContent()
                : Reject("No pudimos enviar el correo ahora mismo. Inténtalo en unos minutos.");
        }

        [HttpPut("me/password")]
        [EnableRateLimiting(RequestLimits.Sensitive)]
        public async Task<IActionResult> ChangePassword(ChangePasswordModel model)
        {
            var user = await CurrentUser();
            var result = await _accounts.ChangePasswordAsync(user, model);
            return result.Succeeded ? Ok(await OpenAsync(user, null)) : Reject(result);
        }

        private async Task<SessionModel> OpenAsync(ApplicationUser user, string code)
        {
            var session = await DescribeAsync(await _tokens.CreateAsync(user), user);
            if (!string.IsNullOrWhiteSpace(code))
            {
                session.Joined = ClassService.ToAnswer(await _classes.JoinAsync(code, user));
            }

            return session;
        }

        private async Task<SessionModel> DescribeAsync(SessionTokens tokens, ApplicationUser user)
        {
            return new SessionModel
            {
                AccessToken = tokens.AccessToken,
                ExpiresIn = (int)(tokens.ExpiresAt - DateTime.UtcNow).TotalSeconds,
                RefreshToken = tokens.RefreshToken,
                Account = await _accounts.GetPageAsync(user, user.TimeZoneId)
            };
        }
    }
}
