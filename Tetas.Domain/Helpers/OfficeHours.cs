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
                    if (zone.IsInvalidTime(opening))
                    {
                        opening = opening.AddHours(1);
                    }

                    return TimeZoneInfo.ConvertTimeToUtc(opening, zone);
                }
            }

            return null;
        }

        public static bool WorksOn(int days, DayOfWeek day)
        {
            var index = day == DayOfWeek.Sunday ? 6 : (int)day - 1;
            return (days & (1 << index)) != 0;
        }
    }
}
