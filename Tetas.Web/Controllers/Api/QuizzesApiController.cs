namespace Tetas.Web.Controllers.Api
{
    using Microsoft.AspNetCore.Mvc;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    public class QuizzesApiController : ApiBaseController
    {
        private readonly QuizService _quizzes;
        private readonly INotification _notifications;

        public QuizzesApiController(IUserHelper userHelper, QuizService quizzes, INotification notifications) : base(userHelper)
        {
            _quizzes = quizzes;
            _notifications = notifications;
        }

        private async Task<IActionResult> DetailAsync(long id)
        {
            return Answer(await _quizzes.GetAsync(id, UserId));
        }

        [HttpGet("classes/{groupId:long}/quizzes")]
        public async Task<IActionResult> GetAll(long groupId)
        {
            return Answer(await _quizzes.GetForGroupAsync(groupId, UserId));
        }

        [HttpPost("classes/{groupId:long}/quizzes")]
        public async Task<IActionResult> Create(long groupId, QuizForm form)
        {
            form.ClosesAt = AssignmentsApiController.ToUtc(form.ClosesAt);
            var result = await _quizzes.CreateAsync(groupId, form, UserId);
            return result.Succeeded ? await DetailAsync(result.Value.Id) : Reject(result);
        }

        [HttpGet("quizzes/{id:long}")]
        public async Task<IActionResult> Get(long id)
        {
            await _notifications.MarkTargetReadAsync(UserId, $"/quizzes/{id}");
            return await DetailAsync(id);
        }

        [HttpGet("quizzes/{id:long}/form")]
        public async Task<IActionResult> GetForm(long id)
        {
            var result = await _quizzes.GetFormAsync(id, UserId);
            return result.Succeeded
                ? Ok(new { form = result.Value, locked = await _quizzes.IsLockedAsync(id) })
                : Reject(result);
        }

        [HttpGet("quizzes/{id:long}/report")]
        public async Task<IActionResult> GetReport(long id)
        {
            return Answer(await _quizzes.GetReportAsync(id, UserId));
        }

        [HttpPut("quizzes/{id:long}")]
        public async Task<IActionResult> Update(long id, QuizForm form)
        {
            form.ClosesAt = AssignmentsApiController.ToUtc(form.ClosesAt);
            var result = await _quizzes.UpdateAsync(id, form, UserId);
            return result.Succeeded ? await DetailAsync(id) : Reject(result);
        }

        [HttpPost("quizzes/{id:long}/publish")]
        public async Task<IActionResult> Publish(long id, bool published)
        {
            var result = await _quizzes.SetPublishedAsync(id, published, UserId);
            return result.Succeeded ? await DetailAsync(id) : Reject(result);
        }

        [HttpDelete("quizzes/{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            var result = await _quizzes.DeleteAsync(id, UserId);
            return result.Succeeded ? NoContent() : Reject(result);
        }

        [HttpPost("quizzes/{id:long}/live")]
        public async Task<IActionResult> StartLive(long id)
        {
            var result = await _quizzes.StartLiveAsync(id, UserId);
            return result.Succeeded ? NoContent() : Reject(result);
        }

        [HttpPost("quizzes/{id:long}/attempts")]
        public async Task<IActionResult> Start(long id)
        {
            var result = await _quizzes.StartAsync(id, UserId);
            return result.Succeeded ? Answer(await _quizzes.GetAttemptAsync(result.Value, UserId)) : Reject(result);
        }

        [HttpGet("attempts/{id:long}")]
        public async Task<IActionResult> GetAttempt(long id)
        {
            return Answer(await _quizzes.GetAttemptAsync(id, UserId));
        }

        [HttpPost("attempts/{id:long}/answers")]
        public async Task<IActionResult> Choose(long id, long questionId, long optionId)
        {
            return Answer(await _quizzes.AnswerAsync(id, questionId, optionId, UserId));
        }

        [HttpPost("attempts/{id:long}/finish")]
        public async Task<IActionResult> Finish(long id)
        {
            var result = await _quizzes.FinishAsync(id, UserId);
            return result.Succeeded || result.Status == ResultStatus.Invalid
                ? Answer(await _quizzes.GetAttemptAsync(id, UserId))
                : Reject(result);
        }
    }
}
