namespace Tetas.Web.Helpers
{
    using System.Threading.Tasks;
    using Tetas.Domain.Entities;

    public class SessionTokens
    {
        public string AccessToken { get; set; }

        public System.DateTime ExpiresAt { get; set; }

        public string RefreshToken { get; set; }
    }

    public interface ITokenHelper
    {
        Task<SessionTokens> CreateAsync(ApplicationUser user);

        Task<(SessionTokens Tokens, ApplicationUser User)> RefreshAsync(string refreshToken);

        Task RevokeAsync(string userId, string refreshToken);
    }
}
