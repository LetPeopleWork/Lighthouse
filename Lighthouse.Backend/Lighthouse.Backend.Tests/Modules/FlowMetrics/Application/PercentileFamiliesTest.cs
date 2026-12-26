using System.Globalization;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// What a unit on either level records over time, and where each record is read from: the percentile families, the
    /// Within SLE reader, the process behaviour families, and the Within SLE answer a reader gets for a period. A leaf
    /// unit 3 and an upper unit 3 hold different items, so an answer read from the wrong level or the wrong chart shows.
    /// </summary>
    [TestFixture]
    public class PercentileFamiliesTest
    {
        private UnitWorld world = null!;

        private ServiceProvider services = null!;

        [SetUp]
        public void GiveEachUnitItsItems()
        {
            world = new UnitWorld();
            GiveTheLeafUnitItsItems(world);
            GiveTheUpperUnitItsItems(world);
            services = WiredAsTheProductWiresIt(world);
        }

        [TearDown]
        public void Forget()
        {
            services.Dispose();
            world.Dispose();
        }

        private IProcessBehaviorSnapshotWriter Writer => services.GetRequiredService<IProcessBehaviorSnapshotWriter>();

        private IWithinSleInfoQuery WithinSle => services.GetRequiredService<IWithinSleInfoQuery>();

        private Unit Of(UnitLevel level) => level == UnitLevel.Leaf ? world.LeafUnit : world.UpperUnit;

        [TestCase(UnitLevel.Leaf, "CycleTime 50=3, 70=3, 85=4, 95=4 | WorkItemAge 50=4, 70=11, 85=11, 95=11")]
        [TestCase(UnitLevel.Upper, "CycleTime 50=5, 70=5, 85=6, 95=6 | WorkItemAge 50=8, 70=12, 85=12, 95=12")]
        public void A_unit_records_the_Cycle_Time_and_Work_Item_Age_percentiles_of_its_own_items(UnitLevel level, string expected)
        {
            var families = PercentileFamilies.For(Of(level), world.Get<IUnitMetrics>());

            Assert.That(Written(families, At(3, 1), At(3, 15)), Is.EqualTo(expected));
        }

        [TestCase(UnitLevel.Leaf,
            "CycleTime 50=3, 70=4, 85=4, 95=5 | WorkItemAge 50=4, 70=11, 85=11, 95=11",
            "CycleTime 50=2, 70=2, 85=2, 95=2 | WorkItemAge 50=2, 70=2, 85=6, 95=6",
            "CycleTime 50=3, 70=3, 85=4, 95=4 | WorkItemAge 50=4, 70=11, 85=11, 95=11")]
        [TestCase(UnitLevel.Upper,
            "CycleTime 50=5, 70=6, 85=8, 95=9 | WorkItemAge 50=8, 70=12, 85=12, 95=12",
            "CycleTime 50=3, 70=3, 85=3, 95=3 | WorkItemAge 50=3, 70=5, 85=7, 95=7",
            "CycleTime 50=5, 70=5, 85=5, 95=5 | WorkItemAge 50=8, 70=12, 85=12, 95=12")]
        public void Cycle_Time_is_read_over_the_whole_window_and_Work_Item_Age_as_of_its_last_day(UnitLevel level, string earlierStart, string earlierEnd, string startAmidTheOpenItems)
        {
            var families = PercentileFamilies.For(Of(level), world.Get<IUnitMetrics>());

            using (Assert.EnterMultipleScope())
            {
                // Asked first, so that no answer remembered for the same last day stands in for this one.
                Assert.That(Written(families, At(3, 10), At(3, 15)), Is.EqualTo(startAmidTheOpenItems));
                Assert.That(Written(families, At(2, 14), At(3, 15)), Is.EqualTo(earlierStart));
                Assert.That(Written(families, At(3, 1), At(3, 10)), Is.EqualTo(earlierEnd));
            }
        }

        [TestCase(UnitLevel.Leaf, false, "Throughput/20, WorkItemAge/20, Wip/20, CycleTime/20, Arrivals/20")]
        [TestCase(UnitLevel.Leaf, true, "Throughput/30, WorkItemAge/30, Wip/30, CycleTime/30, Arrivals/30")]
        [TestCase(UnitLevel.Upper, false, "Throughput/90, WorkItemAge/90, Wip/90, CycleTime/90, Arrivals/90, FeatureSize/90")]
        public void A_unit_records_the_process_behaviour_families_of_its_level_over_its_own_lookback(UnitLevel level, bool fixedThroughputDates, string expected)
        {
            world.LeafUnit.ThroughputHistory = 21;
            world.LeafUnit.UseFixedDatesForThroughput = fixedThroughputDates;

            var families = Writer.FamiliesFor(Of(level));

            Assert.That(string.Join(", ", families.Select(family => $"{family.MetricType}/{family.LookbackDays}")), Is.EqualTo(expected));
        }

        [TestCase(UnitLevel.Leaf,
            "Throughput 0 0 1 0 0 0 0 0 0 1 1 1 0 1 0; "
            + "WorkItemAge 1 3 3 5 8 11 14 17 21 19 21 23 27 27 30; "
            + "Wip 1 2 1 2 3 3 3 3 4 4 4 4 4 3 3; "
            + "CycleTime 2 7 3 3 4; "
            + "Arrivals 1 1 0 1 1 0 0 0 1 1 1 1 0 0 0")]
        [TestCase(UnitLevel.Upper,
            "Throughput 0 0 0 0 1 0 0 0 1 0 1 0 1 0 1; "
            + "WorkItemAge 1 3 6 10 11 15 19 24 21 26 26 31 31 35 34; "
            + "Wip 1 2 3 4 3 4 4 5 5 5 5 5 4 4 3; "
            + "CycleTime 3 9 6 5 5; "
            + "Arrivals 1 1 1 1 0 1 0 1 1 0 1 0 0 0 0; "
            + "FeatureSize 11 6 7 20 1")]
        public void Each_process_behaviour_family_reads_its_own_chart(UnitLevel level, string expected)
        {
            var unit = Of(level);
            world.BaselineFromFebruary(unit);

            var charts = Writer.FamiliesFor(unit).Select(family =>
                $"{family.MetricType} {string.Join(" ", family.ReadChart(At(3, 1), At(3, 15), null).DataPoints.Select(point => point.YValue.ToString(CultureInfo.InvariantCulture)))}");

            Assert.That(string.Join("; ", charts), Is.EqualTo(expected));
        }

        [TestCase(UnitLevel.Leaf, 5)]
        [TestCase(UnitLevel.Upper, 6)]
        public void The_day_asked_for_reaches_every_process_behaviour_family(UnitLevel level, int familyCount)
        {
            var unit = Of(level);
            world.BaselineFromFebruary(unit);
            var families = Writer.FamiliesFor(unit);

            var today = families.Select(family => family.ReadChart(At(3, 1), At(3, 15), null).Status);
            var beforeTheBaselineEnded = families.Select(family => family.ReadChart(At(3, 1), At(3, 15), new DateOnly(2026, 2, 20)).Status);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(today, Is.EqualTo(Enumerable.Repeat(BaselineStatus.Ready, familyCount)));
                Assert.That(beforeTheBaselineEnded, Is.EqualTo(Enumerable.Repeat(BaselineStatus.BaselineInvalid, familyCount)));
            }
        }

        [TestCase(UnitLevel.Leaf, "2 3 3 4 7")]
        [TestCase(UnitLevel.Upper, "3 5 5 6 9")]
        public void Within_SLE_reads_the_days_each_item_of_the_unit_took_in_the_instance_time_zone(UnitLevel level, string expected)
        {
            var reader = WithinSleReaderOf(Of(level));

            Assert.That(Written(reader.ReadClosedCycleTimes(At(3, 1), At(3, 15))), Is.EqualTo(expected));
        }

        [TestCase(UnitLevel.Leaf)]
        [TestCase(UnitLevel.Upper)]
        public void Within_SLE_leaves_out_an_item_with_a_Cycle_Time_of_zero(UnitLevel level)
        {
            var finished = new WorkItem { StateCategory = StateCategories.Done, StartedDate = At(3, 2), ClosedDate = At(3, 4) };
            var unfinished = new WorkItem { StateCategory = StateCategories.Doing, StartedDate = At(3, 2) };
            var leafUnitItems = new Mock<ILeafUnitItems>();
            leafUnitItems.Setup(items => items.CycleTimeData(world.LeafUnit, At(3, 1), At(3, 15), null))
                .Returns([new CycleTimeWorkItem(finished, []), new CycleTimeWorkItem(unfinished, [])]);
            leafUnitItems.Setup(items => items.ClosedBetween(world.LeafUnit, At(3, 1), At(3, 15))).Returns([finished, unfinished]);
            var finishedFeature = new Feature { StateCategory = StateCategories.Done, StartedDate = At(3, 2), ClosedDate = At(3, 4) };
            var unfinishedFeature = new Feature { StateCategory = StateCategories.Doing, StartedDate = At(3, 2) };
            var upperUnitItems = new Mock<IUpperUnitItems>();
            upperUnitItems.Setup(items => items.CycleTimeData(world.UpperUnit, At(3, 1), At(3, 15), null))
                .Returns([new CycleTimeFeature(finishedFeature, []), new CycleTimeFeature(unfinishedFeature, [])]);
            upperUnitItems.Setup(items => items.ClosedBetween(world.UpperUnit, At(3, 1), At(3, 15))).Returns([finishedFeature, unfinishedFeature]);

            var reader = WithinSleFamilies.For(Of(level), leafUnitItems.Object, upperUnitItems.Object, world.Clock);

            Assert.That(Written(reader.ReadClosedCycleTimes(At(3, 1), At(3, 15))), Is.EqualTo("3"));
        }

        [TestCase(UnitLevel.Leaf, "2 3 3 4 7", "2 3 3 4 7 13")]
        [TestCase(UnitLevel.Upper, "3 5 5 6 9 13", "3 5 5 6 9 13")]
        public void Within_SLE_of_a_leaf_unit_reads_its_remembered_items_and_of_an_upper_unit_the_items_of_now(
            UnitLevel level, string onceAnItemArrived, string onceTheUnitWasDropped)
        {
            var unit = Of(level);
            var reader = WithinSleReaderOf(unit);
            reader.ReadClosedCycleTimes(At(3, 1), At(3, 15));

            if (level == UnitLevel.Leaf)
            {
                world.AddWorkItem(150, At(3, 1), WayOf(At(3, 1), At(3, 13)));
            }
            else
            {
                world.AddUpperFeatureThatWent(250, At(3, 1), WayOf(At(3, 1), At(3, 13)));
            }

            var arrived = Written(reader.ReadClosedCycleTimes(At(3, 1), At(3, 15)));
            world.Drop(unit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(arrived, Is.EqualTo(onceAnItemArrived));
                Assert.That(Written(reader.ReadClosedCycleTimes(At(3, 1), At(3, 15))), Is.EqualTo(onceTheUnitWasDropped));
            }
        }

        [Test]
        public void Within_SLE_takes_the_target_set_on_the_unit_at_the_time_of_asking([Values] UnitLevel level)
        {
            var unit = Of(level);
            var reader = WithinSleReaderOf(unit);
            var unset = reader.CurrentSle();

            SetTheSle(unit, percentile: 80, days: 2);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unset, Is.Null);
                Assert.That(reader.CurrentSle(), Is.EqualTo(ServiceLevelExpectation.Of(80, 2)));
            }
        }

        [TestCase(UnitLevel.Leaf, 80, 2,
            "Measured 1/5 sle=80/2 share=20 min=5 | Within SLE down: 20% (2026-03-01 – 2026-03-15) after 40% (2026-02-14 – 2026-02-28) -20.0 pts",
            "Measured 2/5 sle=80/2 share=40 min=5 | Within SLE none:  () after  () ")]
        [TestCase(UnitLevel.Upper, 70, 5,
            "Measured 3/5 sle=70/5 share=60 min=5 | Within SLE up: 60% (2026-03-01 – 2026-03-15) after 40% (2026-02-14 – 2026-02-28) +20.0 pts",
            "Measured 2/5 sle=70/5 share=40 min=5 | Within SLE none:  () after  () ")]
        public void The_Within_SLE_answer_sets_each_period_next_to_the_one_of_the_same_length_before_it(
            UnitLevel level, int percentile, int days, string march, string february)
        {
            var unit = Of(level);
            SetTheSle(unit, percentile, days);

            var ofMarch = WithinSle.GetFor(unit, At(3, 1), At(3, 15));
            var ofFebruary = WithinSle.GetFor(unit, At(2, 14), At(2, 28));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Written(ofMarch), Is.EqualTo(march));
                Assert.That(Written(ofFebruary), Is.EqualTo(february));
            }
        }

        [Test]
        public void The_Within_SLE_answer_of_a_unit_without_a_target_has_no_verdict_and_no_trend([Values] UnitLevel level)
        {
            var answer = WithinSle.GetFor(Of(level), At(3, 1), At(3, 15));

            Assert.That(Written(answer), Is.EqualTo("NoSle 0/5 sle=/ share= min=5 | Within SLE none:  () after  () "));
        }

        private WithinSleFamilyReader WithinSleReaderOf(Unit unit)
            => WithinSleFamilies.For(unit, world.Get<ILeafUnitItems>(), world.Get<IUpperUnitItems>(), world.Clock);

        private static void SetTheSle(Unit unit, int percentile, int days)
        {
            unit.ServiceLevelExpectationProbability = percentile;
            unit.ServiceLevelExpectationRange = days;
        }

        /// <summary>
        /// A container of this test's own that resolves the snapshot writer and the Within SLE query by their interfaces,
        /// over the same items, calendar, clock and cache as the rest of the world.
        /// </summary>
        private static ServiceProvider WiredAsTheProductWiresIt(UnitWorld world)
            => new ServiceCollection()
                .AddLogging()
                .AddSingleton(world.Get<IWorkItemRepository>())
                .AddSingleton(world.Get<IWorkItemStateTransitionRepository>())
                .AddSingleton(world.Get<IFeatureRepository>())
                .AddSingleton(world.Get<IFeatureStateTransitionRepository>())
                .AddSingleton(world.Get<ItemSizes>())
                .AddSingleton(world.Get<IBlackoutPeriodService>())
                .AddSingleton(world.Get<UnitMetricsCaches>())
                .AddSingleton(world.Get<ILighthouseClock>())
                .AddSingleton(world.Get<IThroughputFilter>())
                .AddSingleton(world.Get<IHowManyForecaster>())
                .AddSingleton(world.Get<ITeamForecastWindow>())
                .AddSingleton(new Mock<IProcessBehaviorSnapshotRepository>(MockBehavior.Strict).Object)
                .AddScoped<IProcessBehaviorSnapshotWriter, ProcessBehaviorSnapshotWriter>()
                .AddScoped<IWithinSleInfoQuery, WithinSleInfoQuery>()
                .AddMetricsServices()
                .BuildServiceProvider();

        private static void GiveTheLeafUnitItsItems(UnitWorld world)
        {
            (int Id, DateTime Started, DateTime? Closed)[] items =
            [
                (100, At(2, 12), At(2, 13)),
                (101, At(2, 16), At(2, 17)),
                (102, At(2, 18), At(2, 21)),
                (103, At(2, 20), At(2, 20)),
                (104, At(2, 23), At(2, 27)),
                (105, At(2, 24), At(2, 26)),
                (106, At(3, 2), At(3, 3)),
                (107, At(3, 4), At(3, 10)),
                (108, At(3, 9), At(3, 10, 23, 30)),
                (109, At(3, 10), At(3, 12)),
                (110, At(3, 11), At(3, 14)),
                (111, At(3, 5), null),
                (112, At(3, 12), null),
                (113, At(3, 1), null),
            ];

            foreach (var (id, started, closed) in items)
            {
                world.AddWorkItem(id, started, WayOf(started, closed));
            }
        }

        private static void GiveTheUpperUnitItsItems(UnitWorld world)
        {
            var childrenOwner = new Team { Id = 4, Name = "Leaf unit 4" };
            (int Id, DateTime Started, DateTime? Closed, int Size)[] items =
            [
                (200, At(2, 12), At(2, 13), 10),
                (201, At(2, 15), At(2, 20), 3),
                (202, At(2, 17), At(2, 24), 5),
                (203, At(2, 18), At(2, 27), 2),
                (204, At(2, 21), At(2, 22), 8),
                (205, At(2, 25), At(2, 28), 4),
                (206, At(3, 1), At(3, 9), 6),
                (207, At(3, 3), At(3, 5), 11),
                (208, At(3, 6), At(3, 10, 23, 30), 7),
                (209, At(3, 9), At(3, 13), 20),
                (210, At(3, 11), At(3, 15), 1),
                (211, At(3, 2), null, 9),
                (212, At(3, 4), null, 13),
                (213, At(3, 8), null, 17),
            ];

            foreach (var (id, started, closed, size) in items)
            {
                world.AddUpperFeatureThatWent(id, started, WayOf(started, closed)).AddOrUpdateWorkForTeam(childrenOwner, 0, size);
            }
        }

        private static (string State, DateTime At)[] WayOf(DateTime started, DateTime? closed)
            => closed is { } end ? [("Build", started), ("Closed", end)] : [("Build", started)];

        private static DateTime At(int month, int day, int hour = 9, int minute = 0) => UnitWorld.At(month, day, hour, minute);

        private static string Written(IEnumerable<PercentileFamilyReader> families, DateTime windowStart, DateTime windowEnd)
            => string.Join(" | ", families.Select(family =>
                $"{family.MetricType} {string.Join(", ", family.ReadPercentiles(windowStart, windowEnd).Select(value => $"{value.Percentile}={value.Value}"))}"));

        private static string Written(IReadOnlyList<int>? days) => days is null ? "not kept" : string.Join(" ", days.Order());

        private static string Written(WithinSleInfoDto answer)
        {
            var trend = answer.Comparison;

            return string.Create(CultureInfo.InvariantCulture,
                $"{answer.Verdict} {answer.WithinCount}/{answer.ClosedCount} sle={answer.SlePercentile}/{answer.SleDays} share={answer.SharePercent} min={answer.MinimumClosed} | {trend.MetricLabel} {trend.Direction}: {trend.CurrentValue} ({trend.CurrentLabel}) after {trend.PreviousValue} ({trend.PreviousLabel}) {trend.PercentageDelta}");
        }
    }
}
