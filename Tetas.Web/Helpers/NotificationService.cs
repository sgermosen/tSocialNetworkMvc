namespace Tetas.Web.Helpers
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Microsoft.AspNetCore.SignalR;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Hubs;

    public class NotificationService : INotificationService
    {
        private readonly INotification _notifications;
        private readonly IGroup _groups;
        private readonly IPost _posts;
        private readonly IHubContext<AppHub> _hub;

        public NotificationService(INotification notifications, IGroup groups, IPost posts, IHubContext<AppHub> hub)
        {
            _notifications = notifications;
            _groups = groups;
            _posts = posts;
            _hub = hub;
        }

        public async Task NotifyAsync(IEnumerable<string> recipientIds, Notification notification)
        {
            var recipients = await _notifications.AddAsync(recipientIds, notification);
            if (recipients.Count > 0)
            {
                await _hub.Clients.Users(recipients).SendAsync("notify", new
                {
                    kind = notification.Kind,
                    message = notification.Message,
                    url = notification.Url,
                    groupId = notification.GroupId,
                    targetId = notification.TargetId
                });
            }
        }

        public async Task PostCreatedAsync(Post post, ApplicationUser author, Group group)
        {
            var action = post.Kind switch
            {
                PostKind.Announcement => "publicó un aviso",
                PostKind.Material => "compartió material",
                PostKind.Question => "hizo una pregunta",
                _ => "publicó"
            };

            await NotifyAsync(await _groups.GetMemberIdsAsync(group.Id, author.Id), new Notification
            {
                Kind = NotificationKind.Post,
                ActorId = author.Id,
                Message = $"{author.DisplayName} {action} en {group.Name}",
                Url = $"/publicaciones/{post.Id}",
                GroupId = group.Id,
                TargetId = post.Id
            });
        }

        public async Task CommentCreatedAsync(Post post, ApplicationUser author)
        {
            var commenters = await _posts.GetCommenterIdsAsync(post.Id);
            var others = commenters.Count(id => id != post.OwnerId && id != author.Id);
            var who = others > 0 ? $"{author.DisplayName} y {others} más comentaron" : $"{author.DisplayName} comentó";
            var recipients = commenters.ToList();

            if (post.GroupId.HasValue)
            {
                var members = await _groups.GetMemberIdsAsync(post.GroupId.Value);
                recipients = recipients.Append(post.OwnerId).Where(members.Contains).ToList();
            }
            else
            {
                recipients.Add(post.OwnerId);
            }

            await NotifyAsync(recipients.Where(id => id == post.OwnerId), Comment(post, author, $"{who} tu publicación"));
            await NotifyAsync(recipients.Where(id => id != post.OwnerId),
                Comment(post, author, $"{author.DisplayName} también comentó en una publicación que sigues"));
        }

        private static Notification Comment(Post post, ApplicationUser author, string message)
        {
            return new Notification
            {
                Kind = NotificationKind.Comment,
                ActorId = author.Id,
                Message = message,
                Url = $"/publicaciones/{post.Id}",
                GroupId = post.GroupId,
                TargetId = post.Id
            };
        }

        public async Task ReactedAsync(Post post, ApplicationUser author)
        {
            await NotifyAsync(new[] { post.OwnerId }, new Notification
            {
                Kind = NotificationKind.Reaction,
                ActorId = author.Id,
                Message = $"{author.DisplayName} reaccionó a tu publicación",
                Url = $"/publicaciones/{post.Id}",
                GroupId = post.GroupId,
                TargetId = post.Id
            });
        }

        public async Task MessageSentAsync(Conversation conversation, ApplicationUser sender, MessageModel message)
        {
            var receiver = conversation.FirstUserId == sender.Id ? conversation.SecondUser : conversation.FirstUser;

            foreach (var userId in new[] { sender.Id, receiver.Id })
            {
                await _hub.Clients.User(userId).SendAsync("message", new
                {
                    message.Id,
                    message.ConversationId,
                    message.SenderId,
                    IsMine = userId == sender.Id,
                    message.Body,
                    SentAt = message.SentAt,
                    message.ReadAt,
                    message.Deleted,
                    message.Attachments,
                    SenderName = sender.DisplayName,
                    Quiet = userId == receiver.Id && !OfficeHours.IsOpen(receiver, DateTime.UtcNow)
                });
            }
        }

        public async Task MessagesReadAsync(Conversation conversation, string readerId)
        {
            var other = conversation.FirstUserId == readerId ? conversation.SecondUserId : conversation.FirstUserId;
            await _hub.Clients.User(other).SendAsync("read", new { conversationId = conversation.Id });
        }

        public async Task MessageDeletedAsync(ChatMessage message)
        {
            var users = new[] { message.Conversation.FirstUserId, message.Conversation.SecondUserId };
            await _hub.Clients.Users(users).SendAsync("messageDeleted", new { id = message.Id, conversationId = message.ConversationId });
        }

        public async Task ClassChangedAsync(long groupId, string userId, bool isMember)
        {
            await _hub.Clients.User(userId).SendAsync("class", new { id = groupId, isMember });
        }
    }
}
