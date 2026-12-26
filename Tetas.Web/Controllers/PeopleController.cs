namespace Tetas.Web.Controllers
{
    using Common.ViewModels;
    using Domain.Helpers;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.RateLimiting;
    using System.Threading.Tasks;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Config;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    public class PeopleController : PsBaseController
    {
        private readonly AccountService _accounts;
        private readonly IModeration _moderation;
        private readonly ModerationService _reports;

        public PeopleController(IUserHelper userHelper, AccountService accounts, IModeration moderation,
            ModerationService reports) : base(userHelper)
        {
            _accounts = accounts;
            _moderation = moderation;
            _reports = reports;
        }

        [HttpGet("/personas/{id}")]
        public async Task<IActionResult> Details(string id)
        {
            var result = await _accounts.GetProfileAsync(id, UserId);
            return result.Succeeded ? View(result.Value) : Problem(result);
        }

        [HttpPost("/personas/{id}/bloquear")]
        public async Task<IActionResult> Block(string id)
        {
            var profile = await _accounts.GetProfileAsync(id, UserId);
            if (!profile.Succeeded || !await _moderation.BlockAsync(UserId, id))
            {
                return NotFound();
            }

            Toast($"Bloqueaste a {profile.Value.Person.Name}. Ya no puede escribirte.");
            return Redirect($"/personas/{id}");
        }

        [HttpPost("/personas/{id}/desbloquear")]
        public async Task<IActionResult> Unblock(string id, string volver)
        {
            await _moderation.UnblockAsync(UserId, id);
            Toast("Listo, ya no está bloqueada.");
            return Redirect(Url.IsLocalUrl(volver) ? volver : $"/personas/{id}");
        }

        [HttpGet("/denunciar")]
        public IActionResult Report(ReportTarget? tipo, string id)
        {
            var form = new ReportForm { Target = tipo, TargetId = id };
            return IsRemote ? PartialView("_Report", form) : View("Report", form);
        }

        [HttpPost("/denunciar")]
        [EnableRateLimiting(RequestLimits.Sensitive)]
        public async Task<IActionResult> Report(ReportForm form)
        {
            if (!ModelState.IsValid)
            {
                return IsRemote ? InvalidForm() : View("Report", form);
            }

            var result = await _reports.ReportAsync(form, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            const string thanks = "Gracias. Vamos a revisarlo y a tomar medidas si hace falta.";
            if (IsRemote)
            {
                return Json(new { toast = thanks });
            }

            Toast(thanks);
            return Redirect("/");
        }
    }
}
