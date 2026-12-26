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

    public class ChatRepository : IChat
    {
        private readonly ApplicationDbContext _context;

        public ChatRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> CanMessageAsync(string userId, string otherUserId)
        {
            if (string.IsNullOrEmpty(otherUserId) || userId == otherUserId)
            {
                return false;
            }

            var blocked = await _context.UserBlocks.AnyAsync(b =>
                (b.BlockerId == userId && b.BlockedId == otherUserId)
                || (b.BlockerId == otherUserId && b.BlockedId == userId));

            if (blocked || await _context.Users.AnyAsync(u => u.Id == otherUserId && u.Closed))
            {
                return false;
            }

            return await SharedMemberships(userId).AnyAsync(o => o.UserId == otherUserId);
        }

        private IQueryable<GroupMember> SharedMemberships(string userId)
        {
            return _context.GroupMembers.Where(o => o.UserId != userId && o.State && !o.Banned
                && !o.Group.Archived && !o.Group.Deleted
                && o.Group.GroupMembers.Any(m => m.UserId == userId && m.State && !m.Banned
                    && (o.Group.StudentsCanMessage
                        || m.MemberType == MemberType.Admin || m.MemberType == MemberType.Moderator
                        || o.MemberType == MemberType.Admin || o.MemberType == MemberType.Moderator)));
        }

        public async Task<List<ContactModel>> GetContactsAsync(string userId)
        {
            var hidden = await _context.UserBlocks
                .Where(b => b.BlockerId == userId || b.BlockedId == userId)
                .Select(b => b.BlockerId == userId ? b.BlockedId : b.BlockerId)
                .ToListAsync();

            var rows = await SharedMemberships(userId)
                .Where(o => !o.User.Closed && !hidden.Contains(o.UserId))
                .Select(o => new
                {
                    o.UserId,
                    o.User.Name,
                    o.User.Lastname,
                    o.User.PictureUrl,
                    o.MemberType,
                    Group = o.Group.Name
                }).ToListAsync();

            return rows.GroupBy(r => r.UserId)
                .Select(g => new ContactModel
                {
                    Person = new PersonModel
                    {
                        Id = g.Key,
                        FirstName = g.First().Name,
                        LastName = g.First().Lastname,
                        PictureUrl = g.First().PictureUrl
                    },
                    Role = g.Any(x => x.MemberType.IsStaff()) ? MemberType.Admin : g.First().MemberType,
                    Classes = string.Join(", ", g.Select(x => x.Group).Distinct().OrderBy(x => x))
                })
                .OrderByDescending(c => c.Role.IsStaff())
                .ThenBy(c => c.Person.Name)
                .ToList();
        }

        public async Task<List<ConversationModel>> GetConversationsAsync(string userId)
        {
            var rows = await _context.Conversations.AsNoTracking()
                .Where(c => (c.FirstUserId == userId || c.SecondUserId == userId) && c.Messages.Any())
                .OrderByDescending(c => c.LastMessageAt)
                .Select(c => new
                {
                    c.Id,
                    c.LastMessageAt,
                    Other = c.FirstUserId == userId ? c.SecondUser : c.FirstUser,
                    Last = c.Messages.OrderByDescending(m => m.Id)
                        .Select(m => new { m.Body, m.SenderId, m.Deleted, Files = m.Attachments.Count() }).FirstOrDefault(),
                    Unread = c.Messages.Count(m => m.SenderId != userId && m.ReadAt == null && !m.Deleted)
                })
                .ToListAsync();

            return rows.Select(r => new ConversationModel
            {
                Id = r.Id,
                Person = PersonModel.From(r.Other),
                LastMessageAt = r.LastMessageAt,
                LastIsMine = r.Last.SenderId == userId,
                LastMessage = r.Last.Deleted
                    ? "Mensaje eliminado"
                    : !string.IsNullOrEmpty(r.Last.Body) ? r.Last.Body : "Archivo adjunto",
                Unread = r.Unread
            }).ToList();
        }

        public async Task<Conversation> GetConversationAsync(long id, string userId)
        {
            return await _context.Conversations
                .Include(c => c.FirstUser)
                .Include(c => c.SecondUser)
                .FirstOrDefaultAsync(c => c.Id == id && (c.FirstUserId == userId || c.SecondUserId == userId));
        }

        public async Task<Conversation> GetOrCreateAsync(string userId, string otherUserId)
        {
            var first = string.CompareOrdinal(userId, otherUserId) < 0 ? userId : otherUserId;
            var second = first == userId ? otherUserId : userId;

            var conversation = await _context.Conversations
                .FirstOrDefaultAsync(c => c.FirstUserId == first && c.SecondUserId == second);
            if (conversation == null)
            {
                conversation = new Conversation
                {
                    FirstUserId = first,
                    SecondUserId = second,
                    CreatedAt = DateTime.UtcNow,
                    LastMessageAt = DateTime.UtcNow
                };
                _context.Conversations.Add(conversation);
                await _context.SaveChangesAsync();
            }

            return await GetConversationAsync(conversation.Id, userId);
        }

        public async Task<ChatModel> GetChatAsync(Conversation conversation, string userId, long? before, int take)
        {
            var other = conversation.FirstUserId == userId ? conversation.SecondUser : conversation.FirstUser;
            var messages = await _context.ChatMessages.AsNoTracking()
                .Include(m => m.Attachments)
                .Where(m => m.ConversationId == conversation.Id && (before == null || m.Id < before))
                .OrderByDescending(m => m.Id)
                .Take(take + 1)
                .ToListAsync();

            var now = DateTime.UtcNow;
            return new ChatModel
            {
                Id = conversation.Id,
                Person = PersonModel.From(other),
                CanWrite = await CanMessageAsync(userId, other.Id),
                IsBlocked = await _context.UserBlocks.AnyAsync(b => b.BlockerId == userId && b.BlockedId == other.Id),
                OpensAt = OfficeHours.NextOpening(other, now),
                HasMore = messages.Count > take,
                Messages = messages.Take(take).Reverse().Select(m => ToModel(m, userId)).ToList()
            };
        }

        public static MessageModel ToModel(ChatMessage message, string userId)
        {
            return new MessageModel
            {
                Id = message.Id,
                ConversationId = message.ConversationId,
                SenderId = message.SenderId,
                IsMine = message.SenderId == userId,
                Body = message.Deleted ? null : message.Body,
                SentAt = message.SentAt,
                ReadAt = message.ReadAt,
                Deleted = message.Deleted,
                Attachments = message.Deleted ? new List<AttachmentModel>() : AttachmentModel.From(message.Attachments)
            };
        }

        public async Task<ChatMessage> SendAsync(Conversation conversation, string senderId, string body, List<Attachment> files)
        {
            var message = new ChatMessage
            {
                ConversationId = conversation.Id,
                SenderId = senderId,
                Body = body?.Trim(),
                SentAt = DateTime.UtcNow,
                Attachments = files
            };
            conversation.LastMessageAt = message.SentAt;
            _context.ChatMessages.Add(message);
            await _context.SaveChangesAsync();
            return message;
        }

        public async Task<ChatMessage> GetMessageAsync(long id, string userId)
        {
            return await _context.ChatMessages
                .Include(m => m.Attachments)
                .Include(m => m.Conversation)
                .FirstOrDefaultAsync(m => m.Id == id
                    && (m.Conversation.FirstUserId == userId || m.Conversation.SecondUserId == userId));
        }

        public async Task DeleteMessageAsync(ChatMessage message)
        {
            message.Deleted = true;
            message.Body = null;
            _context.Attachments.RemoveRange(message.Attachments);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> MarkReadAsync(Conversation conversation, string userId)
        {
            var now = DateTime.UtcNow;
            var updated = await _context.ChatMessages
                .Where(m => m.ConversationId == conversation.Id && m.SenderId != userId && m.ReadAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.ReadAt, now));
            return updated > 0;
        }

        public async Task<int> CountUnreadAsync(string userId)
        {
            return await _context.ChatMessages
                .CountAsync(m => m.SenderId != userId && m.ReadAt == null && !m.Deleted
                                 && (m.Conversation.FirstUserId == userId || m.Conversation.SecondUserId == userId)
                                 && !_context.UserBlocks.Any(b => b.BlockerId == userId && b.BlockedId == m.SenderId));
        }
    }
}
