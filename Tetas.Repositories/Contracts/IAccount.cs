namespace Tetas.Repositories.Contracts
{
    using Domain.Entities;
    using System.Collections.Generic;
    using System.Threading.Tasks;

    public interface IAccount
    {
        Task<List<string>> CloseAsync(ApplicationUser user);

        Task<RefreshToken> AddRefreshTokenAsync(string userId, string tokenHash, int days);

        Task<RefreshToken> GetRefreshTokenAsync(string tokenHash);

        Task RevokeRefreshTokensAsync(string userId, string onlyHash = null);
    }
}
