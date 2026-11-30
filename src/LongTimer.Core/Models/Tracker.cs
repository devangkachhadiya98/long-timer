using System;
using System.Collections.Generic;
using System.Linq;

namespace LongTimer
{
    public enum TrackerFieldType
    {
        Text,
        Number,
        Date,
        Checkbox
    }

    /// <summary>Custom column definition inside a <see cref="TrackerDefinition"/>.</summary>
    public class TrackerField
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name;
        public TrackerFieldType Type;
        public bool Visible = true;
    }

    /// <summary>Workflow stage inside a <see cref="TrackerDefinition"/>.</summary>
    public class TrackerStatus
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name;
        public bool Complete;

        public override string ToString() => Name;
    }

    public class TrackerValue
    {
        public string FieldId;
        public string Value;
    }

    public class TrackerUpdate
    {
        public DateTime TimeUtc;
        public string Status;
        public string Notes;
    }

    /// <summary>Individual record tracked inside a <see cref="TrackerDefinition"/>.</summary>
    public class TrackerRecord
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Title;
        public string StatusId;
        public string Notes = "";
        public DateTime Date;
        public List<TrackerValue> Values = new List<TrackerValue>();
        public List<TrackerUpdate> History = new List<TrackerUpdate>();

        public string ValueFor(string field)
        {
            var value = Values.Find(entry => entry.FieldId == field);
            return value == null ? "" : value.Value;
        }
    }

    /// <summary>Schema-customizable record tracker linkable to countdown timers.</summary>
    public class TrackerDefinition
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name;
        public string TitleLabel = "Title";
        public string DateLabel = "Date";
        public List<TrackerField> Fields = new List<TrackerField>();
        public List<TrackerStatus> Statuses = new List<TrackerStatus>();
        public List<TrackerRecord> Records = new List<TrackerRecord>();

        public override string ToString() => Name;

        public string StatusName(string id)
        {
            var value = Statuses.Find(item => item.Id == id);
            return value == null ? "" : value.Name;
        }

        public int OpenCount()
        {
            var completed = new HashSet<string>(Statuses.Where(status => status.Complete).Select(status => status.Id));
            return Records.Count(item => !completed.Contains(item.StatusId));
        }

        public static TrackerDefinition Create()
        {
            return new TrackerDefinition
            {
                Statuses = new List<TrackerStatus>
                {
                    new TrackerStatus { Name = "To do" },
                    new TrackerStatus { Name = "In progress" },
                    new TrackerStatus { Name = "Done", Complete = true }
                }
            };
        }

        public bool IsValid()
        {
            if (new[] { Id, Name, TitleLabel, DateLabel }.Any(String.IsNullOrWhiteSpace) ||
                Fields == null || Statuses == null || Statuses.Count == 0 || Records == null)
                return false;

            if (Fields.Any(item => item == null || String.IsNullOrWhiteSpace(item.Name) || String.IsNullOrWhiteSpace(item.Id)) ||
                Statuses.Any(item => item == null || String.IsNullOrWhiteSpace(item.Name) || String.IsNullOrWhiteSpace(item.Id)))
                return false;

            if (Fields.Select(item => item.Id).Distinct().Count() != Fields.Count ||
                Statuses.Select(item => item.Id).Distinct().Count() != Statuses.Count)
                return false;

            var stages = new HashSet<string>(Statuses.Select(status => status.Id));
            return !Records.Any(item => item == null || String.IsNullOrWhiteSpace(item.Id) || String.IsNullOrWhiteSpace(item.Title) ||
                item.Date.Year < 1753 || item.Values == null || item.Values.Any(value => value == null || value.Value == null) ||
                item.History == null || item.History.Any(update => update == null) || !stages.Contains(item.StatusId));
        }
    }

    internal static class TrackerStats
    {
        public static DateTime WeekStart(DateTime date)
        {
            return date.Date.AddDays(-((int)date.DayOfWeek + 6) % 7);
        }

        public static int[] RecentWeeks(IEnumerable<TrackerRecord> records, DateTime today, int weeks)
        {
            var first = WeekStart(today).AddDays(-(weeks - 1) * 7);
            var count = new int[weeks];
            foreach (var item in records)
            {
                if (item.Date.Date < first || item.Date.Date > today.Date)
                    continue;
                count[(item.Date.Date - first).Days / 7]++;
            }
            return count;
        }
    }
}
