namespace Tetas.Repositories.Contracts
{
    using Domain.Entities;
    using Domain.Helpers;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;

    public interface IPost : IRepository<Post>
    {
        Task<List<PostModel>> GetWallAsync(GroupAccess access, long? before, int take);

        Task<List<PostModel>> GetCommunityAsync(string userId, long? before, int take, string ownerId = null);

        Task<List<PostModel>> GetNewsAsync(string userId, int take);

        Task<PostModel> GetPostModelAsync(Post post, GroupAccess access, string userId, bool allComments);

        Task<Post> GetPostByIdAsync(long id);

        Task<PostComment> GetPostCommentByIdAsync(long id);

        Task<PostComment> AddCommentAsync(PostComment comment);

        Task<CommentModel> GetCommentModelAsync(PostComment comment, GroupAccess access, string userId);

        Task<List<string>> GetCommenterIdsAsync(long postId);

        Task DeleteCommentAsync(PostComment comment);

        Task UpdateCommentAsync(PostComment comment);

        Task<List<ReactionModel>> ToggleReactionAsync(long postId, string userId, ReactionType type);

        Task MarkReadAsync(IEnumerable<long> postIds, string userId);

        Task<ReadersModel> GetReadersAsync(Post post);
    }

}
