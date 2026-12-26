namespace Tetas.Web.Controllers
{
    using Common.ViewModels;
    using Domain.Helpers;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Helpers;
    using Tetas.Web.Services;

    public class PostsController : PsBaseController
    {
        private readonly PostService _posts;
        private readonly INotification _notifications;

        public PostsController(IUserHelper userHelper, PostService posts, INotification notifications) : base(userHelper)
        {
            _posts = posts;
            _notifications = notifications;
        }

        [HttpGet("/comunidad")]
        public async Task<IActionResult> Community()
        {
            var result = await _posts.GetCommunityAsync(UserId, null);
            return result.Succeeded ? View(result.Value) : Problem(result);
        }

        [HttpGet("/comunidad/publicaciones")]
        public async Task<IActionResult> MoreCommunity(long antes)
        {
            var result = await _posts.GetCommunityAsync(UserId, antes);
            return result.Succeeded ? PartialView("_PostList", result.Value) : Problem(result);
        }

        [HttpPost("/comunidad")]
        public async Task<IActionResult> CreateInCommunity(PostForm form, List<IFormFile> archivos)
        {
            return await CreateAsync(null, form, archivos, "/comunidad");
        }

        [HttpPost("/clases/{groupId:long}/publicaciones")]
        public async Task<IActionResult> Create(long groupId, PostForm form, List<IFormFile> archivos)
        {
            return await CreateAsync(groupId, form, archivos, $"/clases/{groupId}");
        }

        private async Task<IActionResult> CreateAsync(long? groupId, PostForm form, List<IFormFile> files, string back)
        {
            if (!ModelState.IsValid)
            {
                return InvalidForm();
            }

            var result = await _posts.CreateAsync(groupId, form, files, await CurrentUser());
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            return IsRemote ? PartialView("_Post", result.Value) : Redirect(back);
        }

        [HttpGet("/publicaciones/{id:long}")]
        public async Task<IActionResult> Details(long id)
        {
            var result = await _posts.GetAsync(id, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            await _notifications.MarkTargetReadAsync(UserId, $"/publicaciones/{id}");
            return View(result.Value);
        }

        [HttpGet("/publicaciones/{id:long}/comentarios")]
        public async Task<IActionResult> Comments(long id)
        {
            var result = await _posts.GetAsync(id, UserId);
            return result.Succeeded ? PartialView("_Comments", result.Value.Comments) : Problem(result);
        }

        [HttpGet("/publicaciones/{id:long}/editar")]
        public async Task<IActionResult> Edit(long id)
        {
            var result = await _posts.GetAsync(id, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            if (!result.Value.CanEdit)
            {
                return Problem(Result.Forbidden());
            }

            ViewData["Post"] = result.Value;
            return View(new PostForm { Name = result.Value.Title, Body = result.Value.Body, Kind = result.Value.Kind });
        }

        [HttpPost("/publicaciones/{id:long}/editar")]
        public async Task<IActionResult> Edit(long id, PostForm form)
        {
            var result = ModelState.IsValid ? await _posts.UpdateAsync(id, form, UserId) : null;
            if (result == null || result.Status == ResultStatus.Invalid)
            {
                if (result != null)
                {
                    ModelState.AddModelError(nameof(form.Body), result.Message);
                }

                var post = await _posts.GetAsync(id, UserId);
                if (!post.Succeeded)
                {
                    return Problem(post);
                }

                ViewData["Post"] = post.Value;
                return View(form);
            }

            return result.Succeeded ? Redirect($"/publicaciones/{id}") : Problem(result);
        }

        [HttpPost("/publicaciones/{id:long}/eliminar")]
        public async Task<IActionResult> Delete(long id)
        {
            var result = await _posts.DeleteAsync(id, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            if (IsRemote)
            {
                return Content(string.Empty);
            }

            Toast("Eliminaste la publicación.");
            return Redirect(result.Value.GroupId.HasValue ? $"/clases/{result.Value.GroupId}" : "/comunidad");
        }

        [HttpPost("/publicaciones/{id:long}/fijar")]
        public async Task<IActionResult> Pin(long id)
        {
            var result = await _posts.TogglePinAsync(id, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            Toast(result.Value.Pinned ? "Quedó fijada arriba del muro." : "Ya no está fijada.");
            return Redirect($"/clases/{result.Value.GroupId}");
        }

        [HttpPost("/publicaciones/{id:long}/reaccion")]
        public async Task<IActionResult> React(long id, ReactionType tipo)
        {
            var result = await _posts.ReactAsync(id, tipo, await CurrentUser());
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            return IsRemote ? PartialView("_Reactions", result.Value) : Redirect($"/publicaciones/{id}");
        }

        [HttpGet("/publicaciones/{id:long}/vistos")]
        public async Task<IActionResult> Readers(long id)
        {
            var result = await _posts.GetReadersAsync(id, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            ViewData["PostId"] = id;
            return IsRemote ? PartialView("_Readers", result.Value) : View("Readers", result.Value);
        }

        [HttpPost("/publicaciones/{id:long}/comentarios")]
        public async Task<IActionResult> Comment(long id, CommentForm form)
        {
            if (!ModelState.IsValid)
            {
                return InvalidForm();
            }

            var result = await _posts.CommentAsync(id, form, await CurrentUser());
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            return IsRemote ? PartialView("_Comment", result.Value) : Redirect($"/publicaciones/{id}");
        }

        [HttpPost("/comentarios/{id:long}/editar")]
        public async Task<IActionResult> EditComment(long id, CommentForm form)
        {
            if (!ModelState.IsValid)
            {
                return InvalidForm();
            }

            var result = await _posts.UpdateCommentAsync(id, form, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            return IsRemote ? PartialView("_Comment", result.Value) : Redirect($"/publicaciones/{result.Value.PostId}");
        }

        [HttpPost("/comentarios/{id:long}/eliminar")]
        public async Task<IActionResult> DeleteComment(long id)
        {
            var result = await _posts.DeleteCommentAsync(id, UserId);
            if (!result.Succeeded)
            {
                return Problem(result);
            }

            return IsRemote ? Content(string.Empty) : Redirect("/");
        }
    }
}
