namespace Tetas.Web.Controllers
{
    using Common.ViewModels;
    using Microsoft.AspNetCore.Mvc;
    using System.Threading.Tasks;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services.Push;

    public class NotificationsController : PsBaseController
    {
        private const int PageSize = 30;

        private readonly INotification _notifications;
        private readonly IChat _chats;
        private readonly DeviceService _devices;

        public NotificationsController(IUserHelper userHelper, INotification notifications, IChat chats, DeviceService devices)
            : base(userHelper)
        {
            _notifications = notifications;
            _chats = chats;
            _devices = devices;
        }

        [HttpGet("/avisos")]
        public async Task<IActionResult> Index(long? antes)
        {
            var items = await _notifications.GetAsync(UserId, antes, PageSize);
            ViewData["HasMore"] = items.Count == PageSize;
            return IsRemote ? PartialView("_List", items) : View(items);
        }

        [HttpPost("/avisos/leer")]
        public async Task<IActionResult> ReadAll()
        {
            await _notifications.MarkReadAsync(UserId);
            return Redirect("/avisos");
        }

        [HttpGet("/avisos/{id:long}")]
        public async Task<IActionResult> Open(long id, string a)
        {
            await _notifications.MarkReadAsync(UserId, id);
            return Redirect(Url.IsLocalUrl(a) ? a : "/avisos");
        }

        [HttpPost("/avisos/navegador")]
        public async Task<IActionResult> AddBrowser(BrowserForm form)
        {
            if (!ModelState.IsValid)
            {
                return InvalidForm();
            }

            var result = await _devices.AddBrowserAsync(form, UserId);
            return result.Succeeded ? NoContent() : Problem(result);
        }

        [HttpPost("/avisos/navegador/quitar")]
        public async Task<IActionResult> RemoveBrowser(string endpoint)
        {
            await _devices.RemoveAsync(endpoint, UserId);
            return NoContent();
        }

        [HttpGet("/contadores")]
        public async Task<IActionResult> Counters()
        {
            return Json(new CountersModel
            {
                Messages = await _chats.CountUnreadAsync(UserId),
                Notifications = await _notifications.CountUnreadAsync(UserId)
            });
        }
    }
}
