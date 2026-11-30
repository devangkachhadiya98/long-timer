using System;
using Xunit;

namespace LongTimer.Core.Tests
{
    public class StatusScheduleTests
    {
        static readonly DateTime Anchor = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

        [Fact]
        public void EveryNDays_MonthlyShortMonths_And_Weekly_CalculateExpectedUtc()
        {
            var rule = new StatusSchedule { IntervalDays = 3, AnchorDate = Anchor.Date, MinuteOfDay = 9 * 60, LastDeliveredUtc = Anchor };
            Assert.Equal(Anchor.AddDays(3).AddHours(9), rule.NextAfter(Anchor.AddHours(10), Utc));

            var shortMonth = new StatusSchedule { Cadence = StatusCadence.Monthly, MonthDay = 31, MinuteOfDay = 18 * 60 };
            Assert.Equal(
             new DateTime(2026, 2, 28, 18, 0, 0, DateTimeKind.Utc),
             shortMonth.NextAfter(new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc), Utc));
            Assert.Equal(
             new DateTime(2026, 3, 31, 18, 0, 0, DateTimeKind.Utc),
             shortMonth.NextAfter(new DateTime(2026, 2, 28, 18, 0, 0, DateTimeKind.Utc), Utc));

            var weekly = new StatusSchedule { Cadence = StatusCadence.Weekly, Weekday = 1, MinuteOfDay = 15 * 60 };
            Assert.Equal(new DateTime(2026, 1, 5, 15, 0, 0, DateTimeKind.Utc), weekly.NextAfter(Anchor, Utc));
        }

        [Fact]
        public void SpringForwardMissingTime_MovesToFirstValidMinute()
        {
            var berlin = TestTimeZones.Berlin();
            var spring = new StatusSchedule { AnchorDate = new DateTime(2026, 3, 29), MinuteOfDay = 150 };
            Assert.Equal(
             new DateTime(2026, 3, 29, 1, 0, 0, DateTimeKind.Utc),
             spring.NextAfter(new DateTime(2026, 3, 28, 23, 0, 0, DateTimeKind.Utc), berlin));
        }

        [Fact]
        public void MultipleSchedules_PausedFiltering_And_LateCoalescing_PreservePhase()
        {
            var rule = new StatusSchedule { IntervalDays = 3, AnchorDate = Anchor.Date, MinuteOfDay = 9 * 60, LastDeliveredUtc = Anchor };
            var afternoon = rule.Copy();
            afternoon.MinuteOfDay = 17 * 60;

            var status = Countdown.Create("Status test", TimeSpan.FromDays(40), Anchor);
            status.Start(Anchor);
            status.StatusSchedules.Add(rule);
            status.StatusSchedules.Add(afternoon);

            Assert.False(status.TakeScheduledStatus(Anchor.AddHours(8), Utc));
            Assert.True(status.TakeScheduledStatus(Anchor.AddHours(9), Utc));
            Assert.False(status.TakeScheduledStatus(Anchor.AddHours(9), Utc));
            Assert.True(status.TakeScheduledStatus(Anchor.AddHours(17), Utc));

            status.Pause(Anchor.AddHours(18));
            Assert.False(status.CanReport(Anchor.AddDays(2)));

            status.StatusWhilePaused = true;
            Assert.True(status.TakeScheduledStatus(Anchor.AddDays(5), Utc));
            Assert.Contains("Paused", status.StatusMessage(Anchor.AddDays(5)));
            Assert.Equal(Anchor.AddDays(6).AddHours(9), rule.NextAfter(rule.LastDeliveredUtc, Utc));
        }
    }
}
