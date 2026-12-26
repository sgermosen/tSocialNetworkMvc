namespace Tetas.Web.Services
{
    using Microsoft.AspNetCore.Http;
    using Microsoft.Extensions.Configuration;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Helpers;

    public class PostService
    {
        public const int PageSize = 15;

        private readonly IPost _posts;
        private readonly IGroup _groups;
        private readonly IModeration _moderation;
        private readonly IAttachment _attachments;
        private readonly IFileHelper _files;
        private readonly INotificationService _notifications;
        private readonly WordFilter _words;
        private readonly IConfiguration _configuration;

        public PostService(IPost posts, IGroup groups, IModeration moderation, IAttachment attachments,
            IFileHelper files, INotificationService notifications, WordFilter words, IConfiguration configuration)
        {
            _posts = posts;
            _groups = groups;
            _moderation = moderation;
            _attachments = attachments;
            _files = files;
            _notifications = notifications;
            _words = words;
            _configuration = configuration;
        }

        public bool CommunityEnabled => _configuration.GetValue("Community:Enabled", true);

        private async Task<(Post Post, GroupAccess Access)> FindAsync(long id, string userId)
        {
            var post = await _posts.GetPostByIdAsync(id);
            if (post == null)
            {
                return (null, null);
            }

            if (post.GroupId == null)
            {
                var hidden = !CommunityEnabled || await _moderation.IsBlockedAsync(post.OwnerId, userId);
                return hidden ? (null, null) : (post, null);
            }

            var access = await _groups.GetAccessAsync(post.GroupId.Value, userId);
            return access.IsMember ? (post, access) : (null, null);
        }

        public async Task<Result<List<PostModel>>> GetWallAsync(long groupId, string userId, long? before)
        {
            var access = await _groups.GetAccessAsync(groupId, userId);
            if (!access.IsMember)
            {
                return Result<List<PostModel>>.NotFound();
            }

            var posts = await _posts.GetWallAsync(access, before, PageSize);
            await _posts.MarkReadAsync(posts.Select(p => p.Id), userId);
            return posts;
        }

        public async Task<Result<List<PostModel>>> GetCommunityAsync(string userId, long? before, string ownerId = null)
        {
            if (!CommunityEnabled)
            {
                return Result<List<PostModel>>.NotFound();
            }

            return await _posts.GetCommunityAsync(userId, before, PageSize, ownerId);
        }

        public async Task<Result<PostModel>> GetAsync(long id, string userId, bool allComments = true)
        {
            var (post, access) = await FindAsync(id, userId);
            if (post == null)
            {
                return Result<PostModel>.NotFound();
            }

            var model = await _posts.GetPostModelAsync(post, access, userId, allComments);
            if (post.GroupId.HasValue)
            {
                await _posts.MarkReadAsync(new[] { id }, userId);
            }

            return model;
        }

        public async Task<Result<PostModel>> CreateAsync(long? groupId, PostForm form, IReadOnlyCollection<IFormFile> files, ApplicationUser author)
        {
            GroupAccess access = null;
            if (groupId.HasValue)
            {
                access = await _groups.GetAccessAsync(groupId.Value, author.Id);
                if (!access.IsMember)
                {
                    return Result<PostModel>.NotFound();
                }

                if (!access.CanPost)
                {
                    return Result<PostModel>.Forbidden("En esta clase solo publica el docente.");
                }
            }
            else if (!CommunityEnabled)
            {
                return Result<PostModel>.NotFound();
            }

            if (string.IsNullOrWhiteSpace(form.Body) && (files == null || files.Count == 0))
            {
                return Result<PostModel>.Invalid("Escribe algo o adjunta un archivo antes de publicar.");
            }

            if (_words.Rejects(form.Name, form.Body))
            {
                return Result<PostModel>.Invalid(WordFilter.Message);
            }

            var error = _files.Validate(files);
            if (error != null)
            {
                return Result<PostModel>.Invalid(error);
            }

            var kind = form.Kind;
            if ((access == null || !access.IsStaff) && kind != PostKind.Question)
            {
                kind = PostKind.General;
            }

            List<Attachment> attachments;
            try
            {
                attachments = await _files.SaveAsync(files, author.Id);
            }
            catch (FileException ex)
            {
                return Result<PostModel>.Invalid(ex.Message);
            }

            var post = await _posts.AddAsync(new Post
            {
                OwnerId = author.Id,
                GroupId = groupId,
                Name = form.Name?.Trim() ?? string.Empty,
                Body = form.Body?.Trim() ?? string.Empty,
                Kind = kind,
                Date = DateTime.UtcNow,
                Attachments = attachments
            });

            if (access != null)
            {
                await _notifications.PostCreatedAsync(post, author, access.Group);
            }

            return await _posts.GetPostModelAsync(post, access, author.Id, false);
        }

        public async Task<Result<PostModel>> UpdateAsync(long id, PostForm form, string userId)
        {
            var (post, access) = await FindAsync(id, userId);
            if (post == null)
            {
                return Result<PostModel>.NotFound();
            }

            if (post.OwnerId != userId || (access != null && !access.CanWrite))
            {
                return Result<PostModel>.Forbidden("Solo quien escribió la publicación puede editarla.");
            }

            if (string.IsNullOrWhiteSpace(form.Body) && post.Attachments.Count == 0)
            {
                return Result<PostModel>.Invalid("La publicación no puede quedar vacía.");
            }

            if (_words.Rejects(form.Name, form.Body))
            {
                return Result<PostModel>.Invalid(WordFilter.Message);
            }

            post.Name = form.Name?.Trim() ?? string.Empty;
            post.Body = form.Body?.Trim() ?? string.Empty;
            post.UpdatedDate = DateTime.UtcNow;
            if ((access != null && access.IsStaff) || form.Kind == PostKind.General || form.Kind == PostKind.Question)
            {
                post.Kind = form.Kind;
            }

            await _posts.UpdateAsync(post);
            return await _posts.GetPostModelAsync(post, access, userId, false);
        }

        public async Task<Result<PostModel>> DeleteAsync(long id, string userId)
        {
            var (post, access) = await FindAsync(id, userId);
            if (post == null)
            {
                return Result<PostModel>.NotFound();
            }

            if (post.OwnerId != userId && (access == null || !access.IsStaff))
            {
                return Result<PostModel>.Forbidden();
            }

            _files.Delete(await _attachments.RemoveAsync(post.Attachments));
            post.Deleted = true;
            await _posts.UpdateAsync(post);
            return new PostModel { Id = post.Id, GroupId = post.GroupId };
        }

        public async Task<Result<PostModel>> TogglePinAsync(long id, string userId)
        {
            var (post, access) = await FindAsync(id, userId);
            if (post == null || access == null)
            {
                return Result<PostModel>.NotFound();
            }

            if (!access.CanManage)
            {
                return Result<PostModel>.Forbidden("Solo el docente puede fijar publicaciones.");
            }

            post.Pinned = !post.Pinned;
            await _posts.UpdateAsync(post);
            return await _posts.GetPostModelAsync(post, access, userId, false);
        }

        public async Task<Result<PostModel>> ReactAsync(long id, ReactionType type, ApplicationUser user)
        {
            var (post, access) = await FindAsync(id, user.Id);
            if (post == null)
            {
                return Result<PostModel>.NotFound();
            }

            if (!Enum.IsDefined(type))
            {
                return Result<PostModel>.Invalid("Elige una reacción de la lista.");
            }

            if (access != null && !access.CanWrite)
            {
                return Result<PostModel>.Forbidden();
            }

            var reactions = await _posts.ToggleReactionAsync(id, user.Id, type);
            if (reactions.Any(r => r.Mine))
            {
                await _notifications.ReactedAsync(post, user);
            }

            return await _posts.GetPostModelAsync(post, access, user.Id, false);
        }

        public async Task<Result<CommentModel>> CommentAsync(long id, CommentForm form, ApplicationUser author)
        {
            var (post, access) = await FindAsync(id, author.Id);
            if (post == null)
            {
                return Result<CommentModel>.NotFound();
            }

            if (access != null && !access.CanWrite)
            {
                return Result<CommentModel>.Forbidden();
            }

            if (_words.Rejects(form.Body))
            {
                return Result<CommentModel>.Invalid(WordFilter.Message);
            }

            var comment = await _posts.AddCommentAsync(new PostComment
            {
                PostId = id,
                OwnerId = author.Id,
                Name = author.DisplayName,
                Body = form.Body.Trim(),
                Date = DateTime.UtcNow
            });

            await _notifications.CommentCreatedAsync(post, comment, author);
            return await _posts.GetCommentModelAsync(comment, access, author.Id);
        }

        public async Task<Result<CommentModel>> UpdateCommentAsync(long id, CommentForm form, string userId)
        {
            var comment = await _posts.GetPostCommentByIdAsync(id);
            if (comment?.Post == null)
            {
                return Result<CommentModel>.NotFound();
            }

            var (post, access) = await FindAsync(comment.PostId, userId);
            if (post == null)
            {
                return Result<CommentModel>.NotFound();
            }

            if (comment.OwnerId != userId || (access != null && !access.CanWrite))
            {
                return Result<CommentModel>.Forbidden("Solo quien escribió el comentario puede editarlo.");
            }

            if (_words.Rejects(form.Body))
            {
                return Result<CommentModel>.Invalid(WordFilter.Message);
            }

            comment.Body = form.Body.Trim();
            await _posts.UpdateCommentAsync(comment);
            return await _posts.GetCommentModelAsync(comment, access, userId);
        }

        public async Task<Result> DeleteCommentAsync(long id, string userId)
        {
            var comment = await _posts.GetPostCommentByIdAsync(id);
            if (comment?.Post == null)
            {
                return Result.NotFound();
            }

            var (post, access) = await FindAsync(comment.PostId, userId);
            if (post == null)
            {
                return Result.NotFound();
            }

            if (comment.OwnerId != userId && post.OwnerId != userId && (access == null || !access.IsStaff))
            {
                return Result.Forbidden();
            }

            await _posts.DeleteCommentAsync(comment);
            return Result.Ok();
        }

        public async Task<Result<ReadersModel>> GetReadersAsync(long id, string userId)
        {
            var (post, access) = await FindAsync(id, userId);
            if (post == null || access == null)
            {
                return Result<ReadersModel>.NotFound();
            }

            return access.IsStaff
                ? await _posts.GetReadersAsync(post)
                : Result<ReadersModel>.Forbidden();
        }
    }
}
