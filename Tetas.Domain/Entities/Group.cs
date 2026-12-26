using System.Collections.Generic;

namespace Tetas.Domain.Entities
{
    using Helpers;
    using System;

    public class Group : BaseEntity, IBaseEntity
    {

        public string Link { get; set; }

        public string PictureUrl { get; set; }

        public string Description { get; set; }

        public string Section { get; set; }

        public string Color { get; set; }

        public string Code { get; set; }

        public bool CodeEnabled { get; set; }

        public bool RequireApproval { get; set; }

        public bool StudentsCanPost { get; set; }

        public bool StudentsCanMessage { get; set; }

        public bool Archived { get; set; }

        public DateTime CreationDate { get; set; }

        public string OwnerId { get; set; }

        public ApplicationUser Owner { get; set; }

        public GroupType Type { get; set; }

        public Privacy Privacy { get; set; }

        public ICollection<Post> Posts { get; set; }

        public ICollection<GroupMember> GroupMembers { get; set; }

        public ICollection<Assignment> Assignments { get; set; }

        public ICollection<Quiz> Quizzes { get; set; }

    }
}
