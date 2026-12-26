namespace Tetas.Domain.Entities
{
    using Domain.Helpers;
    using System;

    public class Device
    {
        public long Id { get; set; }

        public string UserId { get; set; }

        public ApplicationUser User { get; set; }

        public DeviceKind Kind { get; set; }

        public string Address { get; set; }

        public string AddressHash { get; set; }

        public string PublicKey { get; set; }

        public string Secret { get; set; }

        public DateTime SeenAt { get; set; }
    }
}
