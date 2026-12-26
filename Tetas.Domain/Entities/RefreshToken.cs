namespace Tetas.Domain.Entities
{
    using System;

    public class RefreshToken
    {
        public long Id { get; set; }

        public string UserId { get; set; }

        public ApplicationUser User { get; set; }

        public string TokenHash { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime ExpiresAt { get; set; }

        public DateTime? RevokedAt { get; set; }
    }
}
