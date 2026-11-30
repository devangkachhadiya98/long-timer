using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace LongTimer
{
    /// <summary>
    /// Represents a countdown timer supporting durations up to 1,000,000 days,
    /// fixed calendar deadlines, configurable pause semantics, and optional repeat schedules.
    /// </summary>
    public partial class Countdown
    {
        public string Id = Guid.NewGuid().ToString();
        public string Name = "Timer";
        public long DurationTicks;
        public long LeftTicks;
        public DateTime DueUtc;
        public bool DayAlert;
        public bool WeekAlert;
        public DateTime DaySentFor;
        public DateTime WeekSentFor;
        public DateTime StartedUtc;
        public bool Running;
        public bool Finished;
        public bool FreezeWhenPaused = true;
        public string TrackerId;
        public bool EstimatedStart;

        /// <summary>Maximum supported countdown duration (1,000,000 days).</summary>
        public static readonly TimeSpan Maximum = TimeSpan.FromDays(1000000);

        public bool HasStarted => Running || Finished || StartedUtc != DateTime.MinValue || LeftTicks < DurationTicks;

        public bool HasFixedFinish => DueUtc != DateTime.MinValue && HasStarted && (Running || Finished || !FreezeWhenPaused);

        public string Status =>
            Running ? "Running" :
            HasStarted && !Finished ? "Paused" :
            Repeat != null ? "Scheduled" :
            Finished ? "Finished" : "Ready";

        public string ActionLabel
        {
            get
            {
                if (Running)
                    return FreezeWhenPaused ? "Pause timer" : "Pause alerts";
                if (HasStarted && !Finished)
                    return FreezeWhenPaused ? "Resume timer" : "Resume alerts";
                return Repeat != null ? "Start now" : Finished ? "Restart timer" : "Start timer";
            }
        }

        /// <summary>Creates a new duration-based countdown that freezes remaining time when paused.</summary>
        public static Countdown Create(string name, TimeSpan duration, DateTime now)
        {
            Validate(duration);
            return new Countdown
            {
                Name = name,
                DurationTicks = duration.Ticks,
                LeftTicks = duration.Ticks,
                FreezeWhenPaused = true
            };
        }

        /// <summary>Validates that a countdown duration is between 1 second and <see cref="Maximum"/>.</summary>
        public static void Validate(TimeSpan v)
        {
            if (v < TimeSpan.FromSeconds(1) || v > Maximum)
                throw new ArgumentException("Use a duration from 1 second to 1,000,000 days.");
        }

        /// <summary>Collects one-week and one-day deadline warning notices due at <paramref name="now"/>.</summary>
        public void CollectTimerNotices(DateTime now, List<Notice> notices)
        {
            if (!Running || DueUtc <= now)
                return;

            var left = Remaining(now);
            if (left > TimeSpan.FromDays(7))
                WeekSentFor = DateTime.MinValue;
            if (left > TimeSpan.FromDays(1))
                DaySentFor = DateTime.MinValue;

            if (WeekAlert && WeekSentFor == DateTime.MinValue && left <= TimeSpan.FromDays(7))
            {
                WeekSentFor = DueUtc;
                if (DurationTicks >= TimeSpan.FromDays(7).Ticks)
                    notices.Add(new Notice { Title = "Deadline within one week", Message = Name + " · " + Format(left) + " left" });
            }

            if (DayAlert && DaySentFor == DateTime.MinValue && left <= TimeSpan.FromDays(1))
            {
                DaySentFor = DueUtc;
                if (DurationTicks >= TimeSpan.FromDays(1).Ticks)
                    notices.Add(new Notice { Title = "Deadline within one day", Message = Name + " · " + Format(left) + " left" });
            }
        }

        public void RecoverStart(DateTime now)
        {
            if (StartedUtc != DateTime.MinValue || !HasStarted)
                return;

            var finish = HasFixedFinish ? DueUtc : now.AddTicks(LeftTicks);
            if (finish.Ticks <= DurationTicks)
                return;

            StartedUtc = finish.AddTicks(-DurationTicks);
            EstimatedStart = true;
        }

        public DateTime ElapsedEnd(DateTime now)
        {
            return HasFixedFinish && now > DueUtc ? DueUtc : now;
        }

        /// <summary>Updates the timer's total duration directly, restarting from <paramref name="now"/> if running.</summary>
        public void SetDuration(TimeSpan duration, DateTime now)
        {
            Validate(duration);
            DurationTicks = duration.Ticks;
            LeftTicks = duration.Ticks;
            WeekSentFor = DateTime.MinValue;
            DaySentFor = DateTime.MinValue;
            EstimatedStart = false;
            Finished = false;
            ResetBreaks();

            if (Running)
            {
                StartedUtc = now;
                DueUtc = now.Add(duration);
            }
            else
            {
                StartedUtc = DateTime.MinValue;
                DueUtc = DateTime.MinValue;
                Running = false;
            }
        }

        /// <summary>Anchors the countdown to a fixed UTC finish deadline and sets fixed-finish pause semantics.</summary>
        public void SetDeadline(DateTime deadline, DateTime now)
        {
            TimeSpan remaining = deadline - now;
            Validate(remaining);
            RecoverStart(now);

            bool keepPaused = HasStarted && !Running && !Finished;
            long used = Finished ? 0 : Math.Max(0, DurationTicks - Remaining(now).Ticks);
            if (used > Maximum.Ticks - remaining.Ticks)
                throw new ArgumentException("The full timer duration would exceed 1,000,000 days.");

            LeftTicks = remaining.Ticks;
            DurationTicks = used + LeftTicks;
            DueUtc = deadline;

            if (StartedUtc == DateTime.MinValue || Finished)
            {
                StartedUtc = now;
                EstimatedStart = false;
                DurationTicks = LeftTicks;
                ResetBreaks();
            }

            FreezeWhenPaused = false;
            Running = !keepPaused;
            Finished = false;
        }

        /// <summary>Returns the remaining time at <paramref name="now"/>.</summary>
        public TimeSpan Remaining(DateTime now)
        {
            if (Finished)
                return TimeSpan.Zero;
            return TimeSpan.FromTicks(Math.Max(0, HasFixedFinish ? (DueUtc - now).Ticks : LeftTicks));
        }

        /// <summary>Starts or resumes the countdown.</summary>
        public void Start(DateTime now)
        {
            if (Running)
                return;

            RecoverStart(now);

            if (!Finished && HasFixedFinish)
            {
                ConsumeBreaks(now);
                Running = true;
                return;
            }

            if (!Finished && HasStarted && LeftTicks > 0)
            {
                DueUtc = now.AddTicks(LeftTicks);
                Running = true;
                return;
            }

            long duration = Repeat == null ? DurationTicks : Repeat.PlannedDurationTicks;
            BeginRun(now, Finished || Repeat != null ? duration : LeftTicks);
        }

        void BeginRun(DateTime start, long duration)
        {
            Reset();
            DurationTicks = duration;
            LeftTicks = duration;
            StartedUtc = start;
            DueUtc = start.AddTicks(duration);
            Running = true;
        }

        /// <summary>Pauses the countdown according to <see cref="FreezeWhenPaused"/>.</summary>
        public void Pause(DateTime now)
        {
            if (!Running)
                return;
            RecoverStart(now);
            LeftTicks = Remaining(now).Ticks;
            Running = false;
        }

        /// <summary>Resets elapsed progress and alert state back to the full duration.</summary>
        public void Reset()
        {
            WeekSentFor = DateTime.MinValue;
            DaySentFor = DateTime.MinValue;
            StartedUtc = DateTime.MinValue;
            DueUtc = DateTime.MinValue;
            EstimatedStart = false;
            Running = false;
            Finished = false;
            LeftTicks = DurationTicks;
            ResetBreaks();
        }

        /// <summary>Switches pause behavior while preserving the current remaining time cleanly.</summary>
        public void ChangePauseBehavior(bool freeze, DateTime now)
        {
            if (FreezeWhenPaused == freeze)
                return;

            var left = Remaining(now);
            RecoverStart(now);

            if (!Running && !Finished && HasStarted)
            {
                LeftTicks = left.Ticks;
                if (!freeze)
                    DueUtc = now.Add(left);
            }

            FreezeWhenPaused = freeze;
        }

        /// <summary>Adds <paramref name="amount"/> to the timer's duration and remaining time.</summary>
        public void Extend(TimeSpan amount, DateTime now)
        {
            Validate(amount);
            RecoverStart(now);

            TimeSpan left = Remaining(now);
            if (left > Maximum - amount)
                throw new ArgumentException("The timer cannot exceed 1,000,000 days.");

            if (Finished)
            {
                Reset();
                DurationTicks = 0;
            }

            bool fixedFinish = HasFixedFinish;
            LeftTicks = (left + amount).Ticks;
            DurationTicks = Math.Min(Maximum.Ticks, DurationTicks + amount.Ticks);
            if (fixedFinish)
                DueUtc = now.AddTicks(LeftTicks);
        }

        /// <summary>Checks whether a running timer has reached its finish time and marks it finished once.</summary>
        public bool CheckDue(DateTime now)
        {
            if (!Running || now < DueUtc)
                return false;
            Running = false;
            Finished = true;
            LeftTicks = 0;
            return true;
        }

        public static string Format(TimeSpan v)
        {
            return String.Format("{0:N0}d  {1:00}:{2:00}:{3:00}", Math.Floor(v.TotalDays), v.Hours, v.Minutes, v.Seconds);
        }
    }
}
