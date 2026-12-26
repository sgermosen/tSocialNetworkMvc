namespace Tetas.Web.Controllers
{
    using Common.ViewModels;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    public class AssignmentsController : PsBaseController
    {
        private readonly AssignmentService _assignments;
        private readonly ClassService _classes;
        private readonly INotification _notifications;
        private readonly IUserClock _clock;

        public AssignmentsController(IUserHelper userHelper, AssignmentService assignments, ClassService classes,
            INotification notifications, IUserClock clock) : base(userHelper)
        {
            _assignments = assignments;
            _classes = classes;
            _notifications = notifications;
            _clock = clock;
        }

        private async Task<GroupDetailModel> LoadClassAsync(long groupId)
        {
            var detail = (await _classes.GetDetailAsync(groupId, UserId)).Value;
            ViewData["Tab"] = "tareas";
            ViewData["Class"] = detail;
            return detail;
        }

        [HttpGet("/clases/{groupId:long}/tareas/nueva")]
        public async Task<IActionResult> Create(long groupId)
        {
            var detail = await LoadClassAsync(groupId);
            if (detail == null || !detail.CanManage)
            {
                return NotFound();
            }

            return View("Edit", new AssignmentForm { DueAt = _clock.Now.Date.AddDays(7).AddHours(23).AddMinutes(59) });
        }

        [HttpPost("/clases/{groupId:long}/tareas/nueva")]
        public async Task<IActionResult> Create(long groupId, AssignmentForm form, List<IFormFile> archivos)
        {
            if (!ModelState.IsValid)
            {
                return InvalidForm();
            }

            form.DueAt = _clock.ToUtc(form.DueAt);
            var result = await _assignments.CreateAsync(groupId, form, archivos, await CurrentUser());
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            Toast("La tarea ya está publicada y avisamos a la clase.");
            return GoTo($"/tareas/{result.Value.Id}");
        }

        [HttpGet("/tareas/{id:long}")]
        public async Task<IActionResult> Details(long id)
        {
            var result = await _assignments.GetAsync(id, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            await LoadClassAsync(result.Value.GroupId);
            await _notifications.MarkTargetReadAsync(UserId, $"/tareas/{id}");
            return View(result.Value);
        }

        [HttpGet("/tareas/{id:long}/editar")]
        public async Task<IActionResult> Edit(long id)
        {
            var result = await _assignments.GetAsync(id, UserId);
            if (!result.Succeeded || !result.Value.CanManage)
            {
                return NotFound();
            }

            var assignment = result.Value;
            await LoadClassAsync(assignment.GroupId);
            ViewData["Assignment"] = assignment;
            return View(new AssignmentForm
            {
                Name = assignment.Title,
                Instructions = assignment.Instructions,
                DueAt = assignment.DueAt.HasValue ? _clock.ToLocal(assignment.DueAt.Value) : null,
                MaxScore = assignment.MaxScore,
                AllowLate = assignment.AllowLate
            });
        }

        [HttpPost("/tareas/{id:long}/editar")]
        public async Task<IActionResult> Edit(long id, AssignmentForm form, List<IFormFile> archivos, List<string> conservar)
        {
            if (!ModelState.IsValid)
            {
                return InvalidForm();
            }

            form.DueAt = _clock.ToUtc(form.DueAt);
            var result = await _assignments.UpdateAsync(id, form, archivos, conservar, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            Toast("Guardamos los cambios de la tarea.");
            return GoTo($"/tareas/{id}");
        }

        [HttpPost("/tareas/{id:long}/eliminar")]
        public async Task<IActionResult> Delete(long id)
        {
            var result = await _assignments.DeleteAsync(id, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            Toast("Eliminaste la tarea.");
            return Redirect($"/clases/{result.Value}/tareas");
        }

        [HttpPost("/tareas/{id:long}/entregar")]
        public async Task<IActionResult> Submit(long id, SubmissionForm form, List<IFormFile> archivos)
        {
            if (!ModelState.IsValid)
            {
                return InvalidForm();
            }

            var result = await _assignments.SubmitAsync(id, form, archivos, await CurrentUser());
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            Toast("¡Entregada! Tu docente ya puede verla.");
            return GoTo($"/tareas/{id}");
        }

        [HttpGet("/tareas/{id:long}/entregas/{studentId}")]
        public async Task<IActionResult> Grade(long id, string studentId)
        {
            var result = await _assignments.GetAsync(id, UserId);
            if (!result.Succeeded || !result.Value.IsStaff)
            {
                return NotFound();
            }

            var submission = result.Value.Submissions.FirstOrDefault(s => s.Student.Id == studentId);
            if (submission == null)
            {
                return NotFound();
            }

            await LoadClassAsync(result.Value.GroupId);
            await _notifications.MarkTargetReadAsync(UserId, $"/tareas/{id}/entregas/{studentId}");
            ViewData["Submission"] = submission;
            return View(result.Value);
        }

        [HttpPost("/tareas/{id:long}/entregas/{studentId}")]
        public async Task<IActionResult> Grade(long id, string studentId, GradeForm form, bool siguiente)
        {
            if (!ModelState.IsValid)
            {
                return InvalidForm();
            }

            var result = await _assignments.GradeAsync(id, studentId, form, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            Toast(form.Return ? "Devolviste la entrega para que la corrija." : "Nota guardada.");
            if (!siguiente)
            {
                return GoTo($"/tareas/{id}");
            }

            var next = (await _assignments.GetAsync(id, UserId)).Value.Submissions
                .FirstOrDefault(s => s.SubmittedAt != null && s.Score == null);
            return GoTo(next == null ? $"/tareas/{id}" : $"/tareas/{id}/entregas/{next.Student.Id}");
        }
    }
}
