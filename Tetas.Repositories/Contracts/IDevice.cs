namespace Tetas.Repositories.Contracts
{
    using Domain.Entities;
    using Domain.Helpers;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;

    public interface IDevice
    {
        Task SaveAsync(string userId, DeviceKind kind, string address, string publicKey = null, string secret = null);

        Task RemoveAsync(string userId, string address);

        Task RemoveAsync(IReadOnlyCollection<long> ids);

        Task<List<Device>> GetUnawareAsync(PushNotice notice);
    }
}
