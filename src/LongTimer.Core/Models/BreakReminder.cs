using System;
using System.Collections.Generic;
using System.Linq;

namespace LongTimer
{
    /// <summary>
    /// Represents an elapsed-time break notification offset (in minutes after timer start).
    /// </summary>
    public class BreakReminder
    {
        public const int MaximumMinutes = 1440000000;
        public int AfterMinutes;
        public bool Delivered;

        public static string OffsetText(int minutes)
        {
            int hours = minutes / 60;
            int remainder = minutes % 60;
            if (hours == 0)
                return remainder + " min";
            return hours + " h" + (remainder == 0 ? "" : " " + remainder + " min");
        }
    }

    public partial class Countdown
    {
        public List<BreakReminder> Breaks = new List<BreakReminder>();

        long BreakElapsedMinutes(DateTime now)
        {
            return Math.Max(0, (DurationTicks - Remaining(now).Ticks) / TimeSpan.TicksPerMinute);
        }

        /// <summary>Configures sorted, deduplicated break offsets for this countdown.</summary>
        public void SetBreaks(IEnumerable<int> offsets, DateTime now)
        {
            long elapsed = HasStarted ? BreakElapsedMinutes(now) : 0;
            Breaks = offsets.Distinct().OrderBy(minutes => minutes).Select(minutes =>
            {
                var existing = Breaks.Find(item => item.AfterMinutes == minutes);
                return existing ?? new BreakReminder { AfterMinutes = minutes, Delivered = minutes <= elapsed };
            }).ToList();
        }

        void ResetBreaks()
        {
            foreach (var item in Breaks)
                item.Delivered = false;
        }

        int ConsumeBreaks(DateTime now)
        {
            long elapsed = BreakElapsedMinutes(now);
            int latest = 0;
            foreach (var item in Breaks)
            {
                if (item.Delivered || item.AfterMinutes > elapsed)
                    continue;
                item.Delivered = true;
                latest = Math.Max(latest, item.AfterMinutes);
            }
            return latest;
        }

        /// <summary>Returns the highest newly due break offset in minutes, or 0 if none is due.</summary>
        public int TakeDueBreak(DateTime now)
        {
            return Running && Breaks.Count > 0 && Remaining(now) > TimeSpan.Zero ? ConsumeBreaks(now) : 0;
        }
    }
}
