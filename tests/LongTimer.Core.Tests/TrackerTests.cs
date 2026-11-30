using System;
using Xunit;

namespace LongTimer.Core.Tests
{
    public class TrackerTests
    {
        [Fact]
        public void TrackerDefinition_ValidatesIdsFieldsStatusesAndOpenCounts()
        {
            var tracker = TrackerDefinition.Create();
            tracker.Name = "Project tasks";
            var priority = new TrackerField { Name = "Priority", Type = TrackerFieldType.Text };
            tracker.Fields.Add(priority);

            var open = new TrackerRecord { Title = "Write tests", Date = new DateTime(2026, 11, 23), StatusId = tracker.Statuses[0].Id };
            open.Values.Add(new TrackerValue { FieldId = priority.Id, Value = "High" });
            var done = new TrackerRecord { Title = "Setup repo", Date = new DateTime(2026, 11, 22), StatusId = tracker.Statuses[2].Id };
            tracker.Records.Add(open);
            tracker.Records.Add(done);

            Assert.True(tracker.IsValid());
            Assert.Equal(1, tracker.OpenCount());
            Assert.Equal("High", open.ValueFor(priority.Id));
            Assert.Equal("", done.ValueFor(priority.Id));
            Assert.Equal("Done", tracker.StatusName(tracker.Statuses[2].Id));
        }

        [Fact]
        public void TrackerStats_RecentWeeks_BucketsDatesByIsoMondayStart()
        {
            var monday = new DateTime(2026, 11, 23);
            var records = new[] {
    new TrackerRecord { Title = "A", Date = monday },
    new TrackerRecord { Title = "B", Date = monday.AddDays(-8) },
    new TrackerRecord { Title = "C", Date = monday.AddDays(7) }
   };

            Assert.Equal(new[] { 1, 0, 1 }, TrackerStats.RecentWeeks(records, monday.AddDays(3), 3));
        }
    }
}
