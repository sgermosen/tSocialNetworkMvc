namespace Tetas.Common.ViewModels
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using System.Linq;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;

    public class AttachmentModel
    {
        public string Key { get; set; }

        public string FileName { get; set; }

        public string ContentType { get; set; }

        public long Size { get; set; }

        public int? Width { get; set; }

        public int? Height { get; set; }

        public bool IsImage => ContentType != null && ContentType.StartsWith("image/");

        public string Url => $"/archivos/{Key}/{Uri.EscapeDataString(FileName ?? "archivo")}";

        public static List<AttachmentModel> From(IEnumerable<Attachment> items)
        {
            return (items ?? Enumerable.Empty<Attachment>())
                .OrderBy(x => x.Id)
                .Select(x => new AttachmentModel
                {
                    Key = x.Key,
                    FileName = x.FileName,
                    ContentType = x.ContentType,
                    Size = x.Size,
                    Width = x.Width,
                    Height = x.Height
                }).ToList();
        }
    }

    public class ReactionModel
    {
        public ReactionType Type { get; set; }

        public int Count { get; set; }

        public bool Mine { get; set; }
    }

    public class CommentModel
    {
        public long Id { get; set; }

        public long PostId { get; set; }

        public PersonModel Owner { get; set; }

        public bool OwnerIsStaff { get; set; }

        public string Body { get; set; }

        public DateTime Date { get; set; }

        public DateTime? UpdatedDate { get; set; }

        public bool IsMine { get; set; }

        public bool CanDelete { get; set; }
    }

    public class PostModel
    {
        public long Id { get; set; }

        public long? GroupId { get; set; }

        public string GroupName { get; set; }

        public string GroupColor { get; set; }

        public PersonModel Owner { get; set; }

        public bool OwnerIsStaff { get; set; }

        public string Title { get; set; }

        public string Body { get; set; }

        public PostKind Kind { get; set; }

        public bool Pinned { get; set; }

        public DateTime Date { get; set; }

        public DateTime? UpdatedDate { get; set; }

        public List<AttachmentModel> Attachments { get; set; } = new List<AttachmentModel>();

        public List<ReactionModel> Reactions { get; set; } = new List<ReactionModel>();

        public int CommentCount { get; set; }

        public List<CommentModel> Comments { get; set; } = new List<CommentModel>();

        public int ReadCount { get; set; }

        public int AudienceCount { get; set; }

        public bool IsNew { get; set; }

        public bool IsMine { get; set; }

        public bool CanEdit { get; set; }

        public bool CanDelete { get; set; }

        public bool CanPin { get; set; }

        public bool CanComment { get; set; }

        public bool ShowReads { get; set; }
    }

    public class PostForm
    {
        [StringLength(100, ErrorMessage = "Usa menos de {1} caracteres.")]
        [Display(Name = "Título")]
        public string Name { get; set; }

        [StringLength(4000, ErrorMessage = "El texto no puede pasar de {1} caracteres.")]
        [Display(Name = "Mensaje")]
        public string Body { get; set; }

        [EnumDataType(typeof(PostKind), ErrorMessage = "Elige un tipo de publicación.")]
        public PostKind Kind { get; set; }
    }

    public class CommentForm
    {
        [Required(ErrorMessage = "Escribe tu comentario.")]
        [StringLength(2000, ErrorMessage = "El comentario no puede pasar de {1} caracteres.")]
        [Display(Name = "Comentario")]
        public string Body { get; set; }
    }

    public class ReadersModel
    {
        public List<PersonModel> Read { get; set; } = new List<PersonModel>();

        public List<PersonModel> Unread { get; set; } = new List<PersonModel>();
    }
}
