namespace Tetas.Repositories.Contracts
{
    using Domain.Entities;
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;

    public interface IAssignment : IRepository<Assignment>
    {
        Task<Assignment> GetWithFilesAsync(long id);

        Task<List<AssignmentModel>> GetForGroupAsync(GroupAccess access);

        Task<List<AssignmentModel>> GetPendingAsync(string studentId);

        Task<List<AssignmentModel>> GetToGradeAsync(string staffId);

        Task<int> CountToGradeAsync(long id);

        Task<AssignmentDetailModel> GetDetailAsync(Assignment assignment, GroupAccess access);

        Task<Submission> GetSubmissionAsync(long assignmentId, string studentId);

        Task<Submission> SubmitAsync(Assignment assignment, string studentId, string body, List<Attachment> files);

        Task<Submission> GradeAsync(Assignment assignment, string studentId, GradeForm form, string graderId);

        Task<GradebookModel> GetGradebookAsync(long groupId, string onlyStudentId = null);

        Task<List<Assignment>> GetDueSoonAsync(DateTime from, DateTime until);

        Task<List<string>> GetStudentsWithoutWorkAsync(Assignment assignment);

        Task MarkReminderSentAsync(Assignment assignment);
    }
}
