namespace Tetas.Web.Controllers.Api
{
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Helpers;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    public class PostsApiController : ApiBaseController
    {
        private readonly PostService _posts;
        private readonly INotification _notifications;

        public PostsApiController(IUserHelper userHelper, PostService posts, INotification notifications) : base(userHelper)
        {
            _posts = posts;
            _notifications = notifications;
        }

        [HttpGet("classes/{groupId:long}/posts")]
        public async Task<IActionResult> GetWall(long groupId, long? before)
        {
            return Answer(await _posts.GetWallAsync(groupId, UserId, before));
        }

        [HttpPost("classes/{groupId:long}/posts")]
        public async Task<IActionResult> Create(long groupId, [FromForm] PostForm form, List<IFormFile> files)
        {
            return Answer(await _posts.CreateAsync(groupId, form, files, await CurrentUser()));
        }

        [HttpGet("community")]
        public async Task<IActionResult> GetCommunity(long? before)
        {
            return Answer(await _posts.GetCommunityAsync(UserId, before));
        }

        [HttpPost("community")]
        public async Task<IActionResult> CreateInCommunity([FromForm] PostForm form, List<IFormFile> files)
        {
            return Answer(await _posts.CreateAsync(null, form, files, await CurrentUser()));
        }

        [HttpGet("posts/{id:long}")]
        public async Task<IActionResult> Get(long id)
        {
            await _notifications.MarkTargetReadAsync(UserId, $"/publicaciones/{id}");
            return Answer(await _posts.GetAsync(id, UserId));
        }

        [HttpPut("posts/{id:long}")]
        public async Task<IActionResult> Update(long id, PostForm form)
        {
            var result = await _posts.UpdateAsync(id, form, UserId);
            return result.Succeeded ? Answer(await _posts.GetAsync(id, UserId)) : Reject(result);
        }

        [HttpDelete("posts/{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            var result = await _posts.DeleteAsync(id, UserId);
            return result.Succeeded ? NoContent() : Reject(result);
        }

        [HttpPost("posts/{id:long}/pin")]
        public async Task<IActionResult> Pin(long id)
        {
            var result = await _posts.TogglePinAsync(id, UserId);
            return result.Succeeded ? Answer(await _posts.GetAsync(id, UserId)) : Reject(result);
        }

        [HttpPost("posts/{id:long}/reaction")]
        public async Task<IActionResult> React(long id, ReactionType type)
        {
            return Answer(await _posts.ReactAsync(id, type, await CurrentUser()));
        }

        [HttpGet("posts/{id:long}/readers")]
        public async Task<IActionResult> GetReaders(long id)
        {
            return Answer(await _posts.GetReadersAsync(id, UserId));
        }

        [HttpPost("posts/{id:long}/comments")]
        public async Task<IActionResult> Comment(long id, CommentForm form)
        {
            return Answer(await _posts.CommentAsync(id, form, await CurrentUser()));
        }

        [HttpPut("comments/{id:long}")]
        public async Task<IActionResult> UpdateComment(long id, CommentForm form)
        {
            return Answer(await _posts.UpdateCommentAsync(id, form, UserId));
        }

        [HttpDelete("comments/{id:long}")]
        public async Task<IActionResult> DeleteComment(long id)
        {
            return Answer(await _posts.DeleteCommentAsync(id, UserId));
        }
    }
}
