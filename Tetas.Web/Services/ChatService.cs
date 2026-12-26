namespace Tetas.Web.Services
{
    using Microsoft.AspNetCore.Http;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Repositories.Contracts;
    using Tetas.Repositories.Implementations;
    using Tetas.Web.Helpers;

    public class ChatService
    {
        private const int PageSize = 40;

        private readonly IChat _chats;
        private readonly IFileHelper _files;
        private readonly INotificationService _notifications;
        private readonly WordFilter _words;

        public ChatService(IChat chats, IFileHelper files, INotificationService notifications, WordFilter words)
        {
            _chats = chats;
            _files = files;
            _notifications = notifications;
            _words = words;
        }

        public async Task<List<ConversationModel>> GetConversationsAsync(string userId)
        {
            return await _chats.GetConversationsAsync(userId);
        }

        public async Task<List<ContactModel>> GetContactsAsync(string userId)
        {
            return await _chats.GetContactsAsync(userId);
        }

        public async Task<Result<long>> OpenAsync(string userId, string otherUserId)
        {
            if (!await _chats.CanMessageAsync(userId, otherUserId))
            {
                return Result<long>.Forbidden("Solo puedes escribirle a personas con las que compartes una clase.");
            }

            return (await _chats.GetOrCreateAsync(userId, otherUserId)).Id;
        }

        public async Task<Result<ChatModel>> GetAsync(long id, string userId, long? before = null)
        {
            var conversation = await _chats.GetConversationAsync(id, userId);
            if (conversation == null)
            {
                return Result<ChatModel>.NotFound();
            }

            if (before == null)
            {
                await MarkReadAsync(conversation, userId);
            }

            var chat = await _chats.GetChatAsync(conversation, userId, before, PageSize);
            chat.OfficeHours = TextHelper.OfficeSummary(
                conversation.FirstUserId == userId ? conversation.SecondUser : conversation.FirstUser);
            return chat;
        }

        public async Task<Result<MessageModel>> SendAsync(long id, MessageForm form, IReadOnlyCollection<IFormFile> files, ApplicationUser sender)
        {
            var conversation = await _chats.GetConversationAsync(id, sender.Id);
            if (conversation == null)
            {
                return Result<MessageModel>.NotFound();
            }

            var otherId = conversation.FirstUserId == sender.Id ? conversation.SecondUserId : conversation.FirstUserId;
            if (!await _chats.CanMessageAsync(sender.Id, otherId))
            {
                return Result<MessageModel>.Forbidden("Ya no puedes escribirle a esta persona.");
            }

            if (string.IsNullOrWhiteSpace(form.Body) && (files == null || files.Count == 0))
            {
                return Result<MessageModel>.Invalid("Escribe un mensaje.");
            }

            if (_words.Rejects(form.Body))
            {
                return Result<MessageModel>.Invalid(WordFilter.Message);
            }

            var error = _files.Validate(files);
            if (error != null)
            {
                return Result<MessageModel>.Invalid(error);
            }

            List<Attachment> attachments;
            try
            {
                attachments = await _files.SaveAsync(files, sender.Id);
            }
            catch (FileException ex)
            {
                return Result<MessageModel>.Invalid(ex.Message);
            }

            var message = ChatRepository.ToModel(await _chats.SendAsync(conversation, sender.Id, form.Body, attachments), sender.Id);
            await _notifications.MessageSentAsync(conversation, sender, message);
            return message;
        }

        public async Task<Result<MessageModel>> GetMessageAsync(long messageId, string userId)
        {
            var message = await _chats.GetMessageAsync(messageId, userId);
            return message == null ? Result<MessageModel>.NotFound() : ChatRepository.ToModel(message, userId);
        }

        public async Task<Result> MarkReadAsync(long id, string userId)
        {
            var conversation = await _chats.GetConversationAsync(id, userId);
            if (conversation == null)
            {
                return Result.NotFound();
            }

            await MarkReadAsync(conversation, userId);
            return Result.Ok();
        }

        private async Task MarkReadAsync(Conversation conversation, string userId)
        {
            if (await _chats.MarkReadAsync(conversation, userId))
            {
                await _notifications.MessagesReadAsync(conversation, userId);
            }
        }

        public async Task<Result<long>> DeleteAsync(long messageId, string userId)
        {
            var message = await _chats.GetMessageAsync(messageId, userId);
            if (message == null)
            {
                return Result<long>.NotFound();
            }

            if (message.SenderId != userId)
            {
                return Result<long>.Forbidden("Solo puedes borrar tus propios mensajes.");
            }

            var keys = AttachmentKeys(message);
            await _chats.DeleteMessageAsync(message);
            _files.Delete(keys);
            await _notifications.MessageDeletedAsync(message);
            return message.ConversationId;
        }

        private static List<string> AttachmentKeys(ChatMessage message)
        {
            var keys = new List<string>();
            foreach (var file in message.Attachments)
            {
                keys.Add(file.Key);
            }

            return keys;
        }
    }
}
