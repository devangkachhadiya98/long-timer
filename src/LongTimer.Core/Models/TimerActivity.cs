using System;
using System.Collections.Generic;
using System.Linq;

namespace LongTimer
{
    /// <summary>
    /// Represents a timed sub-activity nested inside a countdown timer with optional start/finish alerts.
    /// </summary>
    public class TimerActivity
    {
        public string Name;
        public DateTime StartUtc;
        public DateTime FinishUtc;
        public bool NotifyStart = true;
        public bool NotifyFinish = true;
        public bool StartHandled;
        public bool FinishHandled;

        public bool IsValid()
        {
            return !String.IsNullOrWhiteSpace(Name) && Name.Length <= 80 && StartUtc != DateTime.MinValue && FinishUtc > StartUtc;
        }

        public TimerActivity Copy() => (TimerActivity)MemberwiseClone();
    }

    public partial class Countdown
    {
        public List<TimerActivity> Activities = new List<TimerActivity>();

        /// <summary>Replaces the timer's activity list, marking already-elapsed boundaries as handled.</summary>
        public void SetActivities(IEnumerable<TimerActivity> entries, DateTime now)
        {
            var items = entries.Select(entry => entry.Copy()).OrderBy(entry => entry.StartUtc).ToList();
            if (items.Count > 64 || items.Any(entry => !entry.IsValid()))
                throw new ArgumentException("Check the activity name and times.");
            foreach (var entry in items)
            {
                if (entry.StartUtc <= now)
                    entry.StartHandled = true;
                if (entry.FinishUtc <= now)
                    entry.FinishHandled = true;
            }
            Activities = items;
        }

        /// <summary>Collects due start and finish notifications for activities within the active timer window.</summary>
        public void CollectActivityNotices(DateTime now, List<Notice> notices)
        {
            if (!Running || Activities.Count == 0)
                return;
            foreach (var entry in Activities)
            {
                if (!entry.StartHandled && entry.StartUtc <= now)
                {
                    entry.StartHandled = true;
                    if (entry.NotifyStart && entry.StartUtc >= StartedUtc && entry.StartUtc < DueUtc && now < DueUtc && now < entry.FinishUtc)
                        notices.Add(new Notice { Title = entry.Name + " started", Message = Name });
                }
                if (!entry.FinishHandled && entry.FinishUtc <= now)
                {
                    entry.FinishHandled = true;
                    if (entry.NotifyFinish && entry.FinishUtc >= StartedUtc && entry.FinishUtc <= DueUtc)
                        notices.Add(new Notice { Title = entry.Name + " finished", Message = Name });
                }
            }
        }
    }
}
