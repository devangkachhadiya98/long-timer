using System;
using System.Collections.Generic;
using Xunit;

namespace LongTimer.Core.Tests
{
    public class ActivityAndBreakTests
    {
        static readonly DateTime Now = new DateTime(2026, 11, 17, 12, 0, 0, DateTimeKind.Utc);
        static readonly DateTime Monday = new DateTime(2026, 11, 23, 8, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void BreakReminders_FireOnce_Coalesce_SkipPausedFixedTime_AndRearm()
        {
            var timer = Countdown.Create("Break test", TimeSpan.FromMinutes(90), Now);
            timer.SetDeadline(Now.AddMinutes(90), Now);
            timer.SetBreaks(new[] { 15, 30, 45, 60, 90 }, Now);

            Assert.Equal(0, timer.TakeDueBreak(Now.AddMinutes(14)));
            Assert.Equal(15, timer.TakeDueBreak(Now.AddMinutes(15)));
            Assert.Equal(0, timer.TakeDueBreak(Now.AddMinutes(15)));

            timer.SetBreaks(new[] { 10, 15, 30, 45, 60, 75, 90 }, Now.AddMinutes(20));
            Assert.Equal(0, timer.TakeDueBreak(Now.AddMinutes(20)));
            Assert.Equal(45, timer.TakeDueBreak(Now.AddMinutes(48)));

            timer.Pause(Now.AddMinutes(50));
            timer.Start(Now.AddMinutes(65));
            Assert.Equal(0, timer.TakeDueBreak(Now.AddMinutes(65)));
            Assert.Equal(Now.AddMinutes(90), timer.DueUtc);
            Assert.Equal(75, timer.TakeDueBreak(Now.AddMinutes(75)));
            Assert.Equal(0, timer.TakeDueBreak(Now.AddMinutes(90)));

            timer.Reset();
            timer.Start(Now.AddHours(2));
            Assert.Equal(10, timer.TakeDueBreak(Now.AddHours(2).AddMinutes(10)));

            timer.Reset();
            timer.SetRepeat(new TimerRepeat { StartMinute = 540, DurationTicks = TimeSpan.FromHours(2).Ticks }, Monday);
            Assert.True(timer.AdvanceSchedule(Monday.AddHours(1), TimeZoneInfo.Utc, out bool started));
            Assert.True(started);
            Assert.Equal(10, timer.TakeDueBreak(Monday.AddHours(1).AddMinutes(10)));
        }

        [Fact]
        public void TimerActivities_NotifyStartAndFinishOnce_AndSurviveEdits()
        {
            var parent = Countdown.Create("Day plan", TimeSpan.FromHours(4), Now);
            parent.Start(Now);
            parent.SetActivities(new[] { new TimerActivity { Name = "Lunch", StartUtc = Now.AddMinutes(20), FinishUtc = Now.AddMinutes(40) } }, Now);

            var notices = new List<Notice>();
            parent.CollectActivityNotices(Now.AddMinutes(19), notices);
            Assert.Empty(notices);

            parent.CollectActivityNotices(Now.AddMinutes(20), notices);
            parent.CollectActivityNotices(Now.AddMinutes(21), notices);
            Assert.Single(notices);
            Assert.Equal("Lunch started", notices[0].Title);

            var revised = parent.Activities[0].Copy();
            revised.Name = "Lunch meeting";
            revised.FinishUtc = Now.AddMinutes(45);
            revised.FinishHandled = false;
            parent.SetActivities(new[] { revised }, Now.AddMinutes(30));

            parent.CollectActivityNotices(Now.AddMinutes(40), notices);
            Assert.Single(notices);

            parent.CollectActivityNotices(Now.AddMinutes(45), notices);
            parent.CollectActivityNotices(Now.AddMinutes(46), notices);
            Assert.Equal(2, notices.Count);
            Assert.Equal("Lunch meeting finished", notices[1].Title);
            Assert.Equal(Now.AddHours(4), parent.DueUtc);
        }
    }
}
