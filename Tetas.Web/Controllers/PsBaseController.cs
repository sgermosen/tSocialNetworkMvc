namespace Tetas.Web.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using System.Security.Claims;
    using System.Threading.Tasks;
    using Tetas.Domain.Entities;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    [Authorize]
    public class PsBaseController : Controller
    {
        public const string Reason = "Reason";

        protected IUserHelper UserHelper;

        public PsBaseController(IUserHelper userHelper)
        {
            UserHelper = userHelper;
        }

        protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        protected bool IsRemote => Request.Headers["X-Requested-With"] == "fetch";

        protected async Task<ApplicationUser> CurrentUser()
        {
            return await UserHelper.GetUserByIdAsync(UserId);
        }

        protected void Toast(string message)
        {
            TempData["Toast"] = message;
        }

        protected IActionResult Problem(Result result)
        {
            if (IsRemote)
            {
                var code = result.Status switch
                {
                    ResultStatus.NotFound => StatusCodes.Status404NotFound,
                    ResultStatus.Forbidden => StatusCodes.Status403Forbidden,
                    _ => StatusCodes.Status400BadRequest
                };

                return new ContentResult { StatusCode = code, Content = result.Message, ContentType = "text/plain; charset=utf-8" };
            }

            if (result.Status != ResultStatus.NotFound)
            {
                HttpContext.Items[Reason] = result.Message;
            }

            return result.Status switch
            {
                ResultStatus.NotFound => NotFound(),
                ResultStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden),
                _ => BadRequest()
            };
        }

        protected IActionResult InvalidForm()
        {
            foreach (var entry in ModelState.Values)
            {
                foreach (var error in entry.Errors)
                {
                    if (!string.IsNullOrEmpty(error.ErrorMessage))
                    {
                        return Problem(Result.Invalid(error.ErrorMessage));
                    }
                }
            }

            return Problem(Result.Invalid("Revisa los datos."));
        }

        protected IActionResult GoTo(string url)
        {
            return IsRemote ? Json(new { redirect = url }) : Redirect(url);
        }
    }
}
