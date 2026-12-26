namespace Tetas.Common.ViewModels
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using Tetas.Domain.Helpers;

    public class ConversationModel
    {
        public long Id { get; set; }

        public PersonModel Person { get; set; }

        public string LastMessage { get; set; }

        public bool LastIsMine { get; set; }

        public DateTime LastMessageAt { get; set; }

        public int Unread { get; set; }
    }

    public class ChatModel
    {
        public long Id { get; set; }

        public PersonModel Person { get; set; }

        public bool CanWrite { get; set; }

        public bool IsBlocked { get; set; }

        public DateTime? OpensAt { get; set; }

        public string OfficeHours { get; set; }

        public bool HasMore { get; set; }

        public List<MessageModel> Messages { get; set; } = new List<MessageModel>();
    }

    public class MessageModel
    {
        public long Id { get; set; }

        public long ConversationId { get; set; }

        public string SenderId { get; set; }

        public bool IsMine { get; set; }

        public string Body { get; set; }

        public DateTime SentAt { get; set; }

        public DateTime? ReadAt { get; set; }

        public bool Deleted { get; set; }

        public List<AttachmentModel> Attachments { get; set; } = new List<AttachmentModel>();
    }

    public class ContactModel
    {
        public PersonModel Person { get; set; }

        public MemberType Role { get; set; }

        public string Classes { get; set; }
    }

    public class MessageForm
    {
        [StringLength(4000, ErrorMessage = "El mensaje no puede pasar de {1} caracteres.")]
        public string Body { get; set; }
    }

    public class NotificationModel
    {
        public long Id { get; set; }

        public NotificationKind Kind { get; set; }

        public PersonModel Actor { get; set; }

        public string Message { get; set; }

        public string Url { get; set; }

        public long? GroupId { get; set; }

        public long? TargetId { get; set; }

        public bool IsRead { get; set; }

        public DateTime CreatedAt { get; set; }
    }

    public class CountersModel
    {
        public int Messages { get; set; }

        public int Notifications { get; set; }
    }

    public class TodayModel
    {
        public bool IsTeacher { get; set; }

        public bool HasClasses => Groups.Count > 0;

        public List<GroupCardModel> Groups { get; set; } = new List<GroupCardModel>();

        public List<GroupPreviewModel> Waiting { get; set; } = new List<GroupPreviewModel>();

        public List<AssignmentModel> Pending { get; set; } = new List<AssignmentModel>();

        public List<AssignmentModel> ToGrade { get; set; } = new List<AssignmentModel>();

        public List<QuizModel> Quizzes { get; set; } = new List<QuizModel>();

        public List<PostModel> News { get; set; } = new List<PostModel>();
    }

    public class ReportForm
    {
        [Required(ErrorMessage = "Dinos qué estás denunciando.")]
        [EnumDataType(typeof(ReportTarget), ErrorMessage = "No reconocemos lo que quieres denunciar.")]
        public ReportTarget? Target { get; set; }

        [Required(ErrorMessage = "Falta lo que quieres denunciar.")]
        [StringLength(64)]
        public string TargetId { get; set; }

        [Required(ErrorMessage = "Cuéntanos qué pasó.")]
        [StringLength(500, ErrorMessage = "Usa menos de {1} caracteres.")]
        [Display(Name = "Motivo")]
        public string Reason { get; set; }
    }

    public class ReportModel
    {
        public long Id { get; set; }

        public ReportTarget Target { get; set; }

        public string TargetId { get; set; }

        public PersonModel Reporter { get; set; }

        public PersonModel ReportedUser { get; set; }

        public string Snapshot { get; set; }

        public string Reason { get; set; }

        public ReportStatus Status { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? ResolvedAt { get; set; }

        public PersonModel ResolvedBy { get; set; }

        public int SameTargetCount { get; set; }

        public List<AttachmentModel> Attachments { get; set; } = new List<AttachmentModel>();
    }

    public class ChatPage
    {
        public List<ConversationModel> Conversations { get; set; } = new List<ConversationModel>();

        public ChatModel Chat { get; set; }
    }
}
