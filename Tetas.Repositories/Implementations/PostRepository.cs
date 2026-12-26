namespace Tetas.Repositories.Implementations
{
    using Contracts;
    using Domain.Entities;
    using Domain.Helpers;
    using Infraestructure;
    using Microsoft.EntityFrameworkCore;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;

    public class PostRepository : Repository<Post>, IPost
    {
        private const int PreviewComments = 2;

        private readonly ApplicationDbContext _context;

        public PostRepository(ApplicationDbContext context) : base(context)//, IUserHelper userHelper) : base(context)
        {
            _context = context;
        }

        public async Task<List<PostModel>> GetWallAsync(GroupAccess access, long? before, int take)
        {
            var userId = access.Member.UserId;
            var blocked = await GetBlockedClassmatesAsync(access.Group.Id, userId);
            var query = _context.Posts
                .Where(p => p.GroupId == access.Group.Id && !blocked.Contains(p.OwnerId));

            var posts = new List<Post>();
            if (before == null)
            {
                posts.AddRange(await WithDetails(query.Where(p => p.Pinned))
                    .OrderByDescending(p => p.Id).ToListAsync());
            }

            posts.AddRange(await WithDetails(query.Where(p => !p.Pinned && (before == null || p.Id < before)))
                .OrderByDescending(p => p.Id).Take(take).ToListAsync());

            return await BuildAsync(posts, new Dictionary<long, GroupAccess> { [access.Group.Id] = access }, userId, blocked, false);
        }

        public async Task<List<PostModel>> GetCommunityAsync(string userId, long? before, int take, string ownerId = null)
        {
            var hidden = await GetHiddenIdsAsync(userId);
            var posts = await WithDetails(_context.Posts
                    .Where(p => p.GroupId == null && !hidden.Contains(p.OwnerId)
                                && (ownerId == null || p.OwnerId == ownerId)
                                && (before == null || p.Id < before)))
                .OrderByDescending(p => p.Id).Take(take).ToListAsync();

            return await BuildAsync(posts, new Dictionary<long, GroupAccess>(), userId, hidden, false);
        }

        public async Task<List<PostModel>> GetNewsAsync(string userId, int take)
        {
            var members = await _context.GroupMembers.AsNoTracking()
                .Include(m => m.Group)
                .Where(m => m.UserId == userId && m.State && !m.Banned && !m.Group.Archived && !m.Group.Deleted)
                .ToListAsync();

            var groupIds = members.Select(m => (long?)m.GroupId).ToList();
            var since = DateTime.UtcNow.AddDays(-14);
            var blocked = await _context.UserBlocks
                .Where(b => b.BlockerId == userId).Select(b => b.BlockedId).ToListAsync();

            var posts = await WithDetails(_context.Posts
                    .Where(p => groupIds.Contains(p.GroupId) && p.OwnerId != userId && p.Date >= since
                                && !blocked.Contains(p.OwnerId)))
                .OrderByDescending(p => p.Id).Take(take).ToListAsync();

            var access = members.ToDictionary(m => m.GroupId, m => new GroupAccess { Group = m.Group, Member = m });
            return await BuildAsync(posts, access, userId, blocked, false);
        }

        public async Task<PostModel> GetPostModelAsync(Post post, GroupAccess access, string userId, bool allComments)
        {
            var hidden = post.GroupId == null
                ? await GetHiddenIdsAsync(userId)
                : await GetBlockedClassmatesAsync(post.GroupId.Value, userId);

            var full = await WithDetails(_context.Posts.Where(p => p.Id == post.Id)).ToListAsync();
            var groups = access == null
                ? new Dictionary<long, GroupAccess>()
                : new Dictionary<long, GroupAccess> { [access.Group.Id] = access };

            return (await BuildAsync(full, groups, userId, hidden, allComments)).FirstOrDefault();
        }

        private static IQueryable<Post> WithDetails(IQueryable<Post> posts)
        {
            return posts.AsNoTracking()
                .Include(p => p.Owner)
                .Include(p => p.Group)
                .Include(p => p.Reactions)
                .Include(p => p.Attachments)
                .AsSplitQuery();
        }

        private async Task<List<PostModel>> BuildAsync(List<Post> posts, Dictionary<long, GroupAccess> groups,
            string userId, ICollection<string> hidden, bool allComments)
        {
            var ids = posts.Select(p => p.Id).ToList();
            var groupIds = groups.Keys.ToList();

            var commentCounts = await _context.PostComments
                .Where(c => ids.Contains(c.PostId) && !hidden.Contains(c.OwnerId))
                .GroupBy(c => c.PostId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            var comments = await _context.PostComments.AsNoTracking()
                .Include(c => c.Owner)
                .Where(c => ids.Contains(c.PostId) && !hidden.Contains(c.OwnerId)
                            && (allComments || _context.PostComments
                                .Count(x => x.PostId == c.PostId && x.Id > c.Id && !hidden.Contains(x.OwnerId)) < PreviewComments))
                .OrderBy(c => c.Id)
                .ToListAsync();

            var myReads = await _context.PostReads
                .Where(r => r.UserId == userId && ids.Contains(r.PostId))
                .Select(r => r.PostId)
                .ToListAsync();

            var staff = (await _context.GroupMembers
                    .Where(m => groupIds.Contains(m.GroupId)
                                && (m.MemberType == MemberType.Admin || m.MemberType == MemberType.Moderator))
                    .Select(m => new { m.GroupId, m.UserId })
                    .ToListAsync())
                .Select(x => (x.GroupId, x.UserId)).ToHashSet();

            var staffGroupIds = groups.Values.Where(a => a.IsStaff).Select(a => a.Group.Id).ToList();
            var audience = await _context.GroupMembers
                .Where(m => staffGroupIds.Contains(m.GroupId) && m.State && !m.Banned && m.MemberType == MemberType.Publisher)
                .GroupBy(m => m.GroupId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            var reads = await _context.PostReads
                .Where(r => ids.Contains(r.PostId) && r.Post.GroupId != null && staffGroupIds.Contains(r.Post.GroupId.Value)
                            && _context.GroupMembers.Any(m => m.GroupId == r.Post.GroupId && m.UserId == r.UserId
                                                              && m.State && !m.Banned && m.MemberType == MemberType.Publisher))
                .GroupBy(r => r.PostId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            return posts.Select(p =>
            {
                GroupAccess access = null;
                if (p.GroupId.HasValue)
                {
                    groups.TryGetValue(p.GroupId.Value, out access);
                }

                var mine = p.OwnerId == userId;
                var open = access == null ? p.GroupId == null : access.CanWrite;

                return new PostModel
                {
                    Id = p.Id,
                    GroupId = p.GroupId,
                    GroupName = p.Group?.Name,
                    GroupColor = p.Group?.Color,
                    Owner = PersonModel.From(p.Owner),
                    OwnerIsStaff = p.GroupId.HasValue && staff.Contains((p.GroupId.Value, p.OwnerId)),
                    Title = p.Name,
                    Body = p.Body,
                    Kind = p.Kind,
                    Pinned = p.Pinned,
                    Date = p.Date,
                    UpdatedDate = p.UpdatedDate,
                    Attachments = AttachmentModel.From(p.Attachments),
                    Reactions = Summarize(p.Reactions, userId),
                    CommentCount = commentCounts.GetValueOrDefault(p.Id),
                    Comments = comments.Where(c => c.PostId == p.Id)
                        .Select(c => ToModel(c, access, staff, userId, mine)).ToList(),
                    ReadCount = reads.GetValueOrDefault(p.Id),
                    AudienceCount = p.GroupId.HasValue ? audience.GetValueOrDefault(p.GroupId.Value) : 0,
                    IsNew = access != null && !mine && p.Date >= access.Member.ApplicationDate && !myReads.Contains(p.Id),
                    IsMine = mine,
                    CanEdit = mine && open,
                    CanDelete = mine || (access != null && access.IsStaff),
                    CanPin = access != null && access.CanManage,
                    CanComment = open,
                    ShowReads = access != null && access.IsStaff && staff.Contains((access.Group.Id, p.OwnerId))
                };
            }).ToList();
        }

        private static CommentModel ToModel(PostComment comment, GroupAccess access, HashSet<(long, string)> staff,
            string userId, bool ownsPost)
        {
            return new CommentModel
            {
                Id = comment.Id,
                PostId = comment.PostId,
                Owner = PersonModel.From(comment.Owner),
                OwnerIsStaff = access != null && staff.Contains((access.Group.Id, comment.OwnerId)),
                Body = comment.Body,
                Date = comment.Date,
                UpdatedDate = comment.UpdatedDate,
                IsMine = comment.OwnerId == userId,
                CanDelete = comment.OwnerId == userId || ownsPost || (access != null && access.IsStaff)
            };
        }

        private static List<ReactionModel> Summarize(IEnumerable<Reaction> reactions, string userId)
        {
            return (reactions ?? Enumerable.Empty<Reaction>())
                .GroupBy(r => r.Type)
                .OrderBy(g => g.Key)
                .Select(g => new ReactionModel
                {
                    Type = g.Key,
                    Count = g.Count(),
                    Mine = g.Any(r => r.OwnerId == userId)
                }).ToList();
        }

        public async Task<Post> GetPostByIdAsync(long id)
        {
            return await _context.Posts
                .Include(p => p.Owner)
                .Include(p => p.Attachments)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<PostComment> GetPostCommentByIdAsync(long id)
        {
            return await _context.PostComments
                .Include(p => p.Post)
                .Include(p => p.Owner)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<PostComment> AddCommentAsync(PostComment comment)
        {
            _context.Add(comment);
            await _context.SaveChangesAsync();
            return comment;
        }

        public async Task<CommentModel> GetCommentModelAsync(PostComment comment, GroupAccess access, string userId)
        {
            var full = await _context.PostComments.AsNoTracking()
                .Include(c => c.Owner)
                .Include(c => c.Post)
                .FirstAsync(c => c.Id == comment.Id);

            var staff = new HashSet<(long, string)>();
            if (access != null)
            {
                staff = (await _context.GroupMembers
                        .Where(m => m.GroupId == access.Group.Id
                                    && (m.MemberType == MemberType.Admin || m.MemberType == MemberType.Moderator))
                        .Select(m => m.UserId).ToListAsync())
                    .Select(x => (access.Group.Id, x)).ToHashSet();
            }

            return ToModel(full, access, staff, userId, full.Post.OwnerId == userId);
        }

        public async Task<List<string>> GetCommenterIdsAsync(long postId)
        {
            return await _context.PostComments
                .Where(c => c.PostId == postId)
                .Select(c => c.OwnerId)
                .Distinct()
                .ToListAsync();
        }

        public async Task DeleteCommentAsync(PostComment comment)
        {
            //_context.PostComments.Remove(comment);
            //int result = await _context.SaveChangesAsync();
            //return result > 0;
            comment.Deleted = true;
            await _context.SaveChangesAsync();
        }

        public async Task UpdateCommentAsync(PostComment comment)
        {
            comment.UpdatedDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        public async Task<List<ReactionModel>> ToggleReactionAsync(long postId, string userId, ReactionType type)
        {
            var existing = await _context.Reactions
                .FirstOrDefaultAsync(r => r.PostId == postId && r.OwnerId == userId);

            if (existing == null)
            {
                _context.Reactions.Add(new Reaction
                {
                    PostId = postId,
                    OwnerId = userId,
                    Type = type,
                    Date = DateTime.UtcNow
                });
            }
            else if (existing.Type == type)
            {
                _context.Reactions.Remove(existing);
            }
            else
            {
                existing.Type = type;
                existing.Date = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            var reactions = await _context.Reactions.AsNoTracking()
                .Where(r => r.PostId == postId).ToListAsync();
            return Summarize(reactions, userId);
        }

        public async Task MarkReadAsync(IEnumerable<long> postIds, string userId)
        {
            var ids = postIds.Distinct().ToList();
            var known = await _context.PostReads
                .Where(r => r.UserId == userId && ids.Contains(r.PostId))
                .Select(r => r.PostId)
                .ToListAsync();

            var missing = ids.Except(known).ToList();
            if (missing.Count == 0)
            {
                return;
            }

            var now = DateTime.UtcNow;
            _context.PostReads.AddRange(missing.Select(id => new PostRead { PostId = id, UserId = userId, ReadAt = now }));

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                _context.ChangeTracker.Clear();
            }
        }

        public async Task<ReadersModel> GetReadersAsync(Post post)
        {
            var students = await _context.GroupMembers.AsNoTracking()
                .Include(m => m.User)
                .Where(m => m.GroupId == post.GroupId && m.State && !m.Banned && m.MemberType == MemberType.Publisher)
                .OrderBy(m => m.User.Lastname).ThenBy(m => m.User.Name)
                .ToListAsync();

            var reads = (await _context.PostReads
                .Where(r => r.PostId == post.Id)
                .Select(r => r.UserId)
                .ToListAsync()).ToHashSet();

            return new ReadersModel
            {
                Read = students.Where(m => reads.Contains(m.UserId)).Select(m => PersonModel.From(m.User)).ToList(),
                Unread = students.Where(m => !reads.Contains(m.UserId)).Select(m => PersonModel.From(m.User)).ToList()
            };
        }

        private async Task<List<string>> GetHiddenIdsAsync(string userId)
        {
            return await _context.UserBlocks
                .Where(b => b.BlockerId == userId || b.BlockedId == userId)
                .Select(b => b.BlockerId == userId ? b.BlockedId : b.BlockerId)
                .ToListAsync();
        }

        private async Task<List<string>> GetBlockedClassmatesAsync(long groupId, string userId)
        {
            return await _context.UserBlocks
                .Where(b => b.BlockerId == userId
                            && !_context.GroupMembers.Any(m => m.GroupId == groupId && m.UserId == b.BlockedId
                                                               && (m.MemberType == MemberType.Admin || m.MemberType == MemberType.Moderator)))
                .Select(b => b.BlockedId)
                .ToListAsync();
        }
    }

}
