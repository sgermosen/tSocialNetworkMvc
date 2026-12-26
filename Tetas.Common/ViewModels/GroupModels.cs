namespace Tetas.Common.ViewModels
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;

    public class GroupAccess
    {
        public Group Group { get; set; }

        public GroupMember Member { get; set; }

        public bool Exists => Group != null;

        public bool IsMember => Exists && Member.IsActive();

        public bool IsStaff => IsMember && Member.MemberType.IsStaff();

        public bool IsOwner => IsMember && Group.OwnerId == Member.UserId;

        public bool IsStudent => IsMember && Member.MemberType == MemberType.Publisher;

        public bool CanWrite => IsMember && !Group.Archived && Member.MemberType != MemberType.Consultant;

        public bool CanPost => CanWrite && (IsStaff || Group.StudentsCanPost);

        public bool CanManage => IsStaff && !Group.Archived;
    }

    public class GroupCardModel
    {
        public long Id { get; set; }

        public string Name { get; set; }

        public string Section { get; set; }

        public string Color { get; set; }

        public int Pattern => (int)(Id % 5);

        public bool Archived { get; set; }

        public MemberType Role { get; set; }

        public bool IsStaff => Role.IsStaff();

        public PersonModel Owner { get; set; }

        public int StudentCount { get; set; }

        public int PendingCount { get; set; }

        public int UnreadCount { get; set; }

        public int RequestCount { get; set; }
    }

    public class GroupDetailModel : GroupCardModel
    {
        public string Description { get; set; }

        public string Type { get; set; }

        public string Code { get; set; }

        public bool CodeEnabled { get; set; }

        public bool RequireApproval { get; set; }

        public bool StudentsCanPost { get; set; }

        public bool StudentsCanMessage { get; set; }

        public bool Muted { get; set; }

        public bool IsOwner { get; set; }

        public bool IsStudent { get; set; }

        public bool CanPost { get; set; }

        public bool CanWrite { get; set; }

        public bool CanManage { get; set; }

        public string InviteUrl { get; set; }
    }

    public class GroupPreviewModel
    {
        public long Id { get; set; }

        public string Name { get; set; }

        public string Section { get; set; }

        public string Color { get; set; }

        public int Pattern => (int)(Id % 5);

        public string Code { get; set; }

        public PersonModel Owner { get; set; }

        public int StudentCount { get; set; }

        public bool RequireApproval { get; set; }

        public bool IsMember { get; set; }

        public bool IsPending { get; set; }
    }

    public class GroupForm
    {
        [Required(ErrorMessage = "Escribe el nombre de la clase.")]
        [StringLength(100, ErrorMessage = "Usa menos de {1} caracteres.")]
        [Display(Name = "Nombre de la clase")]
        public string Name { get; set; }

        [StringLength(60, ErrorMessage = "Usa menos de {1} caracteres.")]
        [Display(Name = "Curso o sección")]
        public string Section { get; set; }

        [StringLength(1000, ErrorMessage = "Usa menos de {1} caracteres.")]
        [Display(Name = "Descripción")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Elige un color.")]
        [RegularExpression("^(" + ClassColors.Pattern + ")$", ErrorMessage = "Elige un color de la lista.")]
        public string Color { get; set; } = ClassColors.Default;

        [Display(Name = "Tipo")]
        public long TypeId { get; set; }

        [Display(Name = "Revisar cada solicitud antes de dejar entrar")]
        public bool RequireApproval { get; set; }

        [Display(Name = "Permitir entrar con el código")]
        public bool CodeEnabled { get; set; } = true;

        [Display(Name = "Los estudiantes pueden publicar en el muro")]
        public bool StudentsCanPost { get; set; } = true;

        [Display(Name = "Los estudiantes pueden escribirse entre ellos")]
        public bool StudentsCanMessage { get; set; }
    }

    public class JoinForm
    {
        [Required(ErrorMessage = "Escribe el código que te dio tu docente.")]
        [StringLength(12, ErrorMessage = "Ese código es demasiado largo.")]
        [Display(Name = "Código de la clase")]
        public string Code { get; set; }
    }

    public enum JoinStatus
    {
        NotFound,
        Closed,
        Banned,
        Joined,
        Pending,
        AlreadyMember
    }

    public class JoinResult
    {
        public JoinStatus Status { get; set; }

        public long GroupId { get; set; }

        public string GroupName { get; set; }
    }

    public class MemberModel
    {
        public long Id { get; set; }

        public PersonModel Person { get; set; }

        public MemberType Role { get; set; }

        public bool IsOwner { get; set; }

        public bool Pending { get; set; }

        public bool Banned { get; set; }

        public string Reason { get; set; }

        public DateTime Since { get; set; }

        public bool CanMessage { get; set; }

        public bool IsMe { get; set; }
    }

    public class WallPage
    {
        public GroupDetailModel Class { get; set; }

        public List<PostModel> Posts { get; set; } = new List<PostModel>();

        public List<AssignmentModel> Upcoming { get; set; } = new List<AssignmentModel>();

        public QuizModel Live { get; set; }
    }
}
