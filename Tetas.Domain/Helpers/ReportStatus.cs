namespace Tetas.Domain.Helpers
{
    public enum ReportStatus
    {
        Pending,
        Dismissed,
        ContentRemoved,
        UserSuspended
    }

    public enum ReportTarget
    {
        Post,
        Comment,
        Message,
        User
    }
}
