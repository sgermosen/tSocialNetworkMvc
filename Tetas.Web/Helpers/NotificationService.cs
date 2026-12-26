namespace Tetas.Web.Helpers
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Microsoft.AspNetCore.SignalR;
    using Microsoft.Extensions.Options;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Hubs;
    using Tetas.Web.Services.Push;

    public class NotificationService : INotificationService
    {
        private const int PreviewLength = 180;

        private readonly INotification _notifications;
        private readonly IGroup _groups;
        private readonly IPost _posts;
        private readonly IHubContext<AppHub> _hub;
        private readonly PushQueue _push;
        private readonly BrandOptions _brand;

        public NotificationService(INotification notifications, IGroup groups, IPost posts, IHubContext<AppHub> hub,
            PushQueue push, IOptions<BrandOptions> brand)
        {
            _notifications = notifications;
            _groups = groups;
            _posts = posts;
            _hub = hub;
            _push = push;
            _brand = brand.Value;
        }

        public async Task NotifyAsync(IEnumerable<string> recipientIds, Notification notification)
        {
            await NotifyAsync(recipientIds, notification, null, false);
        }

        private async Task NotifyAsync(IEnumerable<string> recipientIds, Notification notification, string preview, bool canMute)
        {
            var (recipients, waiting) = await _notifications.AddAsync(recipientIds, notification);
            if (recipients.Count == 0)
            {
                return;
            }

            var group = notification.GroupId.HasValue ? await _groups.GetByIdAsync(notification.GroupId.Value) : null;
            var muted = canMute && group != null ? await _groups.GetMutedIdsAsync(group.Id) : new List<string>();
            var awake = recipients.Except(muted).ToList();

            await SendAsync(awake, notification, false);
            await SendAsync(recipients.Except(awake).ToList(), notification, true);

            if (notification.Kind != NotificationKind.Reaction)
            {
                _push.Add(new PushNotice
                {
                    UserIds = notification.Kind == NotificationKind.QuizLive ? awake : awake.Except(waiting).ToList(),
                    Title = group?.Name ?? _brand.Name,
                    Body = preview ?? notification.Message.Replace($" en {group?.Name}", ""),
                    Url = notification.Url
                });
            }
        }

        private async Task SendAsync(IReadOnlyList<string> userIds, Notification notification, bool quiet)
        {
            if (userIds.Count > 0)
            {
                await _hub.Clients.Users(userIds).SendAsync("notify", new
                {
                    kind = notification.Kind,
                    message = notification.Message,
                    url = notification.Url,
                    groupId = notification.GroupId,
                    targetId = notification.TargetId,
                    quiet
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
            }, Preview(author, string.IsNullOrWhiteSpace(post.Name) ? post.Body : post.Name), post.Kind != PostKind.Announcement);
        }

        public async Task CommentCreatedAsync(Post post, PostComment comment, ApplicationUser author)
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

            var preview = Preview(author, comment.Body);
            await NotifyAsync(recipients.Where(id => id == post.OwnerId),
                Comment(post, author, $"{who} tu publicación"), preview, true);
            await NotifyAsync(recipients.Where(id => id != post.OwnerId),
                Comment(post, author, $"{author.DisplayName} también comentó en una publicación que sigues"), preview, true);
        }

        private static string Preview(ApplicationUser author, string text)
        {
            return string.IsNullOrWhiteSpace(text) ? null : $"{author.DisplayName}: {TextHelper.Excerpt(text, PreviewLength)}";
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
            }, null, true);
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

            _push.Add(new PushNotice
            {
                UserIds = new[] { receiver.Id },
                Title = sender.DisplayName,
                Body = string.IsNullOrWhiteSpace(message.Body) ? "Te envió un archivo" : TextHelper.Excerpt(message.Body, PreviewLength),
                Url = $"/mensajes/{conversation.Id}",
                MessageId = message.Id
            });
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

        public async Task CatchUpAsync(DateTime now)
        {
            foreach (var missed in await _notifications.TakeMissedAsync(now))
            {
                var parts = new List<string>();
                if (missed.Messages > 0)
                {
                    parts.Add(TextHelper.Count(missed.Messages, "mensaje", "mensajes"));
                }

                if (missed.Notices > 0)
                {
                    parts.Add(TextHelper.Count(missed.Notices, "aviso", "avisos"));
                }

                var verb = missed.Messages + missed.Notices == 1 ? "llegó" : "llegaron";
                _push.Add(new PushNotice
                {
                    UserIds = new[] { missed.UserId },
                    Title = _brand.Name,
                    Body = $"Fuera de tu horario {verb} {string.Join(" y ", parts)}.",
                    Url = missed.Notices == 0 ? "/mensajes" : missed.Messages == 0 ? "/avisos" : "/",
                    IsSummary = true
                });
            }
        }
    }
}
