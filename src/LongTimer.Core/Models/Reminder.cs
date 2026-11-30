using System;

namespace LongTimer
{
    /// <summary>
    /// Represents a standalone alarm or recurring reminder (Once, Daily, Weekdays, Weekly, or Interval).
    /// </summary>
    public class Reminder
    {
        public string Id = Guid.NewGuid().ToString();
        public string Name = "Reminder";
        public string Kind = "Daily";
        public bool Enabled = true;
        public int Hour = 9;
        public int Minute = 0;
        public int Weekday = 1;
        public int IntervalMinutes = 60;
        public bool FixedSchedule = true;
        public DateTime NextUtc;

        /// <summary>Computes the next UTC delivery instant after <paramref name="delivered"/>, honoring fixed-grid intervals.</summary>
        public DateTime NextDelivery(DateTime delivered)
        {
            if (Kind != "Interval" || !FixedSchedule || NextUtc == DateTime.MinValue)
                return NextAfter(delivered);
            long step = TimeSpan.FromMinutes(Math.Max(1, IntervalMinutes)).Ticks;
            if (NextUtc > delivered)
                return NextUtc;
            return NextUtc.AddTicks(((delivered - NextUtc).Ticks / step + 1) * step);
        }

        /// <summary>Computes the next scheduled UTC occurrence strictly after <paramref name="utc"/> in local time.</summary>
        public DateTime NextAfter(DateTime utc)
        {
            return NextAfter(utc, TimeZoneInfo.Local);
        }

        /// <summary>Computes the next scheduled UTC occurrence strictly after <paramref name="utc"/> in <paramref name="zone"/>.</summary>
        public DateTime NextAfter(DateTime utc, TimeZoneInfo zone)
        {
            if (zone == null)
                throw new ArgumentNullException(nameof(zone));
            if (Kind == "Once")
                return DateTime.MaxValue;
            if (Kind == "Interval")
                return utc.AddMinutes(Math.Max(1, IntervalMinutes));

            DateTime local = TimeZoneInfo.ConvertTimeFromUtc(utc, zone);
            for (int i = 0; i < 15; i++)
            {
                DateTime day = local.Date.AddDays(i);
                if (Kind == "Weekly" && (int)day.DayOfWeek != Weekday)
                    continue;
                if (Kind == "Weekdays" && (day.DayOfWeek == DayOfWeek.Saturday || day.DayOfWeek == DayOfWeek.Sunday))
                    continue;

                DateTime candidate = DateTime.SpecifyKind(day.AddHours(Hour).AddMinutes(Minute), DateTimeKind.Unspecified);
                // Spring-forward gaps move to the first valid local minute; fall-back uses standard offset once.
                while (zone.IsInvalidTime(candidate))
                    candidate = candidate.AddMinutes(1);
                DateTime result = TimeZoneInfo.ConvertTimeToUtc(candidate, zone);
                if (result > utc)
                    return result;
            }
            throw new ArgumentException("Unable to find the next reminder time.");
        }
    }
}
