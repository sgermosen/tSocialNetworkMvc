namespace Tetas.Web.Controllers.Api
{
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.RateLimiting;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Config;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    public class PeopleApiController : ApiBaseController
    {
        private const int PageSize = 30;

        private readonly AccountService _accounts;
        private readonly IModeration _moderation;
        private readonly INotification _notifications;

        public PeopleApiController(IUserHelper userHelper, AccountService accounts, IModeration moderation,
            INotification notifications) : base(userHelper)
        {
            _accounts = accounts;
            _moderation = moderation;
            _notifications = notifications;
        }

        [HttpGet("people/{id}")]
        public async Task<IActionResult> Get(string id)
        {
            return Answer(await _accounts.GetProfileAsync(id, UserId));
        }

        [HttpPost("people/{id}/block")]
        public async Task<IActionResult> Block(string id)
        {
            var profile = await _accounts.GetProfileAsync(id, UserId);
            return profile.Succeeded && await _moderation.BlockAsync(UserId, id)
                ? NoContent()
                : Reject(Result.NotFound());
        }

        [HttpDelete("people/{id}/block")]
        public async Task<IActionResult> Unblock(string id)
        {
            await _moderation.UnblockAsync(UserId, id);
            return NoContent();
        }

        [HttpPost("reports")]
        [EnableRateLimiting(RequestLimits.Sensitive)]
        public async Task<IActionResult> Report(ReportForm form)
        {
            return await _moderation.ReportAsync(form, UserId) ? NoContent() : Reject(Result.NotFound());
        }

        [HttpGet("notifications")]
        public async Task<IActionResult> GetNotifications(long? before)
        {
            return Ok(await _notifications.GetAsync(UserId, before, PageSize));
        }

        [HttpPost("notifications/read")]
        public async Task<IActionResult> ReadAll()
        {
            await _notifications.MarkReadAsync(UserId);
            return NoContent();
        }

        [HttpPost("notifications/{id:long}/read")]
        public async Task<IActionResult> Read(long id)
        {
            await _notifications.MarkReadAsync(UserId, id);
            return NoContent();
        }
    }
}
