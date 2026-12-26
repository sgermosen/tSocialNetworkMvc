namespace Tetas.Web.Helpers
{
    using System;

    public interface IUserClock
    {
        string ZoneId { get; }

        DateTime Now { get; }

        DateTime ToLocal(DateTime utc);

        DateTime? ToUtc(DateTime? local);

        string Ago(DateTime utc);

        string When(DateTime utc);

        string Opening(DateTime utc);

        string Day(DateTime utc);

        string Time(DateTime utc);

        string Input(DateTime? utc);

        string Iso(DateTime utc);
    }
}
