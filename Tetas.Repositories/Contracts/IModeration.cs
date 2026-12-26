namespace Tetas.Repositories.Contracts
{
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;

    public interface IModeration
    {
        Task<bool> BlockAsync(string blockerId, string blockedId);

        Task<bool> UnblockAsync(string blockerId, string blockedId);

        Task<bool> IsBlockedAsync(string blockerId, string blockedId);

        Task<List<PersonModel>> GetBlockedUsersAsync(string blockerId);

        Task<Report> ReportAsync(ReportForm form, string reporterId);

        Task<List<ReportModel>> GetReportsAsync(bool pending, int take);

        Task<int> CountPendingAsync();

        Task<Report> GetReportAsync(long id);

        Task ResolveAsync(Report report, ReportStatus status, string adminId);
    }
}
