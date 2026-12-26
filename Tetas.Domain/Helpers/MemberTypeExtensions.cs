namespace Tetas.Domain.Helpers
{
    using Entities;

    public static class MemberTypeExtensions
    {
        public static bool IsStaff(this MemberType type)
        {
            return type == MemberType.Admin || type == MemberType.Moderator;
        }

        public static bool IsActive(this GroupMember member)
        {
            return member != null && member.State && !member.Banned;
        }
    }
}
