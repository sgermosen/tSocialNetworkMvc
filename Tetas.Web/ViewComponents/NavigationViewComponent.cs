namespace Tetas.Web.ViewComponents
{
    using Microsoft.AspNetCore.Mvc;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Claims;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Config;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    public class NavigationModel
    {
        public PersonModel Me { get; set; }

        public List<GroupCardModel> Groups { get; set; }

        public CountersModel Counters { get; set; }

        public bool IsAdmin { get; set; }

        public int Reports { get; set; }

        public bool Community { get; set; }

        public string Section { get; set; }

        public string Path { get; set; }
    }

    public class NavigationViewComponent : ViewComponent
    {
        private readonly IUserHelper _userHelper;
        private readonly IGroup _groups;
        private readonly IChat _chats;
        private readonly INotification _notifications;
        private readonly IModeration _moderation;
        private readonly PostService _posts;

        public NavigationViewComponent(IUserHelper userHelper, IGroup groups, IChat chats, INotification notifications,
            IModeration moderation, PostService posts)
        {
            _userHelper = userHelper;
            _groups = groups;
            _chats = chats;
            _notifications = notifications;
            _moderation = moderation;
            _posts = posts;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = HttpContext.User.IsInRole(ConsoleTasks.AdminRole);
            var path = Request.Path.Value ?? "/";

            return View(new NavigationModel
            {
                Me = PersonModel.From(await _userHelper.GetUserByIdAsync(userId)),
                Groups = (await _groups.GetMyGroupsAsync(userId)).Where(g => !g.Archived).ToList(),
                Counters = new CountersModel
                {
                    Messages = await _chats.CountUnreadAsync(userId),
                    Notifications = await _notifications.CountUnreadAsync(userId)
                },
                IsAdmin = isAdmin,
                Reports = isAdmin ? await _moderation.CountPendingAsync() : 0,
                Community = _posts.CommunityEnabled,
                Path = path,
                Section = SectionOf(path)
            });
        }

        private static string SectionOf(string path)
        {
            var first = path.Trim('/').Split('/')[0];
            return first switch
            {
                "" => "hoy",
                "clases" or "tareas" or "quizzes" or "intentos" or "unirse" => "clases",
                "mensajes" => "mensajes",
                "avisos" => "avisos",
                "comunidad" => "comunidad",
                "admin" => "admin",
                "cuenta" => "cuenta",
                _ => null
            };
        }
    }
}
