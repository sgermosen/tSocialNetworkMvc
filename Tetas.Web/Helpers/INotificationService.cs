namespace Tetas.Web.Helpers
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;

    public interface INotificationService
    {
        Task NotifyAsync(IEnumerable<string> recipientIds, Notification notification);

        Task PostCreatedAsync(Post post, ApplicationUser author, Group group);

        Task CommentCreatedAsync(Post post, PostComment comment, ApplicationUser author);

        Task ReactedAsync(Post post, ApplicationUser author);

        Task MessageSentAsync(Conversation conversation, ApplicationUser sender, MessageModel message);

        Task MessagesReadAsync(Conversation conversation, string readerId);

        Task MessageDeletedAsync(ChatMessage message);

        Task ClassChangedAsync(long groupId, string userId, bool isMember);

        Task CatchUpAsync(DateTime now);
    }
}
