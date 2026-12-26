namespace Tetas.Repositories.Contracts
{
    using Domain.Entities;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;

    public interface IChat
    {
        Task<bool> CanMessageAsync(string userId, string otherUserId);

        Task<List<ContactModel>> GetContactsAsync(string userId);

        Task<List<ConversationModel>> GetConversationsAsync(string userId);

        Task<Conversation> GetConversationAsync(long id, string userId);

        Task<Conversation> GetOrCreateAsync(string userId, string otherUserId);

        Task<ChatModel> GetChatAsync(Conversation conversation, string userId, long? before, int take);

        Task<ChatMessage> SendAsync(Conversation conversation, string senderId, string body, List<Attachment> files);

        Task<ChatMessage> GetMessageAsync(long id, string userId);

        Task DeleteMessageAsync(ChatMessage message);

        Task<bool> MarkReadAsync(Conversation conversation, string userId);

        Task<int> CountUnreadAsync(string userId);
    }
}
