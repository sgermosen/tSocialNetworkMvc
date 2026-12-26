namespace Tetas.Web.Controllers.Api
{
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    public class AssignmentsApiController : ApiBaseController
    {
        private readonly AssignmentService _assignments;
        private readonly INotification _notifications;

        public AssignmentsApiController(IUserHelper userHelper, AssignmentService assignments, INotification notifications)
            : base(userHelper)
        {
            _assignments = assignments;
            _notifications = notifications;
        }

        private async Task<IActionResult> DetailAsync(long id)
        {
            return Answer(await _assignments.GetAsync(id, UserId));
        }

        [HttpGet("classes/{groupId:long}/assignments")]
        public async Task<IActionResult> GetAll(long groupId)
        {
            return Answer(await _assignments.GetForGroupAsync(groupId, UserId));
        }

        [HttpPost("classes/{groupId:long}/assignments")]
        public async Task<IActionResult> Create(long groupId, [FromForm] AssignmentForm form, List<IFormFile> files)
        {
            form.DueAt = ToUtc(form.DueAt);
            var result = await _assignments.CreateAsync(groupId, form, files, await CurrentUser());
            return result.Succeeded ? await DetailAsync(result.Value.Id) : Reject(result);
        }

        [HttpGet("assignments/{id:long}")]
        public async Task<IActionResult> Get(long id)
        {
            await _notifications.MarkTargetReadAsync(UserId, $"/tareas/{id}");
            return await DetailAsync(id);
        }

        [HttpPut("assignments/{id:long}")]
        public async Task<IActionResult> Update(long id, [FromForm] AssignmentForm form, List<IFormFile> files, [FromForm] List<string> keep)
        {
            form.DueAt = ToUtc(form.DueAt);
            var result = await _assignments.UpdateAsync(id, form, files, keep, UserId);
            return result.Succeeded ? await DetailAsync(id) : Reject(result);
        }

        [HttpDelete("assignments/{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            var result = await _assignments.DeleteAsync(id, UserId);
            return result.Succeeded ? NoContent() : Reject(result);
        }

        [HttpPost("assignments/{id:long}/submission")]
        public async Task<IActionResult> Submit(long id, [FromForm] SubmissionForm form, List<IFormFile> files)
        {
            var result = await _assignments.SubmitAsync(id, form, files, await CurrentUser());
            return result.Succeeded ? await DetailAsync(id) : Reject(result);
        }

        [HttpPost("assignments/{id:long}/submissions/{studentId}")]
        public async Task<IActionResult> Grade(long id, string studentId, GradeForm form)
        {
            var result = await _assignments.GradeAsync(id, studentId, form, UserId);
            if (!result.Succeeded)
            {
                return Reject(result);
            }

            await _notifications.MarkTargetReadAsync(UserId, $"/tareas/{id}/entregas/{studentId}");
            return await DetailAsync(id);
        }

        internal static DateTime? ToUtc(DateTime? value)
        {
            return value == null || value.Value.Kind == DateTimeKind.Utc
                ? value
                : value.Value.Kind == DateTimeKind.Local
                    ? value.Value.ToUniversalTime()
                    : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);
        }
    }
}
