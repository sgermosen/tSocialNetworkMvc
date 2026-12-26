namespace Tetas.Repositories.Contracts
{
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Tetas.Domain.Entities;

    public interface IPsSelectList

    {
        Task<List<GroupType>> GetListGroupTypes();

        Task<GroupType> GetGroupTypeAsync(long id);

        Task<Privacy> GetPrivacyAsync(long id);
    }
}
