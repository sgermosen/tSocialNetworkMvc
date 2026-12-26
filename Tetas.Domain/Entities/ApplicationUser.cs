namespace Tetas.Domain.Entities
{
    using Domain.Helpers;
    using Microsoft.AspNetCore.Identity;
    using System;
    using System.Collections.Generic;

    public class ApplicationUser : IdentityUser
    {
        public string Name { get; set; }

        public string Lastname { get; set; }

        public string NickName { get; set; }
        
        public string PictureUrl { get; set; }

        public string Bio { get; set; }

        public AccountKind Kind { get; set; }

        public string TimeZoneId { get; set; }

        public bool OfficeHoursEnabled { get; set; }

        public int OfficeFrom { get; set; }

        public int OfficeTo { get; set; }

        public int OfficeDays { get; set; }

        public DateTime? CaughtUpAt { get; set; }

        public DateTime CreatedAt { get; set; }

        public bool Closed { get; set; }

        public string FullName
        {
            get {
                var ret = $"{Name} {Lastname}";
                if (!string.IsNullOrEmpty(NickName))
                {
                    ret = $"{ret} ({NickName})";
                }
                return ret;
            }
        }

        public string DisplayName => $"{Name} {Lastname}".Trim();

        public ICollection<GroupMember> GroupMembers { get; set; }

    }
}
