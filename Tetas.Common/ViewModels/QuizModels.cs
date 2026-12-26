namespace Tetas.Common.ViewModels
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using System.Linq;

    public class QuizModel
    {
        public long Id { get; set; }

        public long GroupId { get; set; }

        public string GroupName { get; set; }

        public string GroupColor { get; set; }

        public string Title { get; set; }

        public string Description { get; set; }

        public DateTime CreatedAt { get; set; }

        public bool Published { get; set; }

        public DateTime? ClosesAt { get; set; }

        public int MaxAttempts { get; set; }

        public int SecondsPerQuestion { get; set; }

        public bool ShuffleQuestions { get; set; }

        public int QuestionCount { get; set; }

        public bool IsStaff { get; set; }

        public bool CanManage { get; set; }

        public int AttemptsUsed { get; set; }

        public int? BestCorrect { get; set; }

        public int? BestTotal { get; set; }

        public long? OpenAttemptId { get; set; }

        public long? LastAttemptId { get; set; }

        public int ParticipantCount { get; set; }

        public int StudentCount { get; set; }

        public bool IsLive { get; set; }

        public bool IsClosed => ClosesAt.HasValue && ClosesAt < DateTime.UtcNow;

        public bool CanStart => !IsStaff && Published && !IsClosed
                                && (OpenAttemptId.HasValue || MaxAttempts == 0 || AttemptsUsed < MaxAttempts);
    }

    public class QuizForm : IValidatableObject
    {
        [Required(ErrorMessage = "Ponle un título al quiz.")]
        [StringLength(150, ErrorMessage = "Usa menos de {1} caracteres.")]
        [Display(Name = "Título")]
        public string Name { get; set; }

        [StringLength(1000, ErrorMessage = "Usa menos de {1} caracteres.")]
        [Display(Name = "Indicaciones")]
        public string Description { get; set; }

        [Range(5, 300, ErrorMessage = "Usa entre {1} y {2} segundos.")]
        [Display(Name = "Segundos por pregunta en vivo")]
        public int SecondsPerQuestion { get; set; } = 20;

        [Range(0, 20, ErrorMessage = "Usa entre {1} y {2} intentos.")]
        [Display(Name = "Intentos")]
        public int MaxAttempts { get; set; } = 1;

        [Display(Name = "Mezclar el orden de las preguntas")]
        public bool ShuffleQuestions { get; set; } = true;

        [Display(Name = "Cierra el")]
        public DateTime? ClosesAt { get; set; }

        public bool Published { get; set; }

        public List<QuestionForm> Questions { get; set; } = new List<QuestionForm>();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Questions == null || Questions.Count == 0)
            {
                yield return new ValidationResult("Agrega al menos una pregunta.", new[] { nameof(Questions) });
                yield break;
            }

            if (Questions.Count > 50)
            {
                yield return new ValidationResult("Un quiz puede tener hasta 50 preguntas.", new[] { nameof(Questions) });
            }

            for (var i = 0; i < Questions.Count; i++)
            {
                var question = Questions[i];
                var options = (question.Options ?? new List<OptionForm>())
                    .Where(x => !string.IsNullOrWhiteSpace(x.Text)).ToList();

                if (string.IsNullOrWhiteSpace(question.Text))
                {
                    yield return new ValidationResult($"Escribe la pregunta {i + 1}.", new[] { nameof(Questions) });
                }

                if (options.Count < 2)
                {
                    yield return new ValidationResult($"La pregunta {i + 1} necesita al menos dos opciones.", new[] { nameof(Questions) });
                }
                else if (options.Count > 4)
                {
                    yield return new ValidationResult($"La pregunta {i + 1} puede tener hasta cuatro opciones.", new[] { nameof(Questions) });
                }
                else if (options.Count(x => x.IsCorrect) != 1)
                {
                    yield return new ValidationResult($"Marca cuál es la opción correcta de la pregunta {i + 1}.", new[] { nameof(Questions) });
                }
            }
        }
    }

    public class QuestionForm
    {
        public long Id { get; set; }

        [StringLength(500, ErrorMessage = "La pregunta no puede pasar de {1} caracteres.")]
        public string Text { get; set; }

        [StringLength(500, ErrorMessage = "La explicación no puede pasar de {1} caracteres.")]
        public string Explanation { get; set; }

        public List<OptionForm> Options { get; set; } = new List<OptionForm>();
    }

    public class OptionForm
    {
        public long Id { get; set; }

        [StringLength(200, ErrorMessage = "La opción no puede pasar de {1} caracteres.")]
        public string Text { get; set; }

        public bool IsCorrect { get; set; }
    }

    public class QuestionModel
    {
        public long Id { get; set; }

        public string Text { get; set; }

        public string Explanation { get; set; }

        public List<OptionModel> Options { get; set; } = new List<OptionModel>();

        public long? ChosenId { get; set; }

        public long? CorrectId { get; set; }

        public int AnswerCount { get; set; }

        public int CorrectCount { get; set; }
    }

    public class OptionModel
    {
        public long Id { get; set; }

        public string Text { get; set; }

        public int Count { get; set; }
    }

    public class QuizAttemptModel
    {
        public long Id { get; set; }

        public QuizModel Quiz { get; set; }

        public PersonModel Person { get; set; }

        public DateTime StartedAt { get; set; }

        public DateTime? FinishedAt { get; set; }

        public int Correct { get; set; }

        public int Total { get; set; }

        public bool Live { get; set; }

        public List<QuestionModel> Questions { get; set; } = new List<QuestionModel>();
    }

    public class QuizReportModel
    {
        public QuizModel Quiz { get; set; }

        public List<QuestionModel> Questions { get; set; } = new List<QuestionModel>();

        public List<QuizAttemptModel> Attempts { get; set; } = new List<QuizAttemptModel>();

        public List<PersonModel> Missing { get; set; } = new List<PersonModel>();
    }
}
