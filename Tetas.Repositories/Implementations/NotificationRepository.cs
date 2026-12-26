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

    public class NotificationRepository : INotification
    {
        private const int MaxMessage = 300;

        private readonly ApplicationDbContext _context;

        public NotificationRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<NotificationModel>> GetAsync(string userId, long? before, int take)
        {
            var query = _context.Notifications.AsNoTracking()
                .Include(n => n.Actor)
                .Where(n => n.RecipientId == userId);

            if (before.HasValue)
            {
                var last = await _context.Notifications.AsNoTracking()
                    .Where(n => n.Id == before && n.RecipientId == userId)
                    .Select(n => new { n.Id, n.CreatedAt }).FirstOrDefaultAsync();
                if (last == null)
                {
                    return new List<NotificationModel>();
                }

                query = query.Where(n => n.CreatedAt < last.CreatedAt || (n.CreatedAt == last.CreatedAt && n.Id < last.Id));
            }

            var items = await query
                .OrderByDescending(n => n.CreatedAt)
                .ThenByDescending(n => n.Id)
                .Take(take)
                .ToListAsync();

            return items.Select(n => new NotificationModel
            {
                Id = n.Id,
                Kind = n.Kind,
                Actor = PersonModel.From(n.Actor),
                Message = n.Message,
                Url = n.Url,
                GroupId = n.GroupId,
                TargetId = n.TargetId,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt
            }).ToList();
        }

        public async Task<int> CountUnreadAsync(string userId)
        {
            return await _context.Notifications.CountAsync(n => n.RecipientId == userId && !n.IsRead);
        }

        public async Task MarkReadAsync(string userId, long? id = null)
        {
            await _context.Notifications
                .Where(n => n.RecipientId == userId && !n.IsRead && (id == null || n.Id == id))
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        }

        public async Task MarkTargetReadAsync(string userId, string url)
        {
            await _context.Notifications
                .Where(n => n.RecipientId == userId && !n.IsRead && n.Url == url)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        }

        public async Task<(List<string> Recipients, List<string> Waiting)> AddAsync(IEnumerable<string> recipientIds, Notification template)
        {
            var recipients = recipientIds
                .Where(id => !string.IsNullOrEmpty(id) && id != template.ActorId)
                .Distinct()
                .ToList();

            if (template.Kind is NotificationKind.Post or NotificationKind.Comment or NotificationKind.Reaction)
            {
                recipients = recipients.Except(await GetBlockersAsync(recipients, template)).ToList();
            }

            if (recipients.Count == 0)
            {
                return (recipients, recipients);
            }

            var message = template.Message.Length > MaxMessage
                ? template.Message.Substring(0, MaxMessage - 1) + "…"
                : template.Message;

            var pending = await _context.Notifications
                .Where(n => recipients.Contains(n.RecipientId) && !n.IsRead
                            && n.Kind == template.Kind && n.Url == template.Url)
                .ToListAsync();

            foreach (var recipientId in recipients)
            {
                var existing = pending.FirstOrDefault(n => n.RecipientId == recipientId);
                if (existing != null)
                {
                    existing.Message = message;
                    existing.ActorId = template.ActorId;
                    existing.CreatedAt = DateTime.UtcNow;
                    continue;
                }

                _context.Notifications.Add(new Notification
                {
                    RecipientId = recipientId,
                    Kind = template.Kind,
                    ActorId = template.ActorId,
                    Message = message,
                    Url = template.Url,
                    GroupId = template.GroupId,
                    TargetId = template.TargetId,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();
            return (recipients, pending.Select(n => n.RecipientId).ToList());
        }

        public async Task<List<MissedModel>> TakeMissedAsync(DateTime now)
        {
            var users = await _context.Users.AsNoTracking()
                .Where(u => u.OfficeHoursEnabled && !u.Closed && _context.Devices.Any(d => d.UserId == u.Id))
                .ToListAsync();
            var missed = new List<MissedModel>();

            foreach (var user in users)
            {
                if (OfficeHours.LastBreak(user, now) is not { } pause || user.CaughtUpAt >= pause.To)
                {
                    continue;
                }

                var from = user.CaughtUpAt > pause.From ? user.CaughtUpAt.Value : pause.From;
                var item = new MissedModel
                {
                    UserId = user.Id,
                    Messages = await _context.ChatMessages.CountAsync(m =>
                        (m.Conversation.FirstUserId == user.Id || m.Conversation.SecondUserId == user.Id)
                        && m.SenderId != user.Id && m.ReadAt == null && !m.Deleted
                        && m.SentAt >= from && m.SentAt < pause.To
                        && !_context.UserBlocks.Any(b => b.BlockerId == user.Id && b.BlockedId == m.SenderId)),
                    Notices = await _context.Notifications.CountAsync(n =>
                        n.RecipientId == user.Id && !n.IsRead && n.Kind != NotificationKind.Reaction
                        && n.CreatedAt >= from && n.CreatedAt < pause.To
                        && !((n.Kind == NotificationKind.Post || n.Kind == NotificationKind.Comment)
                             && _context.GroupMembers.Any(m => m.GroupId == n.GroupId && m.UserId == user.Id && m.Muted)))
                };

                await _context.Users.Where(u => u.Id == user.Id)
                    .ExecuteUpdateAsync(s => s.SetProperty(u => u.CaughtUpAt, now));
                if (item.Messages + item.Notices > 0)
                {
                    missed.Add(item);
                }
            }

            return missed;
        }

        private async Task<List<string>> GetBlockersAsync(List<string> recipients, Notification template)
        {
            return await _context.UserBlocks
                .Where(b => b.BlockedId == template.ActorId && recipients.Contains(b.BlockerId)
                            && !_context.GroupMembers.Any(m => m.GroupId == template.GroupId && m.UserId == b.BlockedId
                                                               && (m.MemberType == MemberType.Admin || m.MemberType == MemberType.Moderator)))
                .Select(b => b.BlockerId)
                .ToListAsync();
        }
    }
}
