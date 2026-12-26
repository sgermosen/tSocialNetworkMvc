namespace Tetas.Repositories.Contracts
{
    using Domain.Entities;
    using System.Collections.Generic;
    using System.Threading.Tasks;

    public interface IAttachment
    {
        Task<Attachment> GetReadableAsync(string key, string userId);

        Task<List<string>> RemoveAsync(IEnumerable<Attachment> attachments);
    }
}
