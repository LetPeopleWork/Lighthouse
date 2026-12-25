using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Tests.TestDoubles;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class CycleTimeSamplesTest
    {
        private const int AnalysisToReady = 7;

        private const int EndsNowhere = 8;

        private const string ReadyForRelease = "Ready for Release";

        private static readonly int[] TheSlowItem = [12];

        private readonly CycleTimeSamples samples = new(new FakeLighthouseClock(new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero), TimeZoneInfo.Utc));

        [Test]
        public void A_named_Cycle_Time_judges_its_shown_items_against_its_own_baseline()
        {
            List<WorkItem> items =
            [
                Reached(1, analysis: Day(1), ready: Day(2)),
                Reached(2, analysis: Day(3), ready: Day(6)),
                Reached(3, analysis: Day(7), ready: Day(8)),
                Reached(4, analysis: Day(9), ready: Day(12)),
                Reached(11, analysis: Day(13), ready: Day(20)),
                Reached(12, analysis: Day(13), ready: Day(21)),
            ];

            var verdict = samples.BuildCycleTimeOutliers(
                UnitWithNamedCycleTimes(), Day(16), Day(22), AnalysisToReady, ICycleTimeOutlierDefinition.Default, Source(() => items));

            Assert.That(verdict, Is.InstanceOf<OutlierVerdict.Limited>());
            var limited = (OutlierVerdict.Limited)verdict;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(limited.UpperNaturalProcessLimitDays, Is.EqualTo(8.32).Within(0.001));
                Assert.That(limited.OutlierWorkItemIds, Is.EqualTo(TheSlowItem));
            }
        }

        [TestCase(99)]
        [TestCase(EndsNowhere)]
        public void An_unknown_or_invalid_named_Cycle_Time_has_no_limits_whatever_the_outlier_rule_says(int definitionId)
        {
            var verdict = samples.BuildCycleTimeOutliers(
                UnitWithNamedCycleTimes(), Day(16), Day(22), definitionId, new AlwaysLimited(), Source(() => []));

            Assert.That(verdict, Is.InstanceOf<OutlierVerdict.NoLimits>());
        }

        [Test]
        public void An_unknown_named_Cycle_Time_loads_no_items()
        {
            var loads = 0;
            var source = Source(() =>
            {
                loads++;
                return [];
            });

            var sample = samples.NamedCycleTimePopulation(UnitWithNamedCycleTimes(), 99, Day(16), Day(22), source);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sample, Is.Empty);
                Assert.That(loads, Is.Zero);
            }
        }

        private static DateTime Day(int july) => new(2026, 7, july, 9, 0, 0, DateTimeKind.Utc);

        private static CycleTimeItemSource<WorkItem> Source(Func<IReadOnlyCollection<WorkItem>> candidates)
            => new((_, _) => [], candidates, items => [.. items]);

        private static Team UnitWithNamedCycleTimes() => new()
        {
            Id = 1,
            Name = "Leaf unit",
            DoneItemsCutoffDays = 0,
            ProcessBehaviourChartBaselineStartDate = Day(1).Date,
            ProcessBehaviourChartBaselineEndDate = Day(15).Date,
            ToDoStates = ["New"],
            DoingStates = ["Analysis", ReadyForRelease],
            DoneStates = ["Done"],
            CycleTimeDefinitions =
            [
                new CycleTimeDefinition { Id = AnalysisToReady, Name = "Analysis to Ready", StartState = "Analysis", EndState = ReadyForRelease },
                new CycleTimeDefinition { Id = EndsNowhere, Name = "Analysis to Nowhere", StartState = "Analysis", EndState = "Nowhere" },
            ],
        };

        private static WorkItem Reached(int id, DateTime analysis, DateTime ready) => new()
        {
            Id = id,
            State = ReadyForRelease,
            StateCategory = StateCategories.Doing,
            CreatedDate = analysis.AddDays(-1),
            SyncedTransitions =
            [
                new WorkItemStateTransition { WorkItemId = id, FromState = "New", ToState = "Analysis", TransitionedAt = analysis },
                new WorkItemStateTransition { WorkItemId = id, FromState = "Analysis", ToState = ReadyForRelease, TransitionedAt = ready },
            ],
        };

        private sealed class AlwaysLimited : ICycleTimeOutlierDefinition
        {
            public OutlierVerdict Judge(IReadOnlyList<int> baselineCycleTimes, IReadOnlyList<CycleTimeObservation> shown)
                => new OutlierVerdict.Limited(new UpperNaturalProcessLimit(1), []);
        }
    }
}
