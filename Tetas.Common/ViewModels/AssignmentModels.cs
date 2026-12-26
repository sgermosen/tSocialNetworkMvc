namespace Tetas.Common.ViewModels
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using Tetas.Domain.Entities;

    public enum WorkStatus
    {
        Pending,
        Missing,
        Submitted,
        SubmittedLate,
        Returned,
        Graded
    }

    public class AssignmentModel
    {
        public long Id { get; set; }

        public long GroupId { get; set; }

        public string GroupName { get; set; }

        public string GroupColor { get; set; }

        public string Title { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? DueAt { get; set; }

        public double MaxScore { get; set; }

        public bool AllowLate { get; set; }

        public bool IsStaff { get; set; }

        public WorkStatus Status { get; set; }

        public double? Score { get; set; }

        public DateTime? SubmittedAt { get; set; }

        public int StudentCount { get; set; }

        public int SubmittedCount { get; set; }

        public int ToGradeCount { get; set; }

        public static WorkStatus StatusOf(DateTime? dueAt, Submission submission, DateTime utcNow)
        {
            if (submission != null)
            {
                if (submission.Score.HasValue)
                {
                    return WorkStatus.Graded;
                }

                if (submission.SubmittedAt.HasValue)
                {
                    return dueAt.HasValue && submission.SubmittedAt > dueAt
                        ? WorkStatus.SubmittedLate
                        : WorkStatus.Submitted;
                }

                if (submission.GradedAt.HasValue)
                {
                    return WorkStatus.Returned;
                }
            }

            return dueAt.HasValue && dueAt < utcNow ? WorkStatus.Missing : WorkStatus.Pending;
        }
    }

    public class SubmissionModel
    {
        public long Id { get; set; }

        public PersonModel Student { get; set; }

        public string Body { get; set; }

        public DateTime? SubmittedAt { get; set; }

        public WorkStatus Status { get; set; }

        public double? Score { get; set; }

        public string Feedback { get; set; }

        public DateTime? GradedAt { get; set; }

        public PersonModel GradedBy { get; set; }

        public bool IsNewVersion => SubmittedAt.HasValue && Score == null && GradedBy == null && !string.IsNullOrEmpty(Feedback);

        public List<AttachmentModel> Attachments { get; set; } = new List<AttachmentModel>();
    }

    public class AssignmentDetailModel : AssignmentModel
    {
        public string Instructions { get; set; }

        public PersonModel Owner { get; set; }

        public List<AttachmentModel> Attachments { get; set; } = new List<AttachmentModel>();

        public SubmissionModel MySubmission { get; set; }

        public bool CanSubmit { get; set; }

        public bool CanManage { get; set; }

        public List<SubmissionModel> Submissions { get; set; } = new List<SubmissionModel>();
    }

    public class AssignmentForm : IValidatableObject
    {
        [Required(ErrorMessage = "Ponle un título a la tarea.")]
        [StringLength(150, ErrorMessage = "Usa menos de {1} caracteres.")]
        [Display(Name = "Título")]
        public string Name { get; set; }

        [StringLength(4000, ErrorMessage = "Las instrucciones no pueden pasar de {1} caracteres.")]
        [Display(Name = "Instrucciones")]
        public string Instructions { get; set; }

        [Display(Name = "Fecha de entrega")]
        public DateTime? DueAt { get; set; }

        [Range(1, 1000, ErrorMessage = "El valor debe estar entre {1} y {2} puntos.")]
        [Display(Name = "Vale")]
        public double MaxScore { get; set; } = 100;

        [Display(Name = "Aceptar entregas después de la fecha")]
        public bool AllowLate { get; set; } = true;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DueAt.HasValue && DueAt.Value.Year < 2000)
            {
                yield return new ValidationResult("Revisa la fecha de entrega.", new[] { nameof(DueAt) });
            }
        }
    }

    public class SubmissionForm
    {
        [StringLength(8000, ErrorMessage = "La respuesta no puede pasar de {1} caracteres.")]
        [Display(Name = "Tu respuesta")]
        public string Body { get; set; }

        public List<string> KeepFiles { get; set; } = new List<string>();
    }

    public class GradeForm
    {
        [Range(0, 1000, ErrorMessage = "La nota debe estar entre {1} y {2}.")]
        [Display(Name = "Nota")]
        public double? Score { get; set; }

        [StringLength(2000, ErrorMessage = "El comentario no puede pasar de {1} caracteres.")]
        [Display(Name = "Comentario para el estudiante")]
        public string Feedback { get; set; }

        public bool Return { get; set; }
    }

    public class GradebookModel
    {
        public List<AssignmentModel> Assignments { get; set; } = new List<AssignmentModel>();

        public List<GradebookRow> Rows { get; set; } = new List<GradebookRow>();
    }

    public class GradebookRow
    {
        public PersonModel Student { get; set; }

        public Dictionary<long, GradebookCell> Cells { get; set; } = new Dictionary<long, GradebookCell>();

        public double? Average { get; set; }
    }

    public class GradebookCell
    {
        public WorkStatus Status { get; set; }

        public double? Score { get; set; }
    }
}
