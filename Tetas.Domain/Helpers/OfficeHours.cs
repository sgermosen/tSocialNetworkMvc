namespace Tetas.Domain.Helpers
{
    using Entities;
    using System;

    public static class OfficeHours
    {
        public const int WeekDays = 31;

        public static TimeZoneInfo FindZone(string id, string fallback = "America/Santo_Domingo")
        {
            if (!string.IsNullOrEmpty(id) && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone))
            {
                return zone;
            }

            return TimeZoneInfo.TryFindSystemTimeZoneById(fallback, out var other) ? other : TimeZoneInfo.Utc;
        }

        public static bool IsOpen(ApplicationUser user, DateTime utcNow)
        {
            if (user == null || !user.OfficeHoursEnabled)
            {
                return true;
            }

            var local = TimeZoneInfo.ConvertTimeFromUtc(utcNow, FindZone(user.TimeZoneId));
            var minutes = local.Hour * 60 + local.Minute;

            return WorksOn(user.OfficeDays, local.DayOfWeek)
                   && minutes >= user.OfficeFrom
                   && minutes < user.OfficeTo;
        }

        public static DateTime? NextOpening(ApplicationUser user, DateTime utcNow)
        {
            if (IsOpen(user, utcNow))
            {
                return null;
            }

            var zone = FindZone(user.TimeZoneId);
            var local = TimeZoneInfo.ConvertTimeFromUtc(utcNow, zone);

            for (var i = 0; i < 8; i++)
            {
                var opening = local.Date.AddDays(i).AddMinutes(user.OfficeFrom);
                if (opening > local && WorksOn(user.OfficeDays, opening.DayOfWeek))
                {
                    return ToUtc(opening, zone);
                }
            }

            return null;
        }

        public static (DateTime From, DateTime To)? LastBreak(ApplicationUser user, DateTime utcNow)
        {
            if (!user.OfficeHoursEnabled || !IsOpen(user, utcNow))
            {
                return null;
            }

            var zone = FindZone(user.TimeZoneId);
            var today = TimeZoneInfo.ConvertTimeFromUtc(utcNow, zone).Date;
            var previous = today.AddDays(-1);
            while (!WorksOn(user.OfficeDays, previous.DayOfWeek))
            {
                previous = previous.AddDays(-1);
            }

            return (ToUtc(previous.AddMinutes(user.OfficeTo), zone), ToUtc(today.AddMinutes(user.OfficeFrom), zone));
        }

        private static DateTime ToUtc(DateTime local, TimeZoneInfo zone)
        {
            return TimeZoneInfo.ConvertTimeToUtc(zone.IsInvalidTime(local) ? local.AddHours(1) : local, zone);
        }

        public static bool WorksOn(int days, DayOfWeek day)
        {
            var index = day == DayOfWeek.Sunday ? 6 : (int)day - 1;
            return (days & (1 << index)) != 0;
        }
    }
}
