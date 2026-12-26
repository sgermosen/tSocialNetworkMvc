namespace Tetas.Web.Controllers.Api
{
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.RateLimiting;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Config;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;
    using Tetas.Web.Services.Push;

    public class AccountApiController : ApiBaseController
    {
        private readonly AccountService _accounts;
        private readonly ClassService _classes;
        private readonly IChat _chats;
        private readonly INotification _notifications;
        private readonly DeviceService _devices;

        public AccountApiController(IUserHelper userHelper, AccountService accounts, ClassService classes, IChat chats,
            INotification notifications, DeviceService devices) : base(userHelper)
        {
            _accounts = accounts;
            _classes = classes;
            _chats = chats;
            _notifications = notifications;
            _devices = devices;
        }

        private async Task<IActionResult> AccountAsync(ApplicationUser user)
        {
            return Ok(await _accounts.GetPageAsync(user, user.TimeZoneId));
        }

        [HttpGet("today")]
        public async Task<IActionResult> Today()
        {
            var today = await _classes.GetTodayAsync(UserId);
            today.IsTeacher = (await CurrentUser()).Kind == AccountKind.Teacher;
            return Ok(today);
        }

        [HttpGet("counters")]
        public async Task<IActionResult> Counters()
        {
            return Ok(new CountersModel
            {
                Messages = await _chats.CountUnreadAsync(UserId),
                Notifications = await _notifications.CountUnreadAsync(UserId)
            });
        }

        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            return await AccountAsync(await CurrentUser());
        }

        [HttpPut("me")]
        public async Task<IActionResult> Update(ProfileForm form)
        {
            var user = await CurrentUser();
            var result = await _accounts.UpdateProfileAsync(user, form);
            return result.Succeeded ? await AccountAsync(user) : Reject(result);
        }

        [HttpPut("me/hours")]
        public async Task<IActionResult> UpdateHours(ZonedHoursForm form)
        {
            var user = await CurrentUser();
            await _accounts.UpdateOfficeHoursAsync(user, form, form.TimeZoneId ?? user.TimeZoneId);
            return await AccountAsync(user);
        }

        [HttpPost("me/picture")]
        public async Task<IActionResult> SetPicture(IFormFile picture)
        {
            var user = await CurrentUser();
            var result = await _accounts.SetPictureAsync(user, picture);
            return result.Succeeded ? await AccountAsync(user) : Reject(result);
        }

        [HttpDelete("me/picture")]
        public async Task<IActionResult> RemovePicture()
        {
            var user = await CurrentUser();
            await _accounts.RemovePictureAsync(user);
            return await AccountAsync(user);
        }

        [HttpPost("me/phone")]
        public async Task<IActionResult> AddPhone(PhoneForm form)
        {
            await _devices.AddPhoneAsync(form, UserId);
            return NoContent();
        }

        [HttpPost("me/phone/remove")]
        public async Task<IActionResult> RemovePhone(PhoneForm form)
        {
            await _devices.RemoveAsync(form.InstallationId, UserId);
            return NoContent();
        }

        [HttpPost("me/confirmation")]
        [EnableRateLimiting(RequestLimits.Sensitive)]
        public async Task<IActionResult> SendConfirmation()
        {
            return await _accounts.SendConfirmationAsync(await CurrentUser())
                ? NoContent()
                : Reject("No pudimos enviar el correo ahora mismo. Inténtalo en unos minutos.");
        }

        [HttpPost("me/delete")]
        [EnableRateLimiting(RequestLimits.Sensitive)]
        public async Task<IActionResult> Delete(DeleteAccountForm form)
        {
            return Answer(await _accounts.CloseAsync(await CurrentUser(), form.Password));
        }
    }
}
