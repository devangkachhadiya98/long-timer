using System;
using System.Linq;
using Xunit;

namespace LongTimer.Core.Tests
{
    public class MilestoneTests
    {
        [Fact]
        public void LongDuration_UsesWholeDayCheckpointsAndExactBoundaries()
        {
            var plan = new CountdownMilestones(TimeSpan.FromDays(102));
            Assert.Equal(new[] { TimeSpan.FromDays(90), TimeSpan.FromDays(45), TimeSpan.FromDays(21), TimeSpan.Zero }, plan.Checkpoints);
            Assert.Equal(0, plan.NextIndex(TimeSpan.FromDays(91)));
            Assert.Equal(1, plan.NextIndex(TimeSpan.FromDays(90)));
            Assert.Equal(0, plan.Position(TimeSpan.FromDays(102)));
            Assert.Equal(1, plan.Position(TimeSpan.Zero));
            Assert.Equal(-1, plan.NextIndex(TimeSpan.Zero));
        }

        [Fact]
        public void ShortMinimumAndMaximumDurations_ProduceOrderedCheckpointsAndNames()
        {
            var shortPlan = new CountdownMilestones(TimeSpan.FromMinutes(25));
            Assert.Equal(4, shortPlan.Checkpoints.Length);
            Assert.Equal(TimeSpan.FromMinutes(20), shortPlan.Checkpoints[0]);
            Assert.Equal(TimeSpan.FromMinutes(5), shortPlan.Checkpoints[2]);

            var minimumPlan = new CountdownMilestones(TimeSpan.FromSeconds(1));
            Assert.Equal(new[] { TimeSpan.Zero }, minimumPlan.Checkpoints);
            Assert.Equal(0, minimumPlan.NextIndex(TimeSpan.FromSeconds(1)));

            var maximumPlan = new CountdownMilestones(Countdown.Maximum);
            Assert.Equal(4, maximumPlan.Checkpoints.Length);
            Assert.True(maximumPlan.Checkpoints.Zip(maximumPlan.Checkpoints.Skip(1), (a, b) => a > b).All(ordered => ordered));

            Assert.Equal("1 day left", CountdownMilestones.Name(TimeSpan.FromDays(1), false));
            Assert.Equal("2 hours left", CountdownMilestones.Name(TimeSpan.FromHours(2), false));
        }
    }
}
