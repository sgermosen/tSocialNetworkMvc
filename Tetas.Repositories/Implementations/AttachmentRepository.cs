namespace Tetas.Repositories.Implementations
{
    using Contracts;
    using Domain.Entities;
    using Domain.Helpers;
    using Infraestructure;
    using Microsoft.EntityFrameworkCore;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;

    public class AttachmentRepository : IAttachment
    {
        private readonly ApplicationDbContext _context;

        public AttachmentRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Attachment> GetReadableAsync(string key, string userId)
        {
            var file = await _context.Attachments.AsNoTracking()
                .Include(a => a.Post)
                .Include(a => a.Assignment)
                .Include(a => a.Submission).ThenInclude(s => s.Assignment)
                .Include(a => a.Message).ThenInclude(m => m.Conversation)
                .FirstOrDefaultAsync(a => a.Key == key);

            return file != null && await CanReadAsync(file, userId) ? file : null;
        }

        public async Task<Attachment> GetReportedAsync(string key)
        {
            var file = await _context.Attachments.AsNoTracking().FirstOrDefaultAsync(a => a.Key == key);
            var id = (file?.PostId ?? file?.MessageId)?.ToString();
            if (id == null)
            {
                return null;
            }

            var target = file.PostId.HasValue ? ReportTarget.Post : ReportTarget.Message;
            var reported = await _context.Reports.AnyAsync(r => r.Target == target && r.TargetId == id
                                                                && r.Status == ReportStatus.Pending);
            return reported ? file : null;
        }

        private async Task<bool> CanReadAsync(Attachment file, string userId)
        {
            if (file.PostId.HasValue)
            {
                return file.Post != null
                       && (file.Post.GroupId == null || await IsMemberAsync(file.Post.GroupId.Value, userId, false));
            }

            if (file.AssignmentId.HasValue)
            {
                return file.Assignment != null && await IsMemberAsync(file.Assignment.GroupId, userId, false);
            }

            if (file.SubmissionId.HasValue)
            {
                return file.Submission?.Assignment != null
                       && (file.Submission.StudentId == userId
                           || await IsMemberAsync(file.Submission.Assignment.GroupId, userId, true));
            }

            if (file.MessageId.HasValue)
            {
                var conversation = file.Message?.Conversation;
                return conversation != null && !file.Message.Deleted
                       && (conversation.FirstUserId == userId || conversation.SecondUserId == userId);
            }

            return file.OwnerId == userId;
        }

        private async Task<bool> IsMemberAsync(long groupId, string userId, bool staffOnly)
        {
            return await _context.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.UserId == userId
                && m.State && !m.Banned && !m.Group.Deleted
                && (!staffOnly || m.MemberType == MemberType.Admin || m.MemberType == MemberType.Moderator));
        }

        public async Task<List<string>> RemoveAsync(IEnumerable<Attachment> attachments)
        {
            var items = attachments.ToList();
            _context.Attachments.RemoveRange(items);
            await _context.SaveChangesAsync();
            return items.Select(a => a.Key).ToList();
        }
    }
}
