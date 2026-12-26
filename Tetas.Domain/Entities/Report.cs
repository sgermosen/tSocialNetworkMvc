namespace Tetas.Domain.Entities
{
    using Domain.Helpers;
    using System;

    public class Report
    {
        public long Id { get; set; }

        public string ReporterId { get; set; }

        public ApplicationUser Reporter { get; set; }

        public ReportTarget Target { get; set; }

        public string TargetId { get; set; }

        public string ReportedUserId { get; set; }

        public ApplicationUser ReportedUser { get; set; }

        public string Snapshot { get; set; }

        public string Reason { get; set; }

        public ReportStatus Status { get; set; }

        public string ResolvedById { get; set; }

        public ApplicationUser ResolvedBy { get; set; }

        public DateTime? ResolvedAt { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
