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
    using System.Security.Cryptography;
    using System.Threading.Tasks;
    using Tetas.Common.ViewModels;

    public class GroupRepository : Repository<Group>, IGroup
    {
        private const string CodeAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
        private const int CodeLength = 6;

        private readonly ApplicationDbContext _context;
        private readonly IPsSelectList _selectList;

        public GroupRepository(ApplicationDbContext context, IPsSelectList selectList) : base(context)//, IUserHelper userHelper) : base(context)
        {
            _context = context;
            _selectList = selectList;
        }

        public async Task<GroupAccess> GetAccessAsync(long groupId, string userId)
        {
            return new GroupAccess
            {
                Group = await _context.Groups
                    .Include(g => g.Owner)
                    .Include(g => g.Type)
                    .FirstOrDefaultAsync(g => g.Id == groupId),
                Member = await _context.GroupMembers
                    .FirstOrDefaultAsync(m => m.GroupId == groupId && m.UserId == userId)
            };
        }

        public async Task<List<GroupCardModel>> GetMyGroupsAsync(string userId)
        {
            var cards = await SelectCards(_context.GroupMembers
                .Where(m => m.UserId == userId && m.State && !m.Banned && !m.Group.Deleted), userId)
                .ToListAsync();

            return cards.OrderBy(c => c.Archived).ThenBy(c => c.Name).ThenBy(c => c.Section).ToList();
        }

        public async Task<List<GroupCardModel>> GetSharedGroupsAsync(string userId, string otherUserId)
        {
            var cards = await SelectCards(_context.GroupMembers
                .Where(m => m.UserId == userId && m.State && !m.Banned && !m.Group.Deleted && !m.Group.Archived
                            && m.Group.GroupMembers.Any(o => o.UserId == otherUserId && o.State && !o.Banned)), userId)
                .ToListAsync();

            return cards.OrderBy(c => c.Name).ToList();
        }

        private static IQueryable<GroupCardModel> SelectCards(IQueryable<GroupMember> members, string userId)
        {
            return members.AsNoTracking().Select(m => new GroupCardModel
            {
                Id = m.GroupId,
                Name = m.Group.Name,
                Section = m.Group.Section,
                Color = m.Group.Color,
                Archived = m.Group.Archived,
                Role = m.MemberType,
                Owner = new PersonModel
                {
                    Id = m.Group.Owner.Id,
                    FirstName = m.Group.Owner.Name,
                    LastName = m.Group.Owner.Lastname,
                    PictureUrl = m.Group.Owner.PictureUrl
                },
                StudentCount = m.Group.GroupMembers
                    .Count(x => x.State && !x.Banned && x.MemberType == MemberType.Publisher),
                UnreadCount = m.Group.Posts
                    .Count(p => p.OwnerId != userId && p.Date >= m.ApplicationDate && !p.Reads.Any(r => r.UserId == userId)),
                RequestCount = !m.Group.Archived && (m.MemberType == MemberType.Admin || m.MemberType == MemberType.Moderator)
                    ? m.Group.GroupMembers.Count(x => !x.State && !x.Banned)
                    : 0,
                PendingCount = m.Group.Archived
                    ? 0
                    : m.MemberType == MemberType.Admin || m.MemberType == MemberType.Moderator
                        ? m.Group.Assignments.SelectMany(a => a.Submissions).Count(s => s.SubmittedAt != null && s.Score == null)
                        : m.MemberType == MemberType.Publisher
                            ? m.Group.Assignments.Count(a => !a.Submissions.Any(s => s.StudentId == userId && (s.SubmittedAt != null || s.Score != null)))
                            : 0
            });
        }

        public async Task<GroupDetailModel> GetDetailAsync(GroupAccess access)
        {
            var group = access.Group;
            var card = (await SelectCards(_context.GroupMembers
                .Where(m => m.Id == access.Member.Id), access.Member.UserId).ToListAsync()).First();

            return new GroupDetailModel
            {
                Id = group.Id,
                Name = group.Name,
                Section = group.Section,
                Color = group.Color,
                Description = group.Description,
                Type = group.Type?.Name,
                Archived = group.Archived,
                Role = card.Role,
                Owner = card.Owner,
                StudentCount = card.StudentCount,
                PendingCount = card.PendingCount,
                UnreadCount = card.UnreadCount,
                RequestCount = card.RequestCount,
                Code = access.IsStaff ? group.Code : null,
                InviteUrl = access.IsStaff ? group.Link : null,
                CodeEnabled = group.CodeEnabled,
                RequireApproval = group.RequireApproval,
                StudentsCanPost = group.StudentsCanPost,
                StudentsCanMessage = group.StudentsCanMessage,
                Muted = access.Member.Muted,
                IsOwner = access.IsOwner,
                IsStudent = access.IsStudent,
                CanPost = access.CanPost,
                CanWrite = access.CanWrite,
                CanManage = access.CanManage
            };
        }

        public async Task<Group> CreateGroupAsync(GroupForm form, string ownerId)
        {
            var code = await NewCodeAsync();
            var group = new Group
            {
                OwnerId = ownerId,
                CreationDate = DateTime.UtcNow,
                Code = code,
                Link = LinkFor(code),
                CodeEnabled = true,
                StudentsCanPost = form.StudentsCanPost,
                StudentsCanMessage = form.StudentsCanMessage,
                RequireApproval = form.RequireApproval,
                Name = form.Name.Trim(),
                Section = form.Section?.Trim(),
                Description = form.Description?.Trim(),
                Color = form.Color,
                Type = await _selectList.GetGroupTypeAsync(form.TypeId),
                GroupMembers = new List<GroupMember>
                {
                    new GroupMember
                    {
                        Name = "Docente",
                        UserId = ownerId,
                        ApplicationDate = DateTime.UtcNow,
                        State = true,
                        MemberType = MemberType.Admin
                    }
                }
            };

            return await AddAsync(group);
        }

        public async Task UpdateGroupAsync(Group group, GroupForm form)
        {
            group.Name = form.Name.Trim();
            group.Section = form.Section?.Trim();
            group.Description = form.Description?.Trim();
            group.Color = form.Color;
            group.RequireApproval = form.RequireApproval;
            group.CodeEnabled = form.CodeEnabled;
            group.StudentsCanPost = form.StudentsCanPost;
            group.StudentsCanMessage = form.StudentsCanMessage;
            group.Type = await _selectList.GetGroupTypeAsync(form.TypeId);

            await _context.SaveChangesAsync();
        }

        public async Task SetArchivedAsync(Group group, bool archived)
        {
            group.Archived = archived;
            await _context.SaveChangesAsync();
        }

        public async Task<string> RegenerateCodeAsync(Group group)
        {
            group.Code = await NewCodeAsync();
            group.Link = LinkFor(group.Code);
            group.CodeEnabled = true;
            await _context.SaveChangesAsync();
            return group.Code;
        }

        public async Task<GroupPreviewModel> GetPreviewAsync(string code, string userId)
        {
            code = NormalizeCode(code);

            var preview = await _context.Groups.AsNoTracking()
                .Where(g => g.Code == code && g.CodeEnabled && !g.Archived)
                .Select(g => new GroupPreviewModel
                {
                    Id = g.Id,
                    Name = g.Name,
                    Section = g.Section,
                    Color = g.Color,
                    Code = g.Code,
                    RequireApproval = g.RequireApproval,
                    Owner = new PersonModel
                    {
                        Id = g.Owner.Id,
                        FirstName = g.Owner.Name,
                        LastName = g.Owner.Lastname,
                        PictureUrl = g.Owner.PictureUrl
                    },
                    StudentCount = g.GroupMembers
                        .Count(x => x.State && !x.Banned && x.MemberType == MemberType.Publisher)
                }).FirstOrDefaultAsync();

            if (preview != null && !string.IsNullOrEmpty(userId))
            {
                var member = await _context.GroupMembers.AsNoTracking()
                    .FirstOrDefaultAsync(m => m.GroupId == preview.Id && m.UserId == userId);
                preview.IsMember = member.IsActive();
                preview.IsPending = member != null && !member.State && !member.Banned;
            }

            return preview;
        }

        public async Task<List<GroupPreviewModel>> GetWaitingAsync(string userId)
        {
            return await _context.GroupMembers.AsNoTracking()
                .Where(m => m.UserId == userId && !m.State && !m.Banned && !m.Group.Deleted && !m.Group.Archived)
                .OrderBy(m => m.ApplicationDate)
                .Select(m => new GroupPreviewModel
                {
                    Id = m.GroupId,
                    Name = m.Group.Name,
                    Section = m.Group.Section,
                    Color = m.Group.Color,
                    IsPending = true,
                    Owner = new PersonModel
                    {
                        Id = m.Group.Owner.Id,
                        FirstName = m.Group.Owner.Name,
                        LastName = m.Group.Owner.Lastname
                    }
                }).ToListAsync();
        }

        public async Task<JoinResult> JoinAsync(string code, string userId)
        {
            code = NormalizeCode(code);
            var group = await _context.Groups.FirstOrDefaultAsync(g => g.Code == code);
            if (group == null)
            {
                return new JoinResult { Status = JoinStatus.NotFound };
            }

            var result = new JoinResult { GroupId = group.Id, GroupName = group.Name };
            var member = await _context.GroupMembers
                .FirstOrDefaultAsync(m => m.GroupId == group.Id && m.UserId == userId);

            if (member != null && member.Banned)
            {
                result.Status = JoinStatus.Banned;
                return result;
            }

            if (member != null)
            {
                result.Status = member.State ? JoinStatus.AlreadyMember : JoinStatus.Pending;
                return result;
            }

            if (group.Archived || !group.CodeEnabled)
            {
                result.Status = JoinStatus.Closed;
                return result;
            }

            _context.GroupMembers.Add(new GroupMember
            {
                Name = "Entró con el código",
                GroupId = group.Id,
                UserId = userId,
                ApplicationDate = DateTime.UtcNow,
                Applied = true,
                State = !group.RequireApproval,
                MemberType = MemberType.Publisher
            });
            await _context.SaveChangesAsync();

            result.Status = group.RequireApproval ? JoinStatus.Pending : JoinStatus.Joined;
            return result;
        }

        public async Task LeaveAsync(GroupMember member)
        {
            _context.GroupMembers.Remove(member);
            await _context.SaveChangesAsync();
        }

        public async Task SetMutedAsync(GroupMember member, bool muted)
        {
            member.Muted = muted;
            await _context.SaveChangesAsync();
        }

        public async Task<List<MemberModel>> GetMembersAsync(GroupAccess access)
        {
            var me = access.Member.UserId;
            var members = await _context.GroupMembers.AsNoTracking()
                .Include(m => m.User)
                .Where(m => m.GroupId == access.Group.Id)
                .ToListAsync();

            var blocked = await _context.UserBlocks.AsNoTracking()
                .Where(b => b.BlockerId == me || b.BlockedId == me)
                .Select(b => b.BlockerId == me ? b.BlockedId : b.BlockerId)
                .ToListAsync();

            return members
                .Where(m => access.IsStaff || m.IsActive())
                .Select(m => new MemberModel
                {
                    Id = m.Id,
                    Person = PersonModel.From(m.User),
                    Role = m.MemberType,
                    IsOwner = m.UserId == access.Group.OwnerId,
                    Pending = !m.State && !m.Banned,
                    Banned = m.Banned,
                    Since = m.ApplicationDate,
                    IsMe = m.UserId == me,
                    CanMessage = m.IsActive() && m.UserId != me && !m.User.Closed && !blocked.Contains(m.UserId)
                                 && !access.Group.Archived
                                 && (access.IsStaff || m.MemberType.IsStaff() || access.Group.StudentsCanMessage)
                })
                .OrderByDescending(m => m.IsOwner)
                .ThenByDescending(m => m.Role.IsStaff())
                .ThenBy(m => m.Person.LastName)
                .ThenBy(m => m.Person.FirstName)
                .ToList();
        }

        public async Task<GroupMember> GetMemberAsync(long groupId, long memberId)
        {
            return await _context.GroupMembers
                .Include(m => m.User)
                .FirstOrDefaultAsync(m => m.Id == memberId && m.GroupId == groupId);
        }

        public async Task ApproveAsync(GroupMember member)
        {
            member.State = true;
            member.ApplicationDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        public async Task RemoveAsync(GroupMember member)
        {
            _context.GroupMembers.Remove(member);
            await _context.SaveChangesAsync();
        }

        public async Task SetBanAsync(GroupMember member, bool banned)
        {
            member.Banned = banned;
            await _context.SaveChangesAsync();
        }

        public async Task SetRoleAsync(GroupMember member, MemberType role)
        {
            member.MemberType = role;
            await _context.SaveChangesAsync();
        }

        public async Task<List<string>> GetMemberIdsAsync(long groupId, string exceptUserId = null)
        {
            return await _context.GroupMembers
                .Where(m => m.GroupId == groupId && m.State && !m.Banned && m.UserId != exceptUserId)
                .Select(m => m.UserId)
                .ToListAsync();
        }

        public async Task<List<string>> GetStaffIdsAsync(long groupId)
        {
            return await _context.GroupMembers
                .Where(m => m.GroupId == groupId && m.State && !m.Banned
                            && (m.MemberType == MemberType.Admin || m.MemberType == MemberType.Moderator))
                .Select(m => m.UserId)
                .ToListAsync();
        }

        public async Task<List<string>> GetStudentIdsAsync(long groupId)
        {
            return await _context.GroupMembers
                .Where(m => m.GroupId == groupId && m.State && !m.Banned && m.MemberType == MemberType.Publisher)
                .Select(m => m.UserId)
                .ToListAsync();
        }

        public async Task<List<string>> GetMutedIdsAsync(long groupId)
        {
            return await _context.GroupMembers
                .Where(m => m.GroupId == groupId && m.Muted)
                .Select(m => m.UserId)
                .ToListAsync();
        }

        public static string NormalizeCode(string code)
        {
            return new string((code ?? string.Empty).ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
        }

        private static string LinkFor(string code)
        {
            return $"/unirse/{code}";
        }

        private async Task<string> NewCodeAsync()
        {
            string code;
            do
            {
                code = RandomNumberGenerator.GetString(CodeAlphabet, CodeLength);
            }
            while (await _context.Groups.IgnoreQueryFilters().AnyAsync(g => g.Code == code));

            return code;
        }
    }

}
