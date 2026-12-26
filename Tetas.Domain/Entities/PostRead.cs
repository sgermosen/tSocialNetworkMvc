namespace Tetas.Domain.Entities
{
    using System;

    public class PostRead
    {
        public long PostId { get; set; }

        public Post Post { get; set; }

        public string UserId { get; set; }

        public ApplicationUser User { get; set; }

        public DateTime ReadAt { get; set; }
    }
}
