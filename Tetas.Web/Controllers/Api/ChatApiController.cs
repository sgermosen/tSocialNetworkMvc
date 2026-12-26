namespace Tetas.Web.Controllers.Api
{
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    public class ChatApiController : ApiBaseController
    {
        private readonly ChatService _chats;

        public ChatApiController(IUserHelper userHelper, ChatService chats) : base(userHelper)
        {
            _chats = chats;
        }

        [HttpGet("chats")]
        public async Task<IActionResult> GetAll()
        {
            return Ok(await _chats.GetConversationsAsync(UserId));
        }

        [HttpGet("contacts")]
        public async Task<IActionResult> GetContacts()
        {
            return Ok(await _chats.GetContactsAsync(UserId));
        }

        [HttpGet("chats/{id:long}")]
        public async Task<IActionResult> Get(long id, long? before)
        {
            return Answer(await _chats.GetAsync(id, UserId, before));
        }

        [HttpPost("chats/with/{userId}")]
        public async Task<IActionResult> Open(string userId)
        {
            var result = await _chats.OpenAsync(UserId, userId);
            return result.Succeeded ? Ok(new { id = result.Value }) : Reject(result);
        }

        [HttpPost("chats/{id:long}/messages")]
        public async Task<IActionResult> Send(long id, [FromForm] MessageForm form, List<IFormFile> files)
        {
            return Answer(await _chats.SendAsync(id, form, files, await CurrentUser()));
        }

        [HttpPost("chats/{id:long}/read")]
        public async Task<IActionResult> Read(long id)
        {
            return Answer(await _chats.MarkReadAsync(id, UserId));
        }

        [HttpDelete("messages/{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            var result = await _chats.DeleteAsync(id, UserId);
            return result.Succeeded ? NoContent() : Reject(result);
        }
    }
}
