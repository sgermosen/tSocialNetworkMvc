namespace Tetas.Web.Services
{
    using Microsoft.AspNetCore.Http;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;
    using Tetas.Repositories.Contracts;
    using Tetas.Repositories.Implementations;
    using Tetas.Web.Helpers;

    public class AssignmentService
    {
        private readonly IAssignment _assignments;
        private readonly IGroup _groups;
        private readonly IAttachment _attachments;
        private readonly IFileHelper _files;
        private readonly INotificationService _notifications;

        public AssignmentService(IAssignment assignments, IGroup groups, IAttachment attachments,
            IFileHelper files, INotificationService notifications)
        {
            _assignments = assignments;
            _groups = groups;
            _attachments = attachments;
            _files = files;
            _notifications = notifications;
        }

        private async Task<(Assignment Assignment, GroupAccess Access)> FindAsync(long id, string userId)
        {
            var assignment = await _assignments.GetWithFilesAsync(id);
            if (assignment == null)
            {
                return (null, null);
            }

            var access = await _groups.GetAccessAsync(assignment.GroupId, userId);
            return access.IsMember ? (assignment, access) : (null, null);
        }

        public async Task<Result<List<AssignmentModel>>> GetForGroupAsync(long groupId, string userId)
        {
            var access = await _groups.GetAccessAsync(groupId, userId);
            return access.IsMember
                ? await _assignments.GetForGroupAsync(access)
                : Result<List<AssignmentModel>>.NotFound();
        }

        public async Task<Result<AssignmentDetailModel>> GetAsync(long id, string userId)
        {
            var (assignment, access) = await FindAsync(id, userId);
            return assignment == null
                ? Result<AssignmentDetailModel>.NotFound()
                : await _assignments.GetDetailAsync(assignment, access);
        }

        public async Task<Result<Assignment>> CreateAsync(long groupId, AssignmentForm form,
            IReadOnlyCollection<IFormFile> files, ApplicationUser author)
        {
            var access = await _groups.GetAccessAsync(groupId, author.Id);
            if (!access.IsMember)
            {
                return Result<Assignment>.NotFound();
            }

            if (!access.CanManage)
            {
                return Result<Assignment>.Forbidden("Solo el docente puede poner tareas.");
            }

            var saved = await SaveFilesAsync(files, author.Id);
            if (!saved.Succeeded)
            {
                return Result<Assignment>.From(saved);
            }

            var assignment = await _assignments.AddAsync(new Assignment
            {
                GroupId = groupId,
                OwnerId = author.Id,
                Name = form.Name.Trim(),
                Instructions = form.Instructions?.Trim(),
                DueAt = form.DueAt,
                MaxScore = form.MaxScore,
                AllowLate = form.AllowLate,
                CreatedAt = DateTime.UtcNow,
                Attachments = saved.Value
            });

            await _notifications.NotifyAsync(await _groups.GetStudentIdsAsync(groupId), new Notification
            {
                Kind = NotificationKind.Assignment,
                ActorId = author.Id,
                Message = $"Nueva tarea en {access.Group.Name}: «{assignment.Name}»",
                Url = $"/tareas/{assignment.Id}",
                GroupId = groupId,
                TargetId = assignment.Id
            });

            return assignment;
        }

        public async Task<Result<Assignment>> UpdateAsync(long id, AssignmentForm form,
            IReadOnlyCollection<IFormFile> files, IReadOnlyCollection<string> keepFiles, string userId)
        {
            var (assignment, access) = await FindAsync(id, userId);
            if (assignment == null)
            {
                return Result<Assignment>.NotFound();
            }

            if (!access.CanManage)
            {
                return Result<Assignment>.Forbidden();
            }

            var saved = await SaveFilesAsync(files, userId);
            if (!saved.Succeeded)
            {
                return Result<Assignment>.From(saved);
            }

            await RemoveFilesAsync(assignment.Attachments, keepFiles);

            var moved = assignment.DueAt != form.DueAt;
            assignment.Name = form.Name.Trim();
            assignment.Instructions = form.Instructions?.Trim();
            assignment.DueAt = form.DueAt;
            assignment.MaxScore = form.MaxScore;
            assignment.AllowLate = form.AllowLate;
            if (moved)
            {
                assignment.ReminderSentAt = null;
            }

            foreach (var file in saved.Value)
            {
                file.AssignmentId = assignment.Id;
                assignment.Attachments.Add(file);
            }

            await _assignments.UpdateAsync(assignment);

            if (moved)
            {
                await _notifications.NotifyAsync(await _assignments.GetStudentsWithoutWorkAsync(assignment), new Notification
                {
                    Kind = NotificationKind.Assignment,
                    ActorId = userId,
                    Message = $"Cambió la fecha de entrega de «{assignment.Name}»",
                    Url = $"/tareas/{assignment.Id}",
                    GroupId = assignment.GroupId,
                    TargetId = assignment.Id
                });
            }

            return assignment;
        }

        public async Task<Result<long>> DeleteAsync(long id, string userId)
        {
            var (assignment, access) = await FindAsync(id, userId);
            if (assignment == null)
            {
                return Result<long>.NotFound();
            }

            if (!access.CanManage)
            {
                return Result<long>.Forbidden();
            }

            assignment.Deleted = true;
            await _assignments.UpdateAsync(assignment);
            return assignment.GroupId;
        }

        public async Task<Result> SubmitAsync(long id, SubmissionForm form, IReadOnlyCollection<IFormFile> files, ApplicationUser student)
        {
            var (assignment, access) = await FindAsync(id, student.Id);
            if (assignment == null)
            {
                return Result.NotFound();
            }

            var current = await _assignments.GetSubmissionAsync(id, student.Id);
            if (!AssignmentRepository.CanSubmit(assignment, current, access, DateTime.UtcNow))
            {
                return Result.Forbidden(current?.Score != null
                    ? "Esta tarea ya tiene nota, así que no puedes cambiar tu entrega."
                    : "Esta tarea ya no recibe entregas.");
            }

            var keep = form.KeepFiles ?? new List<string>();
            var kept = current?.Attachments?.Count(a => keep.Contains(a.Key)) ?? 0;
            if (string.IsNullOrWhiteSpace(form.Body) && kept == 0 && (files == null || files.Count == 0))
            {
                return Result.Invalid("Escribe tu respuesta o adjunta un archivo antes de entregar.");
            }

            if (kept + (files?.Count ?? 0) > FileHelper.MaxFiles)
            {
                return Result.Invalid($"Puedes adjuntar hasta {FileHelper.MaxFiles} archivos.");
            }

            var saved = await SaveFilesAsync(files, student.Id);
            if (!saved.Succeeded)
            {
                return saved;
            }

            if (current != null)
            {
                await RemoveFilesAsync(current.Attachments, keep);
            }

            await _assignments.SubmitAsync(assignment, student.Id, form.Body, saved.Value);

            var others = await _assignments.CountToGradeAsync(id) - 1;
            var who = others > 0 ? $"{student.DisplayName} y {others} más entregaron" : $"{student.DisplayName} entregó";

            await _notifications.NotifyAsync(new[] { assignment.OwnerId }, new Notification
            {
                Kind = NotificationKind.Assignment,
                ActorId = student.Id,
                Message = $"{who} «{assignment.Name}»",
                Url = $"/tareas/{assignment.Id}",
                GroupId = assignment.GroupId,
                TargetId = assignment.Id
            });

            return Result.Ok();
        }

        public async Task<Result> GradeAsync(long id, string studentId, GradeForm form, string graderId)
        {
            var (assignment, access) = await FindAsync(id, graderId);
            if (assignment == null)
            {
                return Result.NotFound();
            }

            if (!access.CanManage)
            {
                return Result.Forbidden();
            }

            var students = await _groups.GetStudentIdsAsync(assignment.GroupId);
            if (!students.Contains(studentId))
            {
                return Result.NotFound();
            }

            if (form.Score > assignment.MaxScore)
            {
                return Result.Invalid($"La nota más alta de esta tarea es {TextHelper.Score(assignment.MaxScore)}.");
            }

            var current = await _assignments.GetSubmissionAsync(id, studentId);
            if (form.Return && current?.SubmittedAt == null)
            {
                return Result.Invalid("Todavía no hay una entrega que devolver.");
            }

            if (form.Return && string.IsNullOrWhiteSpace(form.Feedback))
            {
                return Result.Invalid("Explícale en el comentario qué debe corregir.");
            }

            if (!form.Return && form.Score == null && string.IsNullOrWhiteSpace(form.Feedback) && current?.Score == null)
            {
                return Result.Invalid("Escribe una nota o un comentario.");
            }

            var changed = current?.Score != form.Score || form.Return;
            await _assignments.GradeAsync(assignment, studentId, form, graderId);

            if (changed && (form.Return || form.Score.HasValue))
            {
                await _notifications.NotifyAsync(new[] { studentId }, new Notification
                {
                    Kind = NotificationKind.Grade,
                    ActorId = graderId,
                    Message = form.Return
                        ? $"Te devolvieron «{assignment.Name}» para que la corrijas"
                        : $"Ya está tu nota de «{assignment.Name}»",
                    Url = $"/tareas/{assignment.Id}",
                    GroupId = assignment.GroupId,
                    TargetId = assignment.Id
                });
            }

            return Result.Ok();
        }

        private async Task<Result<List<Attachment>>> SaveFilesAsync(IReadOnlyCollection<IFormFile> files, string ownerId)
        {
            var error = _files.Validate(files);
            if (error != null)
            {
                return Result<List<Attachment>>.Invalid(error);
            }

            try
            {
                return await _files.SaveAsync(files, ownerId);
            }
            catch (FileException ex)
            {
                return Result<List<Attachment>>.Invalid(ex.Message);
            }
        }

        private async Task RemoveFilesAsync(ICollection<Attachment> attachments, IReadOnlyCollection<string> keep)
        {
            var gone = attachments.Where(a => keep == null || !keep.Contains(a.Key)).ToList();
            if (gone.Count > 0)
            {
                _files.Delete(await _attachments.RemoveAsync(gone));
            }
        }
    }
}
