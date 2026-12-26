using System;
using System.Collections.Generic;
using System.Text;
using Tetas.Domain.Helpers;

namespace Tetas.Domain.Entities
{
    public class Post:   BaseEntity, IBaseEntity
    {
        //[AllowHtml]
        //[DataType(DataType.MultilineText)]
        public string Body { get; set; }

       // [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy hh:mm}", ApplyFormatInEditMode = true)]
        public DateTime Date { get; set; }

        public DateTime? UpdatedDate { get; set; }

        public string OwnerId { get; set; }

        public ApplicationUser Owner { get; set; }

        public long? GroupId { get; set; }

        public Group Group { get; set; }

        public PostKind Kind { get; set; }

        public bool Pinned { get; set; }

        //public Privacy Privacy { get; set; }

        public ICollection<PostComment> PostComments { get; set; }

        public ICollection<Reaction> Reactions { get; set; }

        public ICollection<Attachment> Attachments { get; set; }

        public ICollection<PostRead> Reads { get; set; }

    }
}
