namespace Tetas.Repositories.Contracts
{
    using Domain.Entities;
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;

    public interface INotification
    {
        Task<List<NotificationModel>> GetAsync(string userId, long? before, int take);

        Task<int> CountUnreadAsync(string userId);

        Task MarkReadAsync(string userId, long? id = null);

        Task MarkTargetReadAsync(string userId, string url);

        Task<(List<string> Recipients, List<string> Waiting)> AddAsync(IEnumerable<string> recipientIds, Notification template);

        Task<List<MissedModel>> TakeMissedAsync(DateTime now);
    }
}
