using System;

namespace LongTimer
{
    /// <summary>
    /// Defines a recurring local-time schedule for a countdown timer, supporting fixed durations,
    /// fixed local finish times (including overnight rollover), and DST-safe transitions.
    /// </summary>
    public class TimerRepeat
    {
        public const int AllDays = 127;
        public const int WorkDays = 62;
        public const int Weekend = 65;

        public int Days = AllDays;
        public int StartMinute = 9 * 60;
        public int FinishMinute = -1;
        public long DurationTicks = TimeSpan.TicksPerMinute * 25;
        public bool NotifyAtStart;

        public bool FinishesNextDay => FinishMinute >= 0 && FinishMinute <= StartMinute;

        public long PlannedDurationTicks
        {
            get
            {
                if (FinishMinute < 0)
                    return DurationTicks;
                int minutes = FinishMinute - StartMinute + (FinishesNextDay ? 1440 : 0);
                return TimeSpan.FromMinutes(minutes).Ticks;
            }
        }

        public bool IsValid()
        {
            return Days > 0 && Days <= AllDays && StartMinute >= 0 && StartMinute < 24 * 60 &&
                FinishMinute >= -1 && FinishMinute < 1440 && DurationTicks >= TimeSpan.TicksPerSecond &&
                DurationTicks <= Countdown.Maximum.Ticks;
        }

        /// <summary>Returns the next scheduled UTC start instant strictly after <paramref name="after"/>.</summary>
        public DateTime NextStart(DateTime after, TimeZoneInfo zone)
        {
            DateTime day = TimeZoneInfo.ConvertTimeFromUtc(after, zone).Date;
            for (int offset = 0; offset <= 7; offset++, day = day.AddDays(1))
            {
                if (!Includes(day.DayOfWeek))
                    continue;
                var start = StartOn(day, zone);
                if (start > after)
                    return start;
            }
            throw new InvalidOperationException("The timer needs at least one start day.");
        }

        /// <summary>Returns the most recent scheduled UTC start instant at or before <paramref name="now"/>.</summary>
        public DateTime LatestStart(DateTime now, TimeZoneInfo zone)
        {
            DateTime day = TimeZoneInfo.ConvertTimeFromUtc(now, zone).Date;
            for (int offset = 0; offset <= 7; offset++, day = day.AddDays(-1))
            {
                if (!Includes(day.DayOfWeek))
                    continue;
                var start = StartOn(day, zone);
                if (start <= now)
                    return start;
            }
            throw new InvalidOperationException("The timer needs at least one start day.");
        }

        bool Includes(DayOfWeek day) => (Days & (1 << (int)day)) != 0;

        DateTime StartOn(DateTime localDate, TimeZoneInfo zone) => LocalTimeOn(localDate, StartMinute, zone);

        /// <summary>Computes the UTC finish instant for a run starting at <paramref name="startUtc"/>.</summary>
        public DateTime FinishFor(DateTime startUtc, TimeZoneInfo zone)
        {
            if (FinishMinute < 0)
                return startUtc.AddTicks(DurationTicks);
            DateTime startDate = TimeZoneInfo.ConvertTimeFromUtc(startUtc, zone).Date;
            return LocalTimeOn(FinishesNextDay ? startDate.AddDays(1) : startDate, FinishMinute, zone);
        }

        static DateTime LocalTimeOn(DateTime localDate, int minute, TimeZoneInfo zone)
        {
            var local = DateTime.SpecifyKind(localDate.AddMinutes(minute), DateTimeKind.Unspecified);
            while (zone.IsInvalidTime(local))
                local = local.AddMinutes(1);
            return TimeZoneInfo.ConvertTimeToUtc(local, zone);
        }

        public string Description
        {
            get
            {
                string frequency = Days == AllDays ? "Every day" :
                    Days == WorkDays ? "Weekdays" :
                    Days == Weekend ? "Weekends" : "Selected days";
                if (FinishMinute < 0)
                    return frequency + " at " + Clock(StartMinute);
                return frequency + " " + Clock(StartMinute) + "–" + Clock(FinishMinute) + (FinishesNextDay ? " (next day)" : "");
            }
        }

        static string Clock(int minute) => (minute / 60).ToString("00") + ":" + (minute % 60).ToString("00");
    }

    public partial class Countdown
    {
        public TimerRepeat Repeat;
        public DateTime ScheduleCheckedUtc;
        public NotificationSound FinishSound;

        TimerRepeat cachedRepeat;
        TimeZoneInfo cachedZone;
        DateTime cachedScheduleCheck;
        DateTime cachedNextStart;

        public DateTime NextScheduledStart(TimeZoneInfo zone)
        {
            if (Repeat == null || ScheduleCheckedUtc == DateTime.MinValue)
                return DateTime.MinValue;
            if (cachedRepeat != Repeat || cachedScheduleCheck != ScheduleCheckedUtc || cachedZone != zone)
            {
                cachedNextStart = Repeat.NextStart(ScheduleCheckedUtc, zone);
                cachedRepeat = Repeat;
                cachedScheduleCheck = ScheduleCheckedUtc;
                cachedZone = zone;
            }
            return cachedNextStart;
        }

        /// <summary>Assigns or clears the timer's repeat schedule.</summary>
        public void SetRepeat(TimerRepeat rule, DateTime now)
        {
            if (rule != null && !rule.IsValid())
                throw new ArgumentException("Choose at least one day and a valid timer duration.");
            Repeat = rule;
            ScheduleCheckedUtc = now;
            if (rule != null && !HasStarted)
            {
                DurationTicks = rule.PlannedDurationTicks;
                LeftTicks = rule.PlannedDurationTicks;
                FreezeWhenPaused = rule.FinishMinute < 0;
            }
        }

        /// <summary>Advances the repeat schedule to <paramref name="now"/>, starting an active slot if due.</summary>
        public bool AdvanceSchedule(DateTime now, TimeZoneInfo zone, out bool started)
        {
            started = false;
            if (Repeat == null)
                return false;
            if (ScheduleCheckedUtc == DateTime.MinValue)
            {
                ScheduleCheckedUtc = now;
                return true;
            }
            if (NextScheduledStart(zone) > now)
                return false;

            DateTime start = Repeat.LatestStart(now, zone);
            ScheduleCheckedUtc = now;
            DateTime finish = Repeat.FinishFor(start, zone);
            if (start <= StartedUtc || finish <= now || (finish - start) < TimeSpan.FromSeconds(1))
                return true;

            BeginRun(start, (finish - start).Ticks);
            started = true;
            return true;
        }
    }
}
