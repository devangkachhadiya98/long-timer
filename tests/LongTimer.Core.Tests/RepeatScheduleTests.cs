using System;
using Xunit;

namespace LongTimer.Core.Tests
{
    public class RepeatScheduleTests
    {
        static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;
        static readonly DateTime Monday = new DateTime(2026, 11, 23, 8, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void DailyRepeat_AnchorsLateTickAndSkipsMissedRunsWithoutDrift()
        {
            var repeat = new TimerRepeat { StartMinute = 9 * 60, DurationTicks = TimeSpan.FromHours(2).Ticks, NotifyAtStart = true };
            var routine = Countdown.Create("Daily", TimeSpan.FromHours(2), Monday);
            routine.SetRepeat(repeat, Monday);

            DateTime first = Monday.AddHours(1);
            Assert.Equal("Scheduled", routine.Status);
            Assert.Equal(first, routine.NextScheduledStart(Utc));
            Assert.False(routine.AdvanceSchedule(first.AddSeconds(-1), Utc, out bool started));
            Assert.False(started);

            Assert.True(routine.AdvanceSchedule(first.AddMinutes(22), Utc, out started));
            Assert.True(started);
            Assert.Equal(first, routine.StartedUtc);
            Assert.Equal(first.AddHours(2), routine.DueUtc);

            Assert.True(routine.AdvanceSchedule(first.AddMinutes(23), Utc, out started) == false && !started);

            routine.Pause(first.AddMinutes(30));
            Assert.True(routine.AdvanceSchedule(first.AddDays(1), Utc, out started));
            Assert.True(started);
            Assert.True(routine.Running);
            Assert.Equal(first.AddDays(1).AddHours(2), routine.DueUtc);

            Assert.True(routine.CheckDue(first.AddDays(1).AddHours(2)));
            Assert.True(routine.AdvanceSchedule(first.AddDays(5).AddHours(4), Utc, out started));
            Assert.False(started);
            Assert.Equal(first.AddDays(6), routine.NextScheduledStart(Utc));
        }

        [Fact]
        public void WeekdayAndDisableRepeat_SkipWeekendsAndCancelFutureRuns()
        {
            var repeat = new TimerRepeat { StartMinute = 9 * 60, DurationTicks = TimeSpan.FromHours(2).Ticks };
            var routine = Countdown.Create("Workdays", TimeSpan.FromHours(2), Monday);
            DateTime first = Monday.AddHours(1);

            routine.SetRepeat(new TimerRepeat { Days = TimerRepeat.WorkDays, StartMinute = repeat.StartMinute }, first.AddDays(4).AddHours(1));
            Assert.Equal(first.AddDays(7), routine.NextScheduledStart(Utc));

            routine.SetRepeat(null, first.AddDays(4));
            Assert.False(routine.AdvanceSchedule(first.AddDays(8), Utc, out bool started));
            Assert.False(started);
        }

        [Fact]
        public void FixedFinishAndOvernightRollover_PreserveLocalFinishClock()
        {
            var workHours = new TimerRepeat { Days = TimerRepeat.WorkDays, StartMinute = 540, FinishMinute = 990 };
            var workTimer = Countdown.Create("Work", TimeSpan.FromTicks(workHours.PlannedDurationTicks), Monday);
            workTimer.SetRepeat(workHours, Monday);

            DateTime first = Monday.AddHours(1);
            Assert.True(workTimer.AdvanceSchedule(first.AddMinutes(4), Utc, out bool started));
            Assert.True(started);
            Assert.Equal(Monday.AddHours(8.5), workTimer.DueUtc);

            var originalFinish = workTimer.DueUtc;
            workTimer.Pause(first.AddHours(1));
            workTimer.Start(first.AddHours(2));
            Assert.Equal(originalFinish, workTimer.DueUtc);

            var overnight = new TimerRepeat { Days = TimerRepeat.WorkDays, StartMinute = 22 * 60, FinishMinute = 6 * 60 };
            Assert.Equal(Monday.AddHours(22), overnight.FinishFor(Monday.AddHours(14), Utc));
            Assert.Equal(TimeSpan.FromHours(8).Ticks, overnight.PlannedDurationTicks);

            var fullDay = new TimerRepeat { StartMinute = 540, FinishMinute = 540 };
            Assert.Equal(first.AddDays(1), fullDay.FinishFor(first, Utc));
        }

        [Fact]
        public void DaylightSavingTransitions_HandleSpringGapAndFallBackOnce()
        {
            var zone = TestTimeZones.Berlin();
            var gap = new TimerRepeat { StartMinute = 150 };
            var gapDay = new DateTime(2026, 3, 29, 0, 0, 0, DateTimeKind.Utc);
            var fallDay = new DateTime(2026, 10, 25, 0, 0, 0, DateTimeKind.Utc);

            Assert.Equal(gapDay.AddHours(1), gap.NextStart(gapDay, zone));
            Assert.Equal(fallDay.AddMinutes(90), gap.NextStart(fallDay, zone));
            Assert.True(gap.NextStart(fallDay.AddMinutes(90), zone) > fallDay.AddDays(1));

            var springOvernight = new TimerRepeat { StartMinute = 22 * 60, FinishMinute = 6 * 60 };
            var beforeSpring = new DateTime(2026, 3, 28, 21, 0, 0, DateTimeKind.Utc);
            var beforeFall = new DateTime(2026, 10, 24, 20, 0, 0, DateTimeKind.Utc);
            Assert.Equal(TimeSpan.FromHours(7), springOvernight.FinishFor(beforeSpring, zone) - beforeSpring);
            Assert.Equal(TimeSpan.FromHours(9), springOvernight.FinishFor(beforeFall, zone) - beforeFall);

            var skippedByGap = new TimerRepeat { StartMinute = 135, FinishMinute = 150 };
            var gapTimer = Countdown.Create("Gap", TimeSpan.FromTicks(skippedByGap.PlannedDurationTicks), gapDay);
            gapTimer.SetRepeat(skippedByGap, gapDay);
            Assert.True(gapTimer.AdvanceSchedule(gapDay.AddHours(1), zone, out bool started));
            Assert.False(started);
        }
    }
}
