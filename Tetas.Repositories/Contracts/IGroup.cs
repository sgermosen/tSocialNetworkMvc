namespace Tetas.Repositories.Contracts
{
    using Domain.Entities;
    using Domain.Helpers;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;

    public interface IGroup : IRepository<Group>
    {
        Task<GroupAccess> GetAccessAsync(long groupId, string userId);

        Task<List<GroupCardModel>> GetMyGroupsAsync(string userId);

        Task<GroupDetailModel> GetDetailAsync(GroupAccess access);

        Task<List<GroupCardModel>> GetSharedGroupsAsync(string userId, string otherUserId);

        Task<Group> CreateGroupAsync(GroupForm form, string ownerId);

        Task UpdateGroupAsync(Group group, GroupForm form);

        Task SetArchivedAsync(Group group, bool archived);

        Task<string> RegenerateCodeAsync(Group group);

        Task<GroupPreviewModel> GetPreviewAsync(string code, string userId);

        Task<List<GroupPreviewModel>> GetWaitingAsync(string userId);

        Task<JoinResult> JoinAsync(string code, string userId);

        Task LeaveAsync(GroupMember member);

        Task SetMutedAsync(GroupMember member, bool muted);

        Task<List<MemberModel>> GetMembersAsync(GroupAccess access);

        Task<GroupMember> GetMemberAsync(long groupId, long memberId);

        Task ApproveAsync(GroupMember member);

        Task RemoveAsync(GroupMember member);

        Task SetBanAsync(GroupMember member, bool banned);

        Task SetRoleAsync(GroupMember member, MemberType role);

        Task<List<string>> GetMemberIdsAsync(long groupId, string exceptUserId = null);

        Task<List<string>> GetStaffIdsAsync(long groupId);

        Task<List<string>> GetStudentIdsAsync(long groupId);

        Task<List<string>> GetMutedIdsAsync(long groupId);
    }

}
