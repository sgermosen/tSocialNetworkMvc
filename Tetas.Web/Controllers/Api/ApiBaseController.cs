namespace Tetas.Web.Controllers.Api
{
    using Microsoft.AspNetCore.Authentication.JwtBearer;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.AspNetCore.Mvc;
    using System.Linq;
    using System.Security.Claims;
    using System.Threading.Tasks;
    using Tetas.Domain.Entities;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    [ApiController]
    [Route("api/v1")]
    [IgnoreAntiforgeryToken]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ApiBaseController : ControllerBase
    {
        protected IUserHelper UserHelper;

        public ApiBaseController(IUserHelper userHelper)
        {
            UserHelper = userHelper;
        }

        protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        protected async Task<ApplicationUser> CurrentUser()
        {
            return await UserHelper.GetUserByIdAsync(UserId);
        }

        protected IActionResult Answer(Result result)
        {
            return result.Succeeded ? NoContent() : Reject(result);
        }

        protected IActionResult Answer<T>(Result<T> result)
        {
            return result.Succeeded ? Ok(result.Value) : Reject(result);
        }

        protected IActionResult Reject(Result result)
        {
            return StatusCode(result.Status switch
            {
                ResultStatus.NotFound => StatusCodes.Status404NotFound,
                ResultStatus.Forbidden => StatusCodes.Status403Forbidden,
                _ => StatusCodes.Status400BadRequest
            }, new { message = result.Message });
        }

        protected IActionResult Reject(string message)
        {
            return BadRequest(new { message });
        }

        protected IActionResult Reject(IdentityResult result)
        {
            return Reject(result.Errors
                .Where(e => e.Code != nameof(IdentityErrorDescriber.DuplicateUserName))
                .Select(e => e.Description).FirstOrDefault() ?? "Revisa los datos.");
        }
    }
}
