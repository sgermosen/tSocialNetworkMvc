namespace Tetas.Repositories.Contracts
{
    using Domain.Entities;
    using System.Collections.Generic;
    using System.Threading.Tasks;

    public interface IAttachment
    {
        Task<Attachment> GetReadableAsync(string key, string userId);

        Task<Attachment> GetReportedAsync(string key);

        Task<List<string>> RemoveAsync(IEnumerable<Attachment> attachments);
    }
}
