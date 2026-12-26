namespace Tetas.Web.Controllers
{
    using Domain.Helpers;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using System.Threading.Tasks;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Config;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    [Authorize(Roles = ConsoleTasks.AdminRole)]
    public class AdminController : PsBaseController
    {
        private const int PageSize = 100;

        private readonly IModeration _moderation;
        private readonly IAccount _accounts;
        private readonly INotification _notifications;

        public AdminController(IUserHelper userHelper, IModeration moderation, IAccount accounts,
            INotification notifications) : base(userHelper)
        {
            _moderation = moderation;
            _accounts = accounts;
            _notifications = notifications;
        }

        [HttpGet(ModerationService.ReportsUrl)]
        public async Task<IActionResult> Index(bool resueltas)
        {
            await _notifications.MarkTargetReadAsync(UserId, ModerationService.ReportsUrl);
            ViewData["Resolved"] = resueltas;
            ViewData["Pending"] = await _moderation.CountPendingAsync();
            return View(await _moderation.GetReportsAsync(!resueltas, PageSize));
        }

        [HttpPost("/admin/denuncias/{id:long}")]
        public async Task<IActionResult> Resolve(long id, ReportStatus decision)
        {
            var report = await _moderation.GetReportAsync(id);
            if (report == null || report.Status != ReportStatus.Pending || decision == ReportStatus.Pending)
            {
                return NotFound();
            }

            if (decision == ReportStatus.UserSuspended)
            {
                var user = await UserHelper.GetUserByIdAsync(report.ReportedUserId);
                if (user == null || user.Id == UserId || await UserHelper.IsUserInRoleAsync(user, ConsoleTasks.AdminRole))
                {
                    Toast("No puedes suspender a otra persona administradora.");
                    return Redirect("/admin");
                }

                await UserHelper.SuspendAsync(user);
                await _accounts.RevokeRefreshTokensAsync(user.Id);
            }

            await _moderation.ResolveAsync(report, decision, UserId);
            Toast(decision switch
            {
                ReportStatus.ContentRemoved => "Quitamos el contenido.",
                ReportStatus.UserSuspended => "Quitamos el contenido y suspendimos la cuenta.",
                _ => "Descartaste la denuncia."
            });
            return Redirect("/admin");
        }
    }
}
