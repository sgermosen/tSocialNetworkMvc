namespace Tetas.Web.Services
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;
    using Tetas.Domain.Entities;
    using Tetas.Domain.Helpers;
    using Tetas.Repositories.Contracts;
    using Tetas.Web.Helpers;

    public class ClassService
    {
        private const int NewsSize = 8;

        private readonly IGroup _groups;
        private readonly IPost _posts;
        private readonly IAssignment _assignments;
        private readonly QuizService _quizzes;
        private readonly INotificationService _notifications;

        public ClassService(IGroup groups, IPost posts, IAssignment assignments, QuizService quizzes,
            INotificationService notifications)
        {
            _groups = groups;
            _posts = posts;
            _assignments = assignments;
            _quizzes = quizzes;
            _notifications = notifications;
        }

        public async Task<TodayModel> GetTodayAsync(string userId)
        {
            var groups = await _groups.GetMyGroupsAsync(userId);

            return new TodayModel
            {
                Groups = groups.Where(g => !g.Archived).ToList(),
                Waiting = await _groups.GetWaitingAsync(userId),
                Pending = await _assignments.GetPendingAsync(userId),
                ToGrade = await _assignments.GetToGradeAsync(userId),
                Quizzes = await _quizzes.GetOpenAsync(userId),
                News = await _posts.GetNewsAsync(userId, NewsSize)
            };
        }

        public async Task<GroupAccess> GetAccessAsync(long groupId, string userId)
        {
            return await _groups.GetAccessAsync(groupId, userId);
        }

        public async Task<Result<GroupDetailModel>> GetDetailAsync(long groupId, string userId)
        {
            var access = await _groups.GetAccessAsync(groupId, userId);
            return access.IsMember
                ? await _groups.GetDetailAsync(access)
                : Result<GroupDetailModel>.NotFound();
        }

        public async Task<Result<Group>> CreateAsync(GroupForm form, string userId)
        {
            return await _groups.CreateGroupAsync(form, userId);
        }

        public async Task<Result> UpdateAsync(long groupId, GroupForm form, string userId)
        {
            var access = await _groups.GetAccessAsync(groupId, userId);
            if (!access.IsMember)
            {
                return Result.NotFound();
            }

            if (!access.CanManage)
            {
                return Result.Forbidden();
            }

            await _groups.UpdateGroupAsync(access.Group, form);
            return Result.Ok();
        }

        public async Task<Result> SetArchivedAsync(long groupId, bool archived, string userId)
        {
            var access = await _groups.GetAccessAsync(groupId, userId);
            if (!access.IsMember)
            {
                return Result.NotFound();
            }

            if (!access.IsOwner)
            {
                return Result.Forbidden("Solo quien creó la clase puede archivarla.");
            }

            await _groups.SetArchivedAsync(access.Group, archived);
            return Result.Ok();
        }

        public async Task<Result<string>> RegenerateCodeAsync(long groupId, string userId)
        {
            var access = await _groups.GetAccessAsync(groupId, userId);
            if (!access.IsMember)
            {
                return Result<string>.NotFound();
            }

            return access.CanManage
                ? await _groups.RegenerateCodeAsync(access.Group)
                : Result<string>.Forbidden();
        }

        public async Task<JoinResult> JoinAsync(string code, ApplicationUser user)
        {
            var result = await _groups.JoinAsync(code, user.Id);

            if (result.Status == JoinStatus.Pending)
            {
                await _notifications.NotifyAsync(await _groups.GetStaffIdsAsync(result.GroupId), new Notification
                {
                    Kind = NotificationKind.JoinRequest,
                    ActorId = user.Id,
                    Message = $"{user.DisplayName} quiere entrar a {result.GroupName}",
                    Url = $"/clases/{result.GroupId}/personas",
                    GroupId = result.GroupId
                });
            }

            return result;
        }

        public static string Describe(JoinResult result)
        {
            return result.Status switch
            {
                JoinStatus.Joined => $"Ya estás en {result.GroupName}.",
                JoinStatus.AlreadyMember => $"Ya eras parte de {result.GroupName}.",
                JoinStatus.Pending => $"Tu solicitud para entrar a {result.GroupName} está en revisión. Te avisamos cuando te acepten.",
                JoinStatus.Closed => $"{result.GroupName} no está recibiendo personas ahora mismo. Habla con tu docente.",
                JoinStatus.Banned => "No puedes entrar a esta clase. Habla con tu docente.",
                _ => "No encontramos ninguna clase con ese código. Revísalo y prueba otra vez."
            };
        }

        public static JoinAnswer ToAnswer(JoinResult result)
        {
            return new JoinAnswer
            {
                Status = result.Status,
                GroupId = result.GroupId,
                GroupName = result.GroupName,
                Message = Describe(result)
            };
        }

        public async Task<Result> LeaveAsync(long groupId, string userId)
        {
            var access = await _groups.GetAccessAsync(groupId, userId);
            if (!access.Exists || access.Member == null || access.Member.Banned)
            {
                return Result.NotFound();
            }

            if (access.IsOwner)
            {
                return Result.Invalid("Creaste esta clase, así que no puedes salirte. Si ya terminó, archívala.");
            }

            await _groups.LeaveAsync(access.Member);
            return Result.Ok();
        }

        public async Task<Result> SetMutedAsync(long groupId, bool muted, string userId)
        {
            var access = await _groups.GetAccessAsync(groupId, userId);
            if (!access.IsMember)
            {
                return Result.NotFound();
            }

            await _groups.SetMutedAsync(access.Member, muted);
            return Result.Ok();
        }

        public async Task<Result<List<MemberModel>>> GetMembersAsync(long groupId, string userId)
        {
            var access = await _groups.GetAccessAsync(groupId, userId);
            return access.IsMember
                ? await _groups.GetMembersAsync(access)
                : Result<List<MemberModel>>.NotFound();
        }

        private async Task<(Result Error, GroupAccess Access, GroupMember Member)> FindMemberAsync(long groupId, long memberId, string userId)
        {
            var access = await _groups.GetAccessAsync(groupId, userId);
            if (!access.IsMember)
            {
                return (Result.NotFound(), access, null);
            }

            if (!access.CanManage)
            {
                return (Result.Forbidden(), access, null);
            }

            var member = await _groups.GetMemberAsync(groupId, memberId);
            if (member == null)
            {
                return (Result.NotFound(), access, null);
            }

            if (member.UserId == access.Group.OwnerId || member.UserId == userId)
            {
                return (Result.Forbidden("No puedes cambiar a esta persona."), access, null);
            }

            if (member.MemberType.IsStaff() && !access.IsOwner)
            {
                return (Result.Forbidden("Solo quien creó la clase puede cambiar a otro docente o asistente."), access, null);
            }

            return (null, access, member);
        }

        public async Task<Result> ApproveAsync(long groupId, long memberId, string userId)
        {
            var (error, access, member) = await FindMemberAsync(groupId, memberId, userId);
            if (error != null)
            {
                return error;
            }

            if (member.State || member.Banned)
            {
                return Result.Ok();
            }

            await _groups.ApproveAsync(member);
            await _notifications.NotifyAsync(new[] { member.UserId }, new Notification
            {
                Kind = NotificationKind.JoinApproved,
                ActorId = userId,
                Message = $"Te aceptaron en {access.Group.Name}",
                Url = $"/clases/{groupId}",
                GroupId = groupId
            });
            return Result.Ok();
        }

        public async Task<Result> RemoveAsync(long groupId, long memberId, string userId)
        {
            var (error, _, member) = await FindMemberAsync(groupId, memberId, userId);
            if (error != null)
            {
                return error;
            }

            await _groups.RemoveAsync(member);
            await _notifications.ClassChangedAsync(groupId, member.UserId, false);
            return Result.Ok();
        }

        public async Task<Result> SetBanAsync(long groupId, long memberId, bool banned, string userId)
        {
            var (error, _, member) = await FindMemberAsync(groupId, memberId, userId);
            if (error != null)
            {
                return error;
            }

            await _groups.SetBanAsync(member, banned);
            if (banned)
            {
                await _notifications.ClassChangedAsync(groupId, member.UserId, false);
            }

            return Result.Ok();
        }

        public async Task<Result> SetRoleAsync(long groupId, long memberId, MemberType role, string userId)
        {
            var (error, access, member) = await FindMemberAsync(groupId, memberId, userId);
            if (error != null)
            {
                return error;
            }

            if (!System.Enum.IsDefined(role))
            {
                return Result.Invalid("Elige un rol de la lista.");
            }

            if (role.IsStaff() && !access.IsOwner)
            {
                return Result.Forbidden("Solo quien creó la clase puede nombrar docentes o asistentes.");
            }

            await _groups.SetRoleAsync(member, role);
            await _notifications.ClassChangedAsync(groupId, member.UserId, true);
            return Result.Ok();
        }

        public async Task<Result<GradebookModel>> GetGradebookAsync(long groupId, string userId)
        {
            var access = await _groups.GetAccessAsync(groupId, userId);
            if (!access.IsMember)
            {
                return Result<GradebookModel>.NotFound();
            }

            return await _assignments.GetGradebookAsync(groupId, access.IsStaff ? null : userId);
        }
    }
}
