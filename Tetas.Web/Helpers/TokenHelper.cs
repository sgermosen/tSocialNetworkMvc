namespace Tetas.Web.Helpers
{
    using Microsoft.Extensions.Configuration;
    using Microsoft.IdentityModel.Tokens;
    using Repositories.Contracts;
    using System;
    using System.IdentityModel.Tokens.Jwt;
    using System.Security.Claims;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading.Tasks;
    using Tetas.Domain.Entities;

    public class TokenHelper : ITokenHelper
    {
        public const string StampClaim = "stamp";
        private const int AccessMinutes = 60;
        private const int RefreshDays = 90;

        private readonly IConfiguration _configuration;
        private readonly IAccount _accounts;

        public TokenHelper(IConfiguration configuration, IAccount accounts)
        {
            _configuration = configuration;
            _accounts = accounts;
        }

        public async Task<SessionTokens> CreateAsync(ApplicationUser user)
        {
            var refresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
            await _accounts.AddRefreshTokenAsync(user.Id, Hash(refresh), RefreshDays);

            var expires = DateTime.UtcNow.AddMinutes(AccessMinutes);
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Tokens:Key"]));
            var token = new JwtSecurityToken(
                _configuration["Tokens:Issuer"],
                _configuration["Tokens:Audience"],
                new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id),
                    new Claim(StampClaim, user.SecurityStamp ?? string.Empty)
                },
                expires: expires,
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

            return new SessionTokens
            {
                AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
                ExpiresAt = expires,
                RefreshToken = refresh
            };
        }

        public async Task<(SessionTokens Tokens, ApplicationUser User)> RefreshAsync(string refreshToken)
        {
            if (string.IsNullOrEmpty(refreshToken))
            {
                return (null, null);
            }

            var hash = Hash(refreshToken);
            var stored = await _accounts.GetRefreshTokenAsync(hash);
            if (stored == null)
            {
                return (null, null);
            }

            if (stored.RevokedAt.HasValue)
            {
                if (stored.RevokedAt < DateTime.UtcNow.AddMinutes(-1))
                {
                    await _accounts.RevokeRefreshTokensAsync(stored.UserId);
                }

                return (null, null);
            }

            var user = stored.User;
            if (stored.ExpiresAt < DateTime.UtcNow || user.Closed || user.LockoutEnd > DateTimeOffset.UtcNow)
            {
                return (null, null);
            }

            await _accounts.RevokeRefreshTokensAsync(user.Id, hash);
            return (await CreateAsync(user), user);
        }

        public async Task RevokeAsync(string userId, string refreshToken)
        {
            await _accounts.RevokeRefreshTokensAsync(userId, string.IsNullOrEmpty(refreshToken) ? null : Hash(refreshToken));
        }

        private static string Hash(string token)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        }
    }
}
