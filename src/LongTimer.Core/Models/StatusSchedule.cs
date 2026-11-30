using System;
using System.Collections.Generic;

namespace LongTimer
{
    public enum StatusCadence
    {
        EveryNDays,
        Weekly,
        Monthly
    }

    /// <summary>
    /// Defines a recurring local-time status update rule (every N days, weekly, or monthly)
    /// with DST-safe occurrence calculation and short-month clamping.
    /// </summary>
    public class StatusSchedule
    {
        public StatusCadence Cadence;
        public int IntervalDays = 1;
        public int Weekday = 1;
        public int MonthDay = 1;
        public int MinuteOfDay = 9 * 60;
        public DateTime AnchorDate = DateTime.Today;
        public DateTime LastDeliveredUtc;

        public bool IsValid()
        {
            return Enum.IsDefined(typeof(StatusCadence), Cadence) && IntervalDays >= 1 && IntervalDays <= 365 &&
                Weekday >= 0 && Weekday <= 6 && MonthDay >= 1 && MonthDay <= 31 && MinuteOfDay >= 0 && MinuteOfDay < 1440 &&
                AnchorDate.Year >= 1900 && AnchorDate.Year < 9999;
        }

        public StatusSchedule Copy() => (StatusSchedule)MemberwiseClone();

        public string Description
        {
            get
            {
                string frequency;
                if (Cadence == StatusCadence.Weekly)
                    frequency = "Weekly · " + (DayOfWeek)Weekday;
                else if (Cadence == StatusCadence.Monthly)
                    frequency = "Monthly · day " + MonthDay;
                else
                    frequency = IntervalDays == 1 ? "Daily" : "Every " + IntervalDays + " days";
                return frequency + " at " + (MinuteOfDay / 60).ToString("00") + ":" + (MinuteOfDay % 60).ToString("00");
            }
        }

        /// <summary>Computes the next UTC delivery instant strictly after <paramref name="after"/> in <paramref name="zone"/>.</summary>
        public DateTime NextAfter(DateTime after, TimeZoneInfo zone)
        {
            DateTime local = TimeZoneInfo.ConvertTimeFromUtc(after, zone);
            DateTime date = FirstDate(local.Date);
            while (date.Year < 9999)
            {
                DateTime candidate = DateTime.SpecifyKind(date.AddMinutes(MinuteOfDay), DateTimeKind.Unspecified);
                while (zone.IsInvalidTime(candidate))
                    candidate = candidate.AddMinutes(1);
                var utc = TimeZoneInfo.ConvertTimeToUtc(candidate, zone);
                if (utc > after)
                    return utc;
                if (date >= new DateTime(9998, 12, 31))
                    break;
                date = FirstDate(date.AddDays(1));
            }
            return DateTime.MaxValue;
        }

        DateTime FirstDate(DateTime date)
        {
            if (Cadence == StatusCadence.Weekly)
                return date.AddDays((Weekday - (int)date.DayOfWeek + 7) % 7);
            if (Cadence == StatusCadence.Monthly)
            {
                var first = new DateTime(date.Year, date.Month, 1);
                var target = MonthDate(first);
                return target >= date ? target : MonthDate(first.AddMonths(1));
            }
            DateTime anchor = AnchorDate.Date;
            int difference = (date - anchor).Days;
            if (difference <= 0)
                return anchor;
            return date.AddDays((IntervalDays - difference % IntervalDays) % IntervalDays);
        }

        DateTime MonthDate(DateTime first)
        {
            return first.AddDays(Math.Min(MonthDay, DateTime.DaysInMonth(first.Year, first.Month)) - 1);
        }

        public DateTime? DueAt(DateTime now, TimeZoneInfo zone)
        {
            if (LastDeliveredUtc == DateTime.MinValue)
                return null;
            DateTime next = NextAfter(LastDeliveredUtc, zone);
            return next <= now ? (DateTime?)next : null;
        }
    }

    public partial class Countdown
    {
        public List<StatusSchedule> StatusSchedules = new List<StatusSchedule>();
        public bool StatusOnWake;
        public bool StatusOnStartup;
        public bool StatusWhilePaused;
        public bool StatusChime = true;

        public bool CanReport(DateTime now)
        {
            return !Finished && (Running || (StatusWhilePaused && HasStarted)) && Remaining(now) > TimeSpan.Zero;
        }

        public string StatusMessage(DateTime now)
        {
            return Name + " · " + Format(Remaining(now)) + " left" + (Running ? "" : " · Paused");
        }

        /// <summary>Evaluates scheduled status updates at <paramref name="now"/> and coalesces overdue schedules.</summary>
        public bool TakeScheduledStatus(DateTime now, TimeZoneInfo zone)
        {
            bool scheduled = false;
            foreach (var schedule in StatusSchedules)
            {
                if (schedule.LastDeliveredUtc == DateTime.MinValue)
                {
                    schedule.LastDeliveredUtc = now;
                    continue;
                }
                if (!schedule.DueAt(now, zone).HasValue)
                    continue;
                schedule.LastDeliveredUtc = now;
                scheduled = true;
            }
            return scheduled && CanReport(now);
        }
    }
}
