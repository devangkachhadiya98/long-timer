using System;
using System.Collections.Generic;
using Xunit;

namespace LongTimer.Core.Tests
{
    public class ReminderTests
    {
        static readonly DateTime Now = new DateTime(2026, 11, 17, 12, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void CalendarAndIntervalRecurrences_ComputeNextUtcCorrectly()
        {
            var r = new Reminder { Kind = "Daily", Hour = 10, Minute = 15 };
            var next = r.NextAfter(Now);
            Assert.True(next > Now);
            Assert.Equal(10, next.ToLocalTime().Hour);
            Assert.Equal(15, next.ToLocalTime().Minute);

            r.Kind = "Weekdays";
            next = r.NextAfter(new DateTime(2026, 11, 20, 23, 0, 0, DateTimeKind.Utc));
            Assert.Equal(DayOfWeek.Monday, next.ToLocalTime().DayOfWeek);

            r.Kind = "Weekly";
            r.Weekday = 3;
            next = r.NextAfter(Now);
            Assert.Equal(DayOfWeek.Wednesday, next.ToLocalTime().DayOfWeek);

            r.Kind = "Interval";
            r.IntervalMinutes = 60;
            Assert.Equal(Now.AddHours(1), r.NextAfter(Now));

            r.Kind = "Daily";
            for (int i = 0; i < 400; i++)
            {
                next = r.NextAfter(Now.AddDays(i));
                Assert.True(next > Now.AddDays(i));
            }
        }

        [Fact]
        public void FixedAndRelativeIntervals_CoalesceAndAlignProperly()
        {
            var hourly = new Reminder { Kind = "Interval", IntervalMinutes = 60, NextUtc = Now };
            Assert.Equal(Now.AddHours(1), hourly.NextDelivery(Now.AddMinutes(7)));
            Assert.Equal(Now.AddHours(27), hourly.NextDelivery(Now.AddHours(26.5)));

            hourly.FixedSchedule = false;
            Assert.Equal(Now.AddMinutes(67), hourly.NextDelivery(Now.AddMinutes(7)));
        }

        [Fact]
        public void SnoozeQueue_WaitsForDueTimeAndRetiresAfterDelivery()
        {
            var state = new AppState();
            state.QueueSnooze("Alarm", "One alert", 30, Now);
            var notices = new List<Notice>();

            state.TakeDueSnoozes(Now.AddMinutes(29), notices);
            Assert.Empty(notices);

            state.TakeDueSnoozes(Now.AddMinutes(31), notices);
            Assert.Single(notices);
            Assert.Empty(state.Snoozes);
        }

        [Fact]
        public void NextAfter_StepsPastSpringForwardDaylightSavingGap()
        {
            var berlin = TestTimeZones.Berlin();
            var r = new Reminder { Kind = "Daily", Hour = 2, Minute = 30 };
            var beforeGap = new DateTime(2026, 3, 29, 0, 30, 0, DateTimeKind.Utc); // 01:30 CET

            var next = r.NextAfter(beforeGap, berlin);

            Assert.Equal(new DateTime(2026, 3, 29, 1, 0, 0, DateTimeKind.Utc), next); // 03:00 CEST
        }
    }
}
