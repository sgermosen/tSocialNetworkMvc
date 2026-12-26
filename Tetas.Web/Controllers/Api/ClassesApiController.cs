namespace Tetas.Web.Controllers.Api
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.RateLimiting;
    using Microsoft.Extensions.Options;
    using System.Linq;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Helpers;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Config;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    public class ClassesApiController : ApiBaseController
    {
        private readonly ClassService _classes;
        private readonly IGroup _groups;
        private readonly IPsSelectList _selectList;
        private readonly INotification _notifications;
        private readonly BrandOptions _brand;

        public ClassesApiController(IUserHelper userHelper, ClassService classes, IGroup groups, IPsSelectList selectList,
            INotification notifications, IOptions<BrandOptions> brand) : base(userHelper)
        {
            _classes = classes;
            _groups = groups;
            _selectList = selectList;
            _notifications = notifications;
            _brand = brand.Value;
        }

        private async Task<IActionResult> DetailAsync(long id)
        {
            var result = await _classes.GetDetailAsync(id, UserId);
            if (result.Succeeded && result.Value.IsStaff)
            {
                result.Value.InviteUrl = _brand.Link(Request, $"/unirse/{result.Value.Code}");
            }

            return Answer(result);
        }

        [HttpGet("classes")]
        public async Task<IActionResult> GetAll()
        {
            return Ok(await _groups.GetMyGroupsAsync(UserId));
        }

        [HttpGet("classes/types")]
        public async Task<IActionResult> GetTypes()
        {
            return Ok((await _selectList.GetListGroupTypes()).Select(t => new { t.Id, t.Name }));
        }

        [HttpGet("classes/{id:long}")]
        public async Task<IActionResult> Get(long id)
        {
            await _notifications.MarkTargetReadAsync(UserId, $"/clases/{id}");
            return await DetailAsync(id);
        }

        [HttpPost("classes")]
        public async Task<IActionResult> Create(GroupForm form)
        {
            var group = (await _classes.CreateAsync(form, UserId)).Value;
            return await DetailAsync(group.Id);
        }

        [HttpPut("classes/{id:long}")]
        public async Task<IActionResult> Update(long id, GroupForm form)
        {
            var result = await _classes.UpdateAsync(id, form, UserId);
            return result.Succeeded ? await DetailAsync(id) : Reject(result);
        }

        [HttpPost("classes/{id:long}/archive")]
        public async Task<IActionResult> Archive(long id, bool archived)
        {
            var result = await _classes.SetArchivedAsync(id, archived, UserId);
            return result.Succeeded ? await DetailAsync(id) : Reject(result);
        }

        [HttpPost("classes/{id:long}/mute")]
        public async Task<IActionResult> Mute(long id, bool muted)
        {
            var result = await _classes.SetMutedAsync(id, muted, UserId);
            return result.Succeeded ? await DetailAsync(id) : Reject(result);
        }

        [HttpPost("classes/{id:long}/code")]
        public async Task<IActionResult> RegenerateCode(long id)
        {
            var result = await _classes.RegenerateCodeAsync(id, UserId);
            return result.Succeeded ? await DetailAsync(id) : Reject(result);
        }

        [HttpPost("classes/{id:long}/leave")]
        public async Task<IActionResult> Leave(long id)
        {
            return Answer(await _classes.LeaveAsync(id, UserId));
        }

        [HttpGet("classes/{id:long}/members")]
        public async Task<IActionResult> GetMembers(long id)
        {
            await _notifications.MarkTargetReadAsync(UserId, $"/clases/{id}/personas");
            return Answer(await _classes.GetMembersAsync(id, UserId));
        }

        [HttpPost("classes/{id:long}/members/{memberId:long}/{change}")]
        public async Task<IActionResult> ChangeMember(long id, long memberId, string change, MemberType role)
        {
            var result = change switch
            {
                "approve" => await _classes.ApproveAsync(id, memberId, UserId),
                "remove" => await _classes.RemoveAsync(id, memberId, UserId),
                "ban" => await _classes.SetBanAsync(id, memberId, true, UserId),
                "unban" => await _classes.SetBanAsync(id, memberId, false, UserId),
                "role" => await _classes.SetRoleAsync(id, memberId, role, UserId),
                _ => Result.NotFound()
            };

            return result.Succeeded ? Answer(await _classes.GetMembersAsync(id, UserId)) : Reject(result);
        }

        [HttpGet("classes/{id:long}/grades")]
        public async Task<IActionResult> GetGrades(long id)
        {
            return Answer(await _classes.GetGradebookAsync(id, UserId));
        }

        [AllowAnonymous]
        [HttpGet("join/{code}")]
        [EnableRateLimiting(RequestLimits.Codes)]
        public async Task<IActionResult> Preview(string code)
        {
            var preview = await _groups.GetPreviewAsync(code, UserId);
            if (preview == null)
            {
                return NotFound(new { message = ClassService.Describe(new JoinResult { Status = JoinStatus.NotFound }) });
            }

            if (UserId == null)
            {
                preview.Owner.PictureUrl = null;
            }

            return Ok(preview);
        }

        [HttpPost("join/{code}")]
        [EnableRateLimiting(RequestLimits.Codes)]
        public async Task<IActionResult> Join(string code)
        {
            return Ok(ClassService.ToAnswer(await _classes.JoinAsync(code, await CurrentUser())));
        }
    }
}
