using System;
using System.Collections.Generic;

namespace LongTimer
{
    internal sealed class CountdownMilestones
    {
        static readonly TimeSpan[] TimeLeft = BuildThresholds();
        public readonly TimeSpan Duration;
        public readonly TimeSpan[] Checkpoints;

        public CountdownMilestones(TimeSpan duration)
        {
            if (duration <= TimeSpan.Zero)
                throw new ArgumentOutOfRangeException("duration");
            Duration = duration;
            var checkpoints = new List<TimeSpan>(4);
            var centers = new[] { .8, .5, .2 };
            var upper = new[] { .93, .65, .35 };
            var lower = new[] { .65, .35, .07 };
            for (int slot = 0; slot < centers.Length; slot++)
            {
                double nearest = double.PositiveInfinity;
                TimeSpan chosen = TimeSpan.Zero;
                foreach (var threshold in TimeLeft)
                {
                    double fraction = (double)threshold.Ticks / duration.Ticks;
                    if (fraction >= upper[slot])
                        break;
                    if (fraction < lower[slot])
                        continue;
                    double distance = Math.Abs(fraction - centers[slot]);
                    if (distance >= nearest)
                        continue;
                    nearest = distance;
                    chosen = threshold;
                }
                if (chosen > TimeSpan.Zero)
                    checkpoints.Add(chosen);
            }
            checkpoints.Add(TimeSpan.Zero);
            Checkpoints = checkpoints.ToArray();
        }

        public double Position(TimeSpan remaining)
        {
            return Math.Max(0, Math.Min(1, 1 - (double)remaining.Ticks / Duration.Ticks));
        }

        public int NextIndex(TimeSpan remaining)
        {
            for (int i = 0; i < Checkpoints.Length; i++)
                if (Checkpoints[i] < remaining)
                    return i;
            return -1;
        }

        public static string Name(TimeSpan remaining, bool compact)
        {
            if (remaining == TimeSpan.Zero)
                return "Finish";
            int amount;
            string unit, abbreviation;
            if (remaining.Days > 0)
            {
                amount = remaining.Days;
                unit = "day";
                abbreviation = "d";
            }
            else if (remaining.Hours > 0)
            {
                amount = remaining.Hours;
                unit = "hour";
                abbreviation = "h";
            }
            else if (remaining.Minutes > 0)
            {
                amount = remaining.Minutes;
                unit = "minute";
                abbreviation = "m";
            }
            else
            {
                amount = remaining.Seconds;
                unit = "second";
                abbreviation = "s";
            }
            return amount.ToString("N0") + (compact ? abbreviation : " " + unit + (amount == 1 ? "" : "s") + " left");
        }

        static TimeSpan[] BuildThresholds()
        {
            var thresholds = new List<TimeSpan>();
            foreach (int seconds in new[] { 1, 2, 3, 5, 10, 15, 20, 30, 45 })
                thresholds.Add(TimeSpan.FromSeconds(seconds));
            foreach (int minutes in new[] { 1, 2, 3, 5, 10, 15, 20, 30, 45 })
                thresholds.Add(TimeSpan.FromMinutes(minutes));
            foreach (int hours in new[] { 1, 2, 3, 4, 6, 8, 12, 18 })
                thresholds.Add(TimeSpan.FromHours(hours));
            foreach (int days in new[] { 1, 2, 3, 5, 7, 10, 14, 21, 30, 45, 60, 90, 120, 180, 270, 365 })
                thresholds.Add(TimeSpan.FromDays(days));
            for (int step = 100; step <= 100000; step *= 10)
                foreach (int multiple in new[] { 5, 7, 10, 15, 20, 30 })
                    thresholds.Add(TimeSpan.FromDays(step * multiple));
            return thresholds.ToArray();
        }
    }
}
