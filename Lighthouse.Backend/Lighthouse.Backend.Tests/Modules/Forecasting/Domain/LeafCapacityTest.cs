using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Domain;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Domain
{
    /// <summary>A Team's capacity takes every value it is given, carries a stored Feature WIP below 1 over as 1, and always writes the old auto-adjust off.</summary>
    [TestFixture]
    public class LeafCapacityTest
    {
        private const string AFilter = "{\"rules\":[]}";

        private static readonly DateTime TheStart = new(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime TheEnd = new(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc);

        private static FeatureWip Accepted(int featureWip) => ((FeatureWipRequest.Accepted)FeatureWip.Requested(featureWip)).FeatureWip;

        private static Team ATeamWhoseColumnsHold(int featureWip) => new()
        {
            Id = 12,
            FeatureWIP = featureWip,
            AutomaticallyAdjustFeatureWIP = true,
            UseFixedDatesForThroughput = true,
            ThroughputHistory = 45,
            ThroughputHistoryStartDate = TheStart,
            ThroughputHistoryEndDate = TheEnd,
            ForecastFilterRuleSetJson = AFilter,
        };

        private static void AssertHolds(LeafCapacity capacity, int featureWip, bool useFixedDates, int days, DateTime? start, DateTime? end, string? filter)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(capacity.FeatureWip, Is.EqualTo(featureWip));
                Assert.That(capacity.AutomaticallyAdjustFeatureWip, Is.False);
                Assert.That(capacity.UseFixedDatesForThroughput, Is.EqualTo(useFixedDates));
                Assert.That(capacity.ThroughputHistoryDays, Is.EqualTo(days));
                Assert.That(capacity.ThroughputHistoryStartDate, Is.EqualTo(start));
                Assert.That(capacity.ThroughputHistoryEndDate, Is.EqualTo(end));
                Assert.That(capacity.ForecastFilterRuleSetJson, Is.EqualTo(filter));
            }
        }

        [Test]
        public void A_capacity_created_for_a_Team_id_holds_every_value_it_was_given()
        {
            var capacity = LeafCapacity.Create(7, Accepted(3), true, 30, TheStart, TheEnd, AFilter);

            Assert.That(capacity.TeamId, Is.EqualTo(7));
            AssertHolds(capacity, 3, true, 30, TheStart, TheEnd, AFilter);
        }

        [Test]
        public void A_capacity_created_for_a_new_Team_is_bound_to_it_and_holds_every_value_it_was_given()
        {
            var team = new Team();

            var capacity = LeafCapacity.CreateForNewTeam(team, Accepted(2), false, 60, null, null, null);

            Assert.That(capacity.Team, Is.SameAs(team));
            AssertHolds(capacity, 2, false, 60, null, null, null);
        }

        [TestCase(0, 1)]
        [TestCase(-2, 1)]
        [TestCase(4, 4)]
        public void A_capacity_copied_from_a_Teams_columns_holds_them_with_a_Feature_WIP_of_at_least_1(int inTheColumn, int expected)
        {
            var capacity = LeafCapacity.CopiedFrom(ATeamWhoseColumnsHold(inTheColumn));

            Assert.That(capacity.TeamId, Is.EqualTo(12));
            AssertHolds(capacity, expected, true, 45, TheStart, TheEnd, AFilter);
        }

        [TestCase(0, 1)]
        [TestCase(5, 5)]
        public void A_capacity_taking_a_Teams_columns_holds_them_with_a_Feature_WIP_of_at_least_1(int inTheColumn, int expected)
        {
            var capacity = LeafCapacity.Create(12, Accepted(9), false, 10, null, null, null);

            capacity.TakeTheColumnsOf(ATeamWhoseColumnsHold(inTheColumn));

            AssertHolds(capacity, expected, true, 45, TheStart, TheEnd, AFilter);
        }

        [Test]
        public void Taking_new_values_replaces_every_value_held()
        {
            var capacity = LeafCapacity.Create(12, Accepted(9), true, 10, TheStart, TheEnd, AFilter);

            capacity.Take(Accepted(2), false, 20, null, null, null);

            AssertHolds(capacity, 2, false, 20, null, null, null);
        }
    }
}
