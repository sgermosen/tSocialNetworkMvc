namespace Tetas.Web.Controllers
{
    using Common.ViewModels;
    using Microsoft.AspNetCore.Mvc;
    using System.Threading.Tasks;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    public class QuizzesController : PsBaseController
    {
        private readonly QuizService _quizzes;
        private readonly ClassService _classes;
        private readonly INotification _notifications;
        private readonly IUserClock _clock;

        public QuizzesController(IUserHelper userHelper, QuizService quizzes, ClassService classes,
            INotification notifications, IUserClock clock) : base(userHelper)
        {
            _quizzes = quizzes;
            _classes = classes;
            _notifications = notifications;
            _clock = clock;
        }

        private async Task<GroupDetailModel> LoadClassAsync(long groupId)
        {
            var detail = (await _classes.GetDetailAsync(groupId, UserId)).Value;
            ViewData["Tab"] = "quizzes";
            ViewData["Class"] = detail;
            return detail;
        }

        [HttpGet("/clases/{groupId:long}/quizzes/nuevo")]
        public async Task<IActionResult> Create(long groupId)
        {
            var detail = await LoadClassAsync(groupId);
            if (detail == null || !detail.CanManage)
            {
                return NotFound();
            }

            return View("Edit", new QuizForm { Questions = { NewQuestion() } });
        }

        private static QuestionForm NewQuestion()
        {
            return new QuestionForm { Options = { new OptionForm(), new OptionForm(), new OptionForm(), new OptionForm() } };
        }

        [HttpPost("/clases/{groupId:long}/quizzes/nuevo")]
        public async Task<IActionResult> Create(long groupId, QuizForm form)
        {
            if (!ModelState.IsValid)
            {
                return InvalidForm();
            }

            form.ClosesAt = _clock.ToUtc(form.ClosesAt);
            var result = await _quizzes.CreateAsync(groupId, form, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            Toast(form.Published ? "El quiz ya está publicado y avisamos a la clase." : "Guardamos el quiz como borrador.");
            return GoTo($"/quizzes/{result.Value.Id}");
        }

        [HttpGet("/quizzes/{id:long}")]
        public async Task<IActionResult> Details(long id)
        {
            var result = await _quizzes.GetAsync(id, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            await LoadClassAsync(result.Value.GroupId);
            await _notifications.MarkTargetReadAsync(UserId, $"/quizzes/{id}");

            return result.Value.IsStaff
                ? View("Report", (await _quizzes.GetReportAsync(id, UserId)).Value)
                : View(result.Value);
        }

        [HttpGet("/quizzes/{id:long}/editar")]
        public async Task<IActionResult> Edit(long id)
        {
            var form = await _quizzes.GetFormAsync(id, UserId);
            var quiz = await _quizzes.GetAsync(id, UserId);
            if (!form.Succeeded || !quiz.Succeeded)
            {
                return NotFound();
            }

            await LoadClassAsync(quiz.Value.GroupId);
            ViewData["Quiz"] = quiz.Value;
            ViewData["Locked"] = await _quizzes.IsLockedAsync(id);
            if (form.Value.ClosesAt.HasValue)
            {
                form.Value.ClosesAt = _clock.ToLocal(form.Value.ClosesAt.Value);
            }

            return View(form.Value);
        }

        [HttpPost("/quizzes/{id:long}/editar")]
        public async Task<IActionResult> Edit(long id, QuizForm form)
        {
            if (!ModelState.IsValid)
            {
                return InvalidForm();
            }

            form.ClosesAt = _clock.ToUtc(form.ClosesAt);
            var result = await _quizzes.UpdateAsync(id, form, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            Toast("Guardamos los cambios del quiz.");
            return GoTo($"/quizzes/{id}");
        }

        [HttpPost("/quizzes/{id:long}/publicar")]
        public async Task<IActionResult> Publish(long id, bool publicado)
        {
            var result = await _quizzes.SetPublishedAsync(id, publicado, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            Toast(publicado ? "El quiz ya está publicado y avisamos a la clase." : "El quiz volvió a ser borrador.");
            return Redirect($"/quizzes/{id}");
        }

        [HttpPost("/quizzes/{id:long}/eliminar")]
        public async Task<IActionResult> Delete(long id)
        {
            var result = await _quizzes.DeleteAsync(id, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            Toast("Eliminaste el quiz.");
            return Redirect($"/clases/{result.Value}/quizzes");
        }

        [HttpPost("/quizzes/{id:long}/empezar")]
        public async Task<IActionResult> Start(long id)
        {
            var result = await _quizzes.StartAsync(id, UserId);
            if (result.Succeeded)
            {
                return Redirect($"/intentos/{result.Value}");
            }

            if (result.Status == ResultStatus.NotFound)
            {
                return NotFound();
            }

            Toast(result.Message);
            return Redirect($"/quizzes/{id}");
        }

        [HttpGet("/intentos/{id:long}")]
        public async Task<IActionResult> Attempt(long id)
        {
            var result = await _quizzes.GetAttemptAsync(id, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            await LoadClassAsync(result.Value.Quiz.GroupId);
            return View(result.Value.FinishedAt.HasValue ? "Review" : "Attempt", result.Value);
        }

        [HttpPost("/intentos/{id:long}/responder")]
        public async Task<IActionResult> Answer(long id, long pregunta, long opcion)
        {
            var result = await _quizzes.AnswerAsync(id, pregunta, opcion, UserId);
            return result.Succeeded ? NoContent() : Problem(result);
        }

        [HttpPost("/intentos/{id:long}/terminar")]
        public async Task<IActionResult> Finish(long id)
        {
            var result = await _quizzes.FinishAsync(id, UserId);
            return result.Succeeded || result.Status == ResultStatus.Invalid
                ? Redirect($"/intentos/{id}")
                : Problem(result);
        }

        [HttpPost("/quizzes/{id:long}/en-vivo")]
        public async Task<IActionResult> StartLive(long id)
        {
            var result = await _quizzes.StartLiveAsync(id, UserId);
            return result.Succeeded ? Redirect($"/quizzes/{id}/en-vivo") : Problem(result);
        }

        [HttpGet("/quizzes/{id:long}/en-vivo")]
        public async Task<IActionResult> Live(long id)
        {
            var result = await _quizzes.GetAsync(id, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            await _notifications.MarkTargetReadAsync(UserId, $"/quizzes/{id}/en-vivo");
            if (!_quizzes.IsLive(id))
            {
                Toast("Este quiz no está en vivo ahora mismo.");
                return Redirect($"/quizzes/{id}");
            }

            return View(result.Value);
        }
    }
}
