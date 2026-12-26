namespace Tetas.Common.ViewModels
{
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;

    public class PushNotice
    {
        public IReadOnlyCollection<string> UserIds { get; set; }

        public string Title { get; set; }

        public string Body { get; set; }

        public string Url { get; set; }

        public long? MessageId { get; set; }

        public bool IsSummary { get; set; }
    }

    public class MissedModel
    {
        public string UserId { get; set; }

        public int Messages { get; set; }

        public int Notices { get; set; }
    }

    public class BrowserForm
    {
        [Required]
        [StringLength(1000)]
        public string Endpoint { get; set; }

        [Required]
        [StringLength(100)]
        public string PublicKey { get; set; }

        [Required]
        [StringLength(50)]
        public string Secret { get; set; }
    }

    public class PhoneForm
    {
        [Required]
        [StringLength(200)]
        public string InstallationId { get; set; }
    }
}
