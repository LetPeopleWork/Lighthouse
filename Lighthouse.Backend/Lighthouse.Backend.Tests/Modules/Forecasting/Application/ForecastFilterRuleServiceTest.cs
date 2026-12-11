using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.API;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WorkItemRules;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    /// <summary>The forecast filter a Team's stored rules give, on an instance that may use premium features.</summary>
    [TestFixture]
    public class ForecastFilterRuleServiceTest
    {
        private static ForecastFilterRuleService Subject()
            => new(new RuleEvaluator<WorkItem>(), new WorkItemFieldProvider(), Mock.Of<ILicenseService>(license => license.CanUsePremiumFeatures()), LeafCapacityFromTheTeam.OfNoTeam);

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void No_stored_rules_mean_no_filter(string? storedRuleSetJson)
        {
            var throughput = RunChartDataGenerator.GenerateThroughput([1, 0, 2]);

            var filtered = Subject().Filter(throughput, storedRuleSetJson, ThroughputFilterMode.RespectTeamSetting);

            Assert.That(filtered, Is.EqualTo(new FilteredThroughput(throughput, false, null)));
        }

        private static readonly string BugsAreLeftOut = WorkItemRuleSetJson.Serialize(new WorkItemRuleSet
        {
            Conditions = [new WorkItemRuleCondition { FieldKey = "workitem.type", Operator = "equals", Value = "Bug" }]
        });

        private static WorkItem AnItem(int id, string type) => new() { Id = id, ReferenceId = $"ITEM-{id}", Type = type, Name = $"Item {id}" };

        private static Throughput FinishedOnDays(params WorkItem[][] itemsPerDay)
            => new([.. itemsPerDay.Select(IReadOnlyList<WorkItemBase> (items) => items)]);

        [Test]
        public void Items_the_rules_match_are_left_out_and_the_summary_counts_them()
        {
            var bug = AnItem(1, "Bug");
            var anotherBug = AnItem(2, "Bug");
            var story = AnItem(3, "User Story");

            var filtered = Subject().Filter(FinishedOnDays([bug, story], [anotherBug]), BugsAreLeftOut, ThroughputFilterMode.RespectTeamSetting);

            Assert.That(filtered, Is.EqualTo(new FilteredThroughput(FinishedOnDays([story], []), true, "Excluded 2 work items via team forecast filter")));
        }

        [Test]
        public void A_single_item_left_out_is_counted_in_the_singular()
        {
            var story = AnItem(3, "User Story");

            var filtered = Subject().Filter(FinishedOnDays([AnItem(1, "Bug"), story]), BugsAreLeftOut, ThroughputFilterMode.RespectTeamSetting);

            Assert.That(filtered.ExcludedSummary, Is.EqualTo("Excluded 1 work item via team forecast filter"));
        }

        [Test]
        public void Rules_over_days_nothing_finished_on_still_apply_and_leave_out_nothing()
        {
            var throughput = FinishedOnDays([], []);

            var filtered = Subject().Filter(throughput, BugsAreLeftOut, ThroughputFilterMode.RespectTeamSetting);

            Assert.That(filtered, Is.EqualTo(new FilteredThroughput(throughput, true, "Excluded 0 work items via team forecast filter")));
        }

        [Test]
        public void Rules_that_would_leave_out_everything_finished_are_not_applied_and_say_so()
        {
            var throughput = FinishedOnDays([AnItem(1, "Bug")]);

            var filtered = Subject().Filter(throughput, BugsAreLeftOut, ThroughputFilterMode.RespectTeamSetting);

            Assert.That(filtered, Is.EqualTo(new FilteredThroughput(throughput, false, "Filter excluded all throughput; showing unfiltered forecast")));
        }

        [Test]
        public void A_Team_without_stored_rules_has_nothing_to_edit()
        {
            var stored = Subject().GetStoredRuleSetJsonForEditing(null, null);

            Assert.That(stored, Is.Null);
        }

        [Test]
        public void Rules_on_fields_the_connection_knows_are_valid_and_rules_on_others_are_not()
        {
            var connection = new WorkTrackingSystemConnection { Name = "Connection" };
            var known = new WorkItemRuleSet { Conditions = [new WorkItemRuleCondition { FieldKey = "workitem.type", Operator = "equals", Value = "Bug" }] };
            var unknown = new WorkItemRuleSet { Conditions = [new WorkItemRuleCondition { FieldKey = "additionalField.99", Operator = "equals", Value = "Yes" }] };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Subject().ValidateRuleSet(known, connection), Is.True);
                Assert.That(Subject().ValidateRuleSet(unknown, connection), Is.False);
            }
        }
    }
}
