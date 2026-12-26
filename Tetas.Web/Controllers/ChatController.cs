namespace Tetas.Web.Controllers
{
    using Common.ViewModels;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    public class ChatController : PsBaseController
    {
        private readonly ChatService _chats;

        public ChatController(IUserHelper userHelper, ChatService chats) : base(userHelper)
        {
            _chats = chats;
        }

        [HttpGet("/mensajes")]
        public async Task<IActionResult> Index()
        {
            return View(new ChatPage { Conversations = await _chats.GetConversationsAsync(UserId) });
        }

        [HttpGet("/mensajes/lista")]
        public async Task<IActionResult> Inbox(long? actual)
        {
            return PartialView("_Inbox", new ChatPage
            {
                Conversations = await _chats.GetConversationsAsync(UserId),
                Chat = actual.HasValue ? new ChatModel { Id = actual.Value } : null
            });
        }

        [HttpGet("/mensajes/{id:long}")]
        public async Task<IActionResult> Conversation(long id)
        {
            var result = await _chats.GetAsync(id, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            return View("Index", new ChatPage
            {
                Conversations = await _chats.GetConversationsAsync(UserId),
                Chat = result.Value
            });
        }

        [HttpGet("/mensajes/{id:long}/anteriores")]
        public async Task<IActionResult> Older(long id, long antes)
        {
            var result = await _chats.GetAsync(id, UserId, antes);
            return result.Succeeded ? PartialView("_Messages", result.Value) : Problem(result);
        }

        [HttpGet("/mensajes/nuevo")]
        public async Task<IActionResult> New()
        {
            return View(await _chats.GetContactsAsync(UserId));
        }

        [HttpPost("/mensajes/con/{userId}")]
        public async Task<IActionResult> Open(string userId)
        {
            var result = await _chats.OpenAsync(UserId, userId);
            if (result.Succeeded)
            {
                return Redirect($"/mensajes/{result.Value}");
            }

            Toast(result.Message);
            return Redirect("/mensajes/nuevo");
        }

        [HttpPost("/mensajes/{id:long}")]
        public async Task<IActionResult> Send(long id, MessageForm form, List<IFormFile> archivos)
        {
            if (!ModelState.IsValid)
            {
                return InvalidForm();
            }

            var result = await _chats.SendAsync(id, form, archivos, await CurrentUser());
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            return IsRemote ? PartialView("_Message", result.Value) : Redirect($"/mensajes/{id}");
        }

        [HttpGet("/mensajes/ver/{messageId:long}")]
        public async Task<IActionResult> Message(long messageId)
        {
            var result = await _chats.GetMessageAsync(messageId, UserId);
            return result.Succeeded ? PartialView("_Message", result.Value) : Problem(result);
        }

        [HttpPost("/mensajes/{id:long}/leido")]
        public async Task<IActionResult> Read(long id)
        {
            var result = await _chats.MarkReadAsync(id, UserId);
            return result.Succeeded ? NoContent() : Problem(result);
        }

        [HttpPost("/mensajes/eliminar/{messageId:long}")]
        public async Task<IActionResult> Delete(long messageId)
        {
            var result = await _chats.DeleteAsync(messageId, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            return IsRemote ? NoContent() : Redirect($"/mensajes/{result.Value}");
        }
    }
}
