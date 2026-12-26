namespace Tetas.Repositories.Implementations
{
    using Contracts;
    using Domain.Entities;
    using Domain.Helpers;
    using Infraestructure;
    using Microsoft.EntityFrameworkCore;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;

    public class AssignmentRepository : Repository<Assignment>, IAssignment
    {
        private const int KeepOverdueDays = 45;

        private readonly ApplicationDbContext _context;

        public AssignmentRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task<Assignment> GetWithFilesAsync(long id)
        {
            return await _context.Assignments
                .Include(a => a.Owner)
                .Include(a => a.Attachments)
                .FirstOrDefaultAsync(a => a.Id == id);
        }

        public async Task<List<AssignmentModel>> GetForGroupAsync(GroupAccess access)
        {
            return await SelectAsync(
                _context.Assignments.Where(a => a.GroupId == access.Group.Id),
                access.Member.UserId, access.IsStaff);
        }

        public async Task<List<AssignmentModel>> GetPendingAsync(string studentId)
        {
            var oldest = DateTime.UtcNow.AddDays(-KeepOverdueDays);
            var query = _context.Assignments.Where(a => !a.Group.Archived && !a.Group.Deleted
                && a.Group.GroupMembers.Any(m => m.UserId == studentId && m.State && !m.Banned
                    && m.MemberType == MemberType.Publisher
                    && (a.DueAt == null || a.DueAt >= m.ApplicationDate))
                && (a.DueAt == null || a.DueAt >= oldest)
                && (a.DueAt == null || a.AllowLate || a.DueAt >= DateTime.UtcNow)
                && !a.Submissions.Any(s => s.StudentId == studentId && (s.SubmittedAt != null || s.Score != null)));

            return (await SelectAsync(query, studentId, false))
                .OrderBy(a => a.DueAt ?? DateTime.MaxValue)
                .ToList();
        }

        public async Task<List<AssignmentModel>> GetToGradeAsync(string staffId)
        {
            var query = _context.Assignments.Where(a => !a.Group.Archived && !a.Group.Deleted
                && a.Group.GroupMembers.Any(m => m.UserId == staffId && m.State && !m.Banned
                    && (m.MemberType == MemberType.Admin || m.MemberType == MemberType.Moderator))
                && a.Submissions.Any(s => s.SubmittedAt != null && s.Score == null));

            return (await SelectAsync(query, staffId, true))
                .Where(a => a.ToGradeCount > 0)
                .OrderBy(a => a.DueAt ?? DateTime.MaxValue)
                .ToList();
        }

        public async Task<int> CountToGradeAsync(long id)
        {
            return await _context.Submissions
                .CountAsync(s => s.AssignmentId == id && s.SubmittedAt != null && s.Score == null
                                 && s.Assignment.Group.GroupMembers.Any(m => m.UserId == s.StudentId && m.State && !m.Banned
                                                                             && m.MemberType == MemberType.Publisher));
        }

        private async Task<List<AssignmentModel>> SelectAsync(IQueryable<Assignment> query, string userId, bool isStaff)
        {
            var now = DateTime.UtcNow;
            var rows = await query.AsNoTracking()
                .Select(a => new
                {
                    Assignment = a,
                    GroupName = a.Group.Name,
                    a.Group.Color,
                    Mine = a.Submissions.FirstOrDefault(s => s.StudentId == userId),
                    Students = a.Group.GroupMembers
                        .Count(m => m.State && !m.Banned && m.MemberType == MemberType.Publisher),
                    Submitted = a.Group.GroupMembers
                        .Count(m => m.State && !m.Banned && m.MemberType == MemberType.Publisher
                                    && a.Submissions.Any(s => s.StudentId == m.UserId && (s.SubmittedAt != null || s.Score != null))),
                    ToGrade = a.Group.GroupMembers
                        .Count(m => m.State && !m.Banned && m.MemberType == MemberType.Publisher
                                    && a.Submissions.Any(s => s.StudentId == m.UserId && s.SubmittedAt != null && s.Score == null))
                })
                .ToListAsync();

            return rows
                .OrderByDescending(r => r.Assignment.DueAt ?? DateTime.MaxValue)
                .ThenByDescending(r => r.Assignment.Id)
                .Select(r => new AssignmentModel
                {
                    Id = r.Assignment.Id,
                    GroupId = r.Assignment.GroupId,
                    GroupName = r.GroupName,
                    GroupColor = r.Color,
                    Title = r.Assignment.Name,
                    CreatedAt = r.Assignment.CreatedAt,
                    DueAt = r.Assignment.DueAt,
                    MaxScore = r.Assignment.MaxScore,
                    AllowLate = r.Assignment.AllowLate,
                    IsStaff = isStaff,
                    Status = AssignmentModel.StatusOf(r.Assignment.DueAt, r.Mine, now),
                    Score = r.Mine?.Score,
                    SubmittedAt = r.Mine?.SubmittedAt,
                    StudentCount = isStaff ? r.Students : 0,
                    SubmittedCount = isStaff ? r.Submitted : 0,
                    ToGradeCount = isStaff ? r.ToGrade : 0
                }).ToList();
        }

        public async Task<AssignmentDetailModel> GetDetailAsync(Assignment assignment, GroupAccess access)
        {
            var userId = access.Member.UserId;
            var now = DateTime.UtcNow;
            var row = (await SelectAsync(_context.Assignments.Where(a => a.Id == assignment.Id), userId, access.IsStaff)).First();

            var detail = new AssignmentDetailModel
            {
                Id = row.Id,
                GroupId = row.GroupId,
                GroupName = row.GroupName,
                GroupColor = row.GroupColor,
                Title = row.Title,
                CreatedAt = row.CreatedAt,
                DueAt = row.DueAt,
                MaxScore = row.MaxScore,
                AllowLate = row.AllowLate,
                IsStaff = row.IsStaff,
                Status = row.Status,
                Score = row.Score,
                SubmittedAt = row.SubmittedAt,
                StudentCount = row.StudentCount,
                SubmittedCount = row.SubmittedCount,
                ToGradeCount = row.ToGradeCount,
                Instructions = assignment.Instructions,
                Owner = PersonModel.From(assignment.Owner),
                Attachments = AttachmentModel.From(assignment.Attachments),
                CanManage = access.CanManage
            };

            if (access.IsStudent)
            {
                var mine = await GetSubmissionAsync(assignment.Id, userId);
                detail.MySubmission = mine == null ? null : ToModel(mine, assignment.DueAt, now);
                detail.CanSubmit = CanSubmit(assignment, mine, access, now);
            }

            if (access.IsStaff)
            {
                var students = await _context.GroupMembers.AsNoTracking()
                    .Include(m => m.User)
                    .Where(m => m.GroupId == assignment.GroupId && m.State && !m.Banned && m.MemberType == MemberType.Publisher)
                    .OrderBy(m => m.User.Lastname).ThenBy(m => m.User.Name)
                    .ToListAsync();

                var submissions = await _context.Submissions.AsNoTracking()
                    .Include(s => s.Student)
                    .Include(s => s.GradedBy)
                    .Include(s => s.Attachments)
                    .Where(s => s.AssignmentId == assignment.Id)
                    .AsSplitQuery()
                    .ToDictionaryAsync(s => s.StudentId);

                detail.Submissions = students.Select(m => submissions.TryGetValue(m.UserId, out var submission)
                    ? ToModel(submission, assignment.DueAt, now)
                    : new SubmissionModel
                    {
                        Student = PersonModel.From(m.User),
                        Status = AssignmentModel.StatusOf(assignment.DueAt, null, now)
                    }).ToList();
            }

            return detail;
        }

        public static bool CanSubmit(Assignment assignment, Submission submission, GroupAccess access, DateTime utcNow)
        {
            return access.IsStudent
                   && access.CanWrite
                   && submission?.Score == null
                   && (assignment.DueAt == null || assignment.AllowLate || utcNow <= assignment.DueAt);
        }

        private static SubmissionModel ToModel(Submission submission, DateTime? dueAt, DateTime utcNow)
        {
            return new SubmissionModel
            {
                Id = submission.Id,
                Student = PersonModel.From(submission.Student),
                Body = submission.Body,
                SubmittedAt = submission.SubmittedAt,
                Status = AssignmentModel.StatusOf(dueAt, submission, utcNow),
                Score = submission.Score,
                Feedback = submission.Feedback,
                GradedAt = submission.GradedAt,
                GradedBy = PersonModel.From(submission.GradedBy),
                Attachments = AttachmentModel.From(submission.Attachments)
            };
        }

        public async Task<Submission> GetSubmissionAsync(long assignmentId, string studentId)
        {
            return await _context.Submissions
                .Include(s => s.Student)
                .Include(s => s.GradedBy)
                .Include(s => s.Attachments)
                .AsSplitQuery()
                .FirstOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == studentId);
        }

        public async Task<Submission> SubmitAsync(Assignment assignment, string studentId, string body, List<Attachment> files)
        {
            var submission = await GetSubmissionAsync(assignment.Id, studentId);
            if (submission == null)
            {
                submission = new Submission
                {
                    AssignmentId = assignment.Id,
                    StudentId = studentId,
                    Attachments = new List<Attachment>()
                };
                _context.Submissions.Add(submission);
            }

            submission.Body = body?.Trim();
            submission.SubmittedAt = DateTime.UtcNow;
            submission.GradedAt = null;
            submission.GradedById = null;

            foreach (var file in files)
            {
                submission.Attachments.Add(file);
            }

            await _context.SaveChangesAsync();
            return submission;
        }

        public async Task<Submission> GradeAsync(Assignment assignment, string studentId, GradeForm form, string graderId)
        {
            var submission = await GetSubmissionAsync(assignment.Id, studentId);
            if (submission == null)
            {
                submission = new Submission { AssignmentId = assignment.Id, StudentId = studentId };
                _context.Submissions.Add(submission);
            }

            submission.Feedback = form.Feedback?.Trim();
            submission.Score = form.Return ? null : form.Score;

            if (form.Return)
            {
                submission.SubmittedAt = null;
            }

            var graded = form.Return || form.Score.HasValue;
            submission.GradedAt = graded ? DateTime.UtcNow : null;
            submission.GradedById = graded || !string.IsNullOrEmpty(submission.Feedback) ? graderId : null;

            await _context.SaveChangesAsync();
            return submission;
        }

        public async Task<GradebookModel> GetGradebookAsync(long groupId, string onlyStudentId = null)
        {
            var now = DateTime.UtcNow;
            var assignments = await _context.Assignments.AsNoTracking()
                .Where(a => a.GroupId == groupId)
                .OrderBy(a => a.DueAt ?? a.CreatedAt)
                .ToListAsync();

            var students = await _context.GroupMembers.AsNoTracking()
                .Include(m => m.User)
                .Where(m => m.GroupId == groupId && m.State && !m.Banned && m.MemberType == MemberType.Publisher
                            && (onlyStudentId == null || m.UserId == onlyStudentId))
                .OrderBy(m => m.User.Lastname).ThenBy(m => m.User.Name)
                .ToListAsync();

            var ids = assignments.Select(a => a.Id).ToList();
            var submissions = (await _context.Submissions.AsNoTracking()
                .Where(s => ids.Contains(s.AssignmentId) && (onlyStudentId == null || s.StudentId == onlyStudentId))
                .ToListAsync()).ToDictionary(s => (s.AssignmentId, s.StudentId));

            var book = new GradebookModel
            {
                Assignments = assignments.Select(a => new AssignmentModel
                {
                    Id = a.Id,
                    GroupId = a.GroupId,
                    Title = a.Name,
                    DueAt = a.DueAt,
                    MaxScore = a.MaxScore
                }).ToList()
            };

            foreach (var member in students)
            {
                var row = new GradebookRow { Student = PersonModel.From(member.User) };
                var percents = new List<double>();

                foreach (var assignment in assignments)
                {
                    submissions.TryGetValue((assignment.Id, member.UserId), out var submission);
                    row.Cells[assignment.Id] = new GradebookCell
                    {
                        Status = AssignmentModel.StatusOf(assignment.DueAt, submission, now),
                        Score = submission?.Score
                    };

                    if (submission?.Score != null && assignment.MaxScore > 0)
                    {
                        percents.Add(submission.Score.Value / assignment.MaxScore * 100);
                    }
                }

                row.Average = percents.Count == 0 ? null : Math.Round(percents.Average(), 1);
                book.Rows.Add(row);
            }

            return book;
        }

        public async Task<List<Assignment>> GetDueSoonAsync(DateTime from, DateTime until)
        {
            return await _context.Assignments
                .Include(a => a.Group).ThenInclude(g => g.Owner)
                .Where(a => a.ReminderSentAt == null && a.DueAt != null && a.DueAt > from && a.DueAt <= until
                            && !a.Group.Archived && !a.Group.Deleted)
                .ToListAsync();
        }

        public async Task<List<string>> GetStudentsWithoutWorkAsync(Assignment assignment)
        {
            return await _context.GroupMembers
                .Where(m => m.GroupId == assignment.GroupId && m.State && !m.Banned && m.MemberType == MemberType.Publisher
                            && !_context.Submissions.Any(s => s.AssignmentId == assignment.Id && s.StudentId == m.UserId
                                                              && (s.SubmittedAt != null || s.Score != null)))
                .Select(m => m.UserId)
                .ToListAsync();
        }

        public async Task MarkReminderSentAsync(Assignment assignment)
        {
            assignment.ReminderSentAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }
}
