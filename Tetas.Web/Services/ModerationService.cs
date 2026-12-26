namespace Tetas.Web.Services
{
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Config;
    using Tetas.Web.Helpers;

    public class ModerationService
    {
        public const string ReportsUrl = "/admin";

        private readonly IModeration _moderation;
        private readonly IUserHelper _userHelper;
        private readonly INotificationService _notifications;

        public ModerationService(IModeration moderation, IUserHelper userHelper, INotificationService notifications)
        {
            _moderation = moderation;
            _userHelper = userHelper;
            _notifications = notifications;
        }

        public async Task<Result> ReportAsync(ReportForm form, string userId)
        {
            var report = await _moderation.ReportAsync(form, userId);
            if (report == null)
            {
                return Result.NotFound();
            }

            var what = report.Target switch
            {
                ReportTarget.Post => "una publicación",
                ReportTarget.Comment => "un comentario",
                ReportTarget.Message => "un mensaje",
                _ => "el perfil"
            };
            var person = await _userHelper.GetUserByIdAsync(report.ReportedUserId);

            await _notifications.NotifyAsync(await _userHelper.GetIdsInRoleAsync(ConsoleTasks.AdminRole), new Notification
            {
                Kind = NotificationKind.Report,
                Message = $"Denunciaron {what} de {person.DisplayName}",
                Url = ReportsUrl
            });
            return Result.Ok();
        }
    }
}
