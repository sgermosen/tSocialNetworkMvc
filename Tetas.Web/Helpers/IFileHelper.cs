namespace Tetas.Web.Helpers
{
    using Microsoft.AspNetCore.Http;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading.Tasks;
    using Tetas.Domain.Entities;

    public interface IFileHelper
    {
        string Accept { get; }

        string Validate(IReadOnlyCollection<IFormFile> files);

        Task<List<Attachment>> SaveAsync(IReadOnlyCollection<IFormFile> files, string ownerId);

        Task<string> SavePictureAsync(IFormFile file);

        Stream Open(string key);

        void Delete(IEnumerable<string> keys);
    }
}
