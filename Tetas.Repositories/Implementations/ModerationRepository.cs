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

    public class ModerationRepository : IModeration
    {
        private const int MaxSnapshot = 1000;

        private readonly ApplicationDbContext _context;

        public ModerationRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> BlockAsync(string blockerId, string blockedId)
        {
            if (string.IsNullOrEmpty(blockerId) || string.IsNullOrEmpty(blockedId) || blockerId == blockedId)
            {
                return false;
            }

            if (!await IsBlockedAsync(blockerId, blockedId))
            {
                _context.UserBlocks.Add(new UserBlock
                {
                    BlockerId = blockerId,
                    BlockedId = blockedId,
                    CreatedAt = DateTime.UtcNow
                });
                await _context.SaveChangesAsync();
            }

            return true;
        }

        public async Task<bool> UnblockAsync(string blockerId, string blockedId)
        {
            return await _context.UserBlocks
                .Where(b => b.BlockerId == blockerId && b.BlockedId == blockedId)
                .ExecuteDeleteAsync() > 0;
        }

        public async Task<bool> IsBlockedAsync(string blockerId, string blockedId)
        {
            return await _context.UserBlocks
                .AnyAsync(b => b.BlockerId == blockerId && b.BlockedId == blockedId);
        }

        public async Task<List<PersonModel>> GetBlockedUsersAsync(string blockerId)
        {
            var users = await _context.UserBlocks.AsNoTracking()
                .Where(b => b.BlockerId == blockerId)
                .Select(b => b.Blocked)
                .ToListAsync();

            return users.Select(PersonModel.From).OrderBy(p => p.Name).ToList();
        }

        public async Task<Report> ReportAsync(ReportForm form, string reporterId)
        {
            var report = await BuildReportAsync(form, reporterId);
            if (report == null || report.ReportedUserId == reporterId)
            {
                return null;
            }

            var previous = await _context.Reports.FirstOrDefaultAsync(r => r.ReporterId == reporterId
                && r.Target == report.Target && r.TargetId == report.TargetId && r.Status == ReportStatus.Pending);

            if (previous != null)
            {
                return previous;
            }

            _context.Reports.Add(report);
            await _context.SaveChangesAsync();
            return report;
        }

        private async Task<Report> BuildReportAsync(ReportForm form, string reporterId)
        {
            long.TryParse(form.TargetId, out var id);
            string userId = null;
            string snapshot = null;

            switch (form.Target)
            {
                case ReportTarget.Post:
                    var post = await _context.Posts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
                    if (post != null && await CanSeeAsync(post.GroupId, reporterId))
                    {
                        userId = post.OwnerId;
                        snapshot = string.IsNullOrEmpty(post.Name) ? post.Body : $"{post.Name}\n{post.Body}";
                    }
                    break;
                case ReportTarget.Comment:
                    var comment = await _context.PostComments.AsNoTracking()
                        .Include(c => c.Post).FirstOrDefaultAsync(c => c.Id == id);
                    if (comment != null && await CanSeeAsync(comment.Post.GroupId, reporterId))
                    {
                        userId = comment.OwnerId;
                        snapshot = comment.Body;
                    }
                    break;
                case ReportTarget.Message:
                    var message = await _context.ChatMessages.AsNoTracking()
                        .FirstOrDefaultAsync(m => m.Id == id && !m.Deleted
                            && (m.Conversation.FirstUserId == reporterId || m.Conversation.SecondUserId == reporterId));
                    userId = message?.SenderId;
                    snapshot = message?.Body;
                    break;
                case ReportTarget.User:
                    var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == form.TargetId && !u.Closed);
                    userId = user?.Id;
                    snapshot = user == null ? null : $"{user.DisplayName}\n{user.Bio}";
                    break;
            }

            if (userId == null)
            {
                return null;
            }

            return new Report
            {
                ReporterId = reporterId,
                Target = form.Target.Value,
                TargetId = form.TargetId,
                ReportedUserId = userId,
                Snapshot = Cut(string.IsNullOrWhiteSpace(snapshot) ? "(solo archivos)" : snapshot),
                Reason = form.Reason.Trim(),
                CreatedAt = DateTime.UtcNow
            };
        }

        private async Task<bool> CanSeeAsync(long? groupId, string userId)
        {
            return groupId == null || await _context.GroupMembers
                .AnyAsync(m => m.GroupId == groupId && m.UserId == userId && m.State && !m.Banned);
        }

        private static string Cut(string text)
        {
            return text.Length > MaxSnapshot ? text.Substring(0, MaxSnapshot) : text;
        }

        public async Task<List<ReportModel>> GetReportsAsync(bool pending, int take)
        {
            var reports = await _context.Reports.AsNoTracking()
                .Include(r => r.Reporter)
                .Include(r => r.ReportedUser)
                .Include(r => r.ResolvedBy)
                .Where(r => (r.Status == ReportStatus.Pending) == pending)
                .OrderByDescending(r => r.Id)
                .Take(take)
                .ToListAsync();

            var files = pending ? await GetFilesAsync(reports) : new List<Attachment>();

            return reports.Select(r => new ReportModel
            {
                Id = r.Id,
                Target = r.Target,
                TargetId = r.TargetId,
                Reporter = PersonModel.From(r.Reporter),
                ReportedUser = PersonModel.From(r.ReportedUser),
                Snapshot = r.Snapshot,
                Reason = r.Reason,
                Status = r.Status,
                CreatedAt = r.CreatedAt,
                ResolvedAt = r.ResolvedAt,
                ResolvedBy = PersonModel.From(r.ResolvedBy),
                SameTargetCount = reports.Count(x => x.Target == r.Target && x.TargetId == r.TargetId),
                Attachments = AttachmentModel.From(files.Where(f =>
                    (r.Target == ReportTarget.Post && f.PostId?.ToString() == r.TargetId)
                    || (r.Target == ReportTarget.Message && f.MessageId?.ToString() == r.TargetId)))
            }).ToList();
        }

        private async Task<List<Attachment>> GetFilesAsync(List<Report> reports)
        {
            var posts = reports.Where(r => r.Target == ReportTarget.Post).Select(r => (long?)long.Parse(r.TargetId)).ToList();
            var messages = reports.Where(r => r.Target == ReportTarget.Message).Select(r => (long?)long.Parse(r.TargetId)).ToList();

            return await _context.Attachments.AsNoTracking()
                .Where(a => posts.Contains(a.PostId) || messages.Contains(a.MessageId))
                .ToListAsync();
        }

        public async Task<int> CountPendingAsync()
        {
            return await _context.Reports.CountAsync(r => r.Status == ReportStatus.Pending);
        }

        public async Task<Report> GetReportAsync(long id)
        {
            return await _context.Reports.FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task ResolveAsync(Report report, ReportStatus status, string adminId)
        {
            if (status == ReportStatus.ContentRemoved || status == ReportStatus.UserSuspended)
            {
                await RemoveContentAsync(report);
            }

            var same = await _context.Reports
                .Where(r => r.Target == report.Target && r.TargetId == report.TargetId && r.Status == ReportStatus.Pending)
                .ToListAsync();

            foreach (var item in same)
            {
                item.Status = status;
                item.ResolvedById = adminId;
                item.ResolvedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
        }

        private async Task RemoveContentAsync(Report report)
        {
            long.TryParse(report.TargetId, out var id);

            switch (report.Target)
            {
                case ReportTarget.Post:
                    var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == id);
                    if (post != null)
                    {
                        post.Deleted = true;
                    }
                    break;
                case ReportTarget.Comment:
                    var comment = await _context.PostComments.FirstOrDefaultAsync(c => c.Id == id);
                    if (comment != null)
                    {
                        comment.Deleted = true;
                    }
                    break;
                case ReportTarget.Message:
                    var message = await _context.ChatMessages.FirstOrDefaultAsync(m => m.Id == id);
                    if (message != null)
                    {
                        message.Deleted = true;
                        message.Body = null;
                    }
                    break;
            }
        }
    }
}
