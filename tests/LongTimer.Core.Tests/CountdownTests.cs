using System;
using System.Collections.Generic;
using Xunit;

namespace LongTimer.Core.Tests
{
    public class CountdownTests
    {
        static readonly DateTime Now = new DateTime(2026, 11, 17, 12, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void Create_DefaultsToFreezeWhenPaused()
        {
            var timer = Countdown.Create("Focus", TimeSpan.FromMinutes(25), Now);
            Assert.True(timer.FreezeWhenPaused);
            Assert.Equal("Ready", timer.Status);
            Assert.Equal("Start timer", timer.ActionLabel);
        }

        [Fact]
        public void FreezePause_FreezesRemainingTimeAndResumesCleanly()
        {
            var timer = Countdown.Create("Year", TimeSpan.FromDays(365), Now);
            timer.Start(Now);
            Assert.Equal(364, timer.Remaining(Now.AddDays(1)).TotalDays);
            Assert.Equal("Pause timer", timer.ActionLabel);

            timer.Pause(Now.AddDays(1));
            Assert.Equal("Paused", timer.Status);
            Assert.Equal("Resume timer", timer.ActionLabel);
            Assert.Equal(364, timer.Remaining(Now.AddDays(4)).TotalDays);

            timer.Extend(TimeSpan.FromDays(366), Now);
            Assert.Equal(730, timer.Remaining(Now).TotalDays);

            timer.Start(Now);
            Assert.Equal(Now.AddDays(730), timer.DueUtc);
        }

        [Fact]
        public void FixedDeadline_DefaultsToKeepFinishTimeFixed()
        {
            var timer = Countdown.Create("Fixed finish", TimeSpan.FromMinutes(30), Now);
            timer.SetDeadline(Now.AddMinutes(30), Now);
            Assert.False(timer.FreezeWhenPaused);
            Assert.True(timer.Running);
            Assert.Equal("Pause alerts", timer.ActionLabel);

            timer.Pause(Now.AddMinutes(3));
            Assert.Equal("Resume alerts", timer.ActionLabel);
            Assert.Equal(TimeSpan.FromMinutes(22), timer.Remaining(Now.AddMinutes(8)));
            Assert.Equal(Now.AddMinutes(30), timer.DueUtc);

            timer.Start(Now.AddMinutes(9));
            Assert.Equal(Now.AddMinutes(30), timer.DueUtc);
            Assert.Equal(Now, timer.StartedUtc);
        }

        [Fact]
        public void FixedDeadline_PassingWhilePausedCompletesOnceOnResume()
        {
            var timer = Countdown.Create("Fixed", TimeSpan.FromMinutes(30), Now);
            timer.SetDeadline(Now.AddMinutes(30), Now);
            timer.Pause(Now.AddMinutes(11));

            Assert.Equal(TimeSpan.Zero, timer.Remaining(Now.AddMinutes(35)));
            Assert.False(timer.CheckDue(Now.AddMinutes(35)));

            timer.Start(Now.AddMinutes(35));
            Assert.True(timer.CheckDue(Now.AddMinutes(35)));
            Assert.False(timer.CheckDue(Now.AddMinutes(36)));
        }

        [Fact]
        public void SetDuration_UpdatesRunningAndPausedTimersCorrectly()
        {
            var running = Countdown.Create("Run", TimeSpan.FromMinutes(30), Now);
            running.Start(Now);
            running.SetDuration(TimeSpan.FromMinutes(45), Now.AddMinutes(10));

            Assert.True(running.Running);
            Assert.Equal(Now.AddMinutes(10), running.StartedUtc);
            Assert.Equal(Now.AddMinutes(55), running.DueUtc);
            Assert.Equal(TimeSpan.FromMinutes(45), running.Remaining(Now.AddMinutes(10)));

            var paused = Countdown.Create("Paused", TimeSpan.FromMinutes(30), Now);
            paused.Start(Now);
            paused.Pause(Now.AddMinutes(5));
            paused.SetDuration(TimeSpan.FromMinutes(10), Now.AddMinutes(10));

            Assert.False(paused.Running);
            Assert.Equal(DateTime.MinValue, paused.StartedUtc);
            Assert.Equal(DateTime.MinValue, paused.DueUtc);
            Assert.Equal(TimeSpan.FromMinutes(10), paused.Remaining(Now.AddMinutes(10)));
        }

        [Fact]
        public void ChangePauseBehavior_TogglesBetweenFreezeAndFixedFinish()
        {
            var timer = Countdown.Create("Switch", TimeSpan.FromMinutes(20), Now);
            timer.Start(Now);
            timer.Pause(Now.AddMinutes(5));
            Assert.Equal(TimeSpan.FromMinutes(15), timer.Remaining(Now.AddMinutes(8)));

            timer.ChangePauseBehavior(false, Now.AddMinutes(8));
            Assert.False(timer.FreezeWhenPaused);
            Assert.Equal(Now.AddMinutes(23), timer.DueUtc);
            Assert.Equal(TimeSpan.FromMinutes(12), timer.Remaining(Now.AddMinutes(11)));
        }

        [Fact]
        public void Extend_And_CheckDue_EnforceValidationAndCompletion()
        {
            var timer = Countdown.Create("Test", TimeSpan.FromMinutes(10), Now);
            timer.Start(Now);
            Assert.False(timer.CheckDue(Now.AddMinutes(9)));
            Assert.True(timer.CheckDue(Now.AddMinutes(11)));
            Assert.False(timer.CheckDue(Now.AddMinutes(12)));

            timer.Extend(TimeSpan.FromSeconds(5), Now);
            Assert.False(timer.Finished);
            Assert.Equal(5, timer.Remaining(Now).TotalSeconds);

            Assert.Throws<ArgumentException>(() => timer.Extend(TimeSpan.FromDays(1000000), Now));
            Assert.Throws<ArgumentException>(() => Countdown.Validate(TimeSpan.Zero));
        }

        [Fact]
        public void Reset_ClearsPinnedDeadlineAndProgress()
        {
            var timer = Countdown.Create("Pinned", TimeSpan.FromMinutes(30), Now);
            timer.SetDeadline(Now.AddMinutes(40), Now);
            timer.Reset();

            Assert.Equal(DateTime.MinValue, timer.DueUtc);
            Assert.False(timer.HasFixedFinish);
            Assert.Equal(TimeSpan.FromMinutes(40), timer.Remaining(Now.AddDays(2)));
        }

        [Fact]
        public void EditFixedDeadlineWhilePaused_PreservesPausedStateAndAllowsExtension()
        {
            var timer = Countdown.Create("Edit", TimeSpan.FromMinutes(30), Now);
            timer.SetDeadline(Now.AddMinutes(40), Now);
            timer.Pause(Now.AddMinutes(2));
            timer.SetDeadline(Now.AddMinutes(50), Now.AddMinutes(4));

            Assert.False(timer.Running);
            Assert.Equal(Now.AddMinutes(50), timer.DueUtc);

            timer.Extend(TimeSpan.FromMinutes(5), Now.AddMinutes(6));
            Assert.Equal(Now.AddMinutes(55), timer.DueUtc);
            Assert.False(timer.Running);
        }

        [Fact]
        public void RecoverStart_And_ElapsedEnd_PreserveHistory()
        {
            var baseline = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var timer = Countdown.Create("History", TimeSpan.FromDays(5), baseline);
            timer.Start(baseline);
            timer.Pause(baseline.AddDays(1));
            timer.Start(baseline.AddDays(3));
            timer.SetDeadline(baseline.AddDays(10), baseline.AddDays(4));

            Assert.Equal(baseline, timer.StartedUtc);
            Assert.Equal(baseline.AddDays(10), timer.DueUtc);

            timer.CheckDue(baseline.AddDays(11));
            Assert.Equal(baseline.AddDays(10), timer.ElapsedEnd(baseline.AddDays(11)));
        }

        [Fact]
        public void DeadlineWarnings_FollowExtendedFinishAndFireOncePerThreshold()
        {
            var timer = Countdown.Create("Study", TimeSpan.FromDays(14), Now);
            timer.WeekAlert = timer.DayAlert = true;
            timer.Start(Now);
            var notices = new List<Notice>();

            timer.CollectTimerNotices(Now.AddDays(7), notices);
            timer.CollectTimerNotices(Now.AddDays(7), notices);
            Assert.Single(notices);

            timer.Extend(TimeSpan.FromDays(7), Now.AddDays(7));
            timer.CollectTimerNotices(Now.AddDays(7), notices);
            timer.CollectTimerNotices(Now.AddDays(13), notices);
            Assert.Single(notices);

            timer.CollectTimerNotices(Now.AddDays(14), notices);
            timer.CollectTimerNotices(Now.AddDays(20), notices);
            Assert.Equal(3, notices.Count);
        }
    }
}
