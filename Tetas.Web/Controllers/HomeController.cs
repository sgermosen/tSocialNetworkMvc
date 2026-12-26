namespace Tetas.Web.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Diagnostics;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.Extensions.Options;
    using System.Linq;
    using System.Threading.Tasks;
    using Tetas.Domain.Helpers;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    [AllowAnonymous]
    public class HomeController : PsBaseController
    {
        private readonly ClassService _classes;
        private readonly BrandOptions _brand;

        public HomeController(IUserHelper userHelper, ClassService classes, IOptions<BrandOptions> brand) : base(userHelper)
        {
            _classes = classes;
            _brand = brand.Value;
        }

        [HttpGet("/")]
        public async Task<IActionResult> Index()
        {
            if (User.Identity.IsAuthenticated)
            {
                var today = await _classes.GetTodayAsync(UserId);
                today.IsTeacher = (await CurrentUser())?.Kind == AccountKind.Teacher;
                return View("Today", today);
            }

            return View();
        }

        [HttpGet("/privacidad")]
        public IActionResult Privacy()
        {
            return View();
        }

        [HttpGet("/terminos")]
        public IActionResult Terms()
        {
            return View();
        }

        [HttpGet("/app.webmanifest")]
        [ResponseCache(Duration = 3600)]
        public IActionResult Manifest()
        {
            var icons = new[] { ("/img/icon-192.png", "192x192", "any"), ("/img/icon-512.png", "512x512", "any"), ("/img/icon-mask-512.png", "512x512", "maskable") };
            var manifest = new
            {
                name = _brand.Name,
                short_name = _brand.Name,
                description = "Avisos, tareas, notas y quizzes de tu clase en un solo lugar.",
                lang = "es",
                start_url = "/",
                scope = "/",
                display = "standalone",
                background_color = "#f1f5f2",
                theme_color = "#143d2f",
                icons = icons.Select(i => new { src = i.Item1, sizes = i.Item2, type = "image/png", purpose = i.Item3 })
            };

            return new JsonResult(manifest) { ContentType = "application/manifest+json" };
        }

        [Route("/error/{code:int}")]
        [IgnoreAntiforgeryToken]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error(int code)
        {
            var failed = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
            if (failed?.Path != null && failed.Path.StartsWith("/api/"))
            {
                return StatusCode(500, new { message = "Algo falló de nuestro lado. Inténtalo otra vez en un momento." });
            }

            var original = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
            if (original == null && code != 500)
            {
                Response.StatusCode = code == 403 ? 403 : 404;
            }

            return View(code);
        }
    }
}
