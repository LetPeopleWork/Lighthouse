using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.Persistence;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.PercentilesOverTime
{
    /// <summary>
    /// What a unit reads back of the days recorded for it: its own dated limits per metric family and its own
    /// percentiles, on a real SQLite file with no web host. Every other family, a neighbour and both levels hold
    /// rows on the same days, so a read that ignores any of them answers with the wrong numbers.
    /// </summary>
    [TestFixture]
    public class RecordedLimitsAtThePortTest
    {
        private static readonly DateOnly FirstDay = new(2026, 9, 1);

        private static readonly DateOnly SecondDay = new(2026, 9, 8);

        private static readonly DateOnly ThirdDay = new(2026, 9, 15);

        private static readonly ProcessBehaviorMetricType[] FamiliesEveryLevelRecords =
        [
            ProcessBehaviorMetricType.Throughput,
            ProcessBehaviorMetricType.WorkItemAge,
            ProcessBehaviorMetricType.Wip,
            ProcessBehaviorMetricType.CycleTime,
            ProcessBehaviorMetricType.Arrivals,
        ];

        private ServicePortHarness harness = null!;

        public enum Level
        {
            Leaf,
            Upper,
        }

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            harness = new ServicePortHarness(Register);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase()
        {
            harness.Dispose();
        }

        [TestCase(Level.Leaf, ProcessBehaviorMetricType.Throughput, 100)]
        [TestCase(Level.Leaf, ProcessBehaviorMetricType.WorkItemAge, 200)]
        [TestCase(Level.Leaf, ProcessBehaviorMetricType.Wip, 300)]
        [TestCase(Level.Leaf, ProcessBehaviorMetricType.CycleTime, 400)]
        [TestCase(Level.Leaf, ProcessBehaviorMetricType.Arrivals, 500)]
        [TestCase(Level.Upper, ProcessBehaviorMetricType.Throughput, 100)]
        [TestCase(Level.Upper, ProcessBehaviorMetricType.WorkItemAge, 200)]
        [TestCase(Level.Upper, ProcessBehaviorMetricType.Wip, 300)]
        [TestCase(Level.Upper, ProcessBehaviorMetricType.CycleTime, 400)]
        [TestCase(Level.Upper, ProcessBehaviorMetricType.Arrivals, 500)]
        [TestCase(Level.Upper, ProcessBehaviorMetricType.FeatureSize, 600)]
        public async Task A_unit_reads_its_own_dated_limits_of_the_family_it_asks_for(Level level, ProcessBehaviorMetricType family, int upperLimitOfTheFirstDay)
        {
            var unit = await GivenAUnit(level);
            var neighbour = await GivenAUnit(level);
            await GivenLimitsOfEveryFamily(unit, extraSpread: 0);
            await GivenLimitsOfEveryFamily(neighbour, extraSpread: 7_000);

            var read = WhatIsReadOfTheLimits(unit, family);

            var upper = upperLimitOfTheFirstDay;
            (DateOnly, int, int, int)[] expected =
            [
                (FirstDay, upper + 12, upper + 7, upper + 2),
                (SecondDay, upper + 13, upper + 8, upper + 3),
                (ThirdDay, upper + 14, upper + 9, upper + 4),
            ];
            Assert.That(read, Is.EqualTo(expected).AsCollection,
                "WHAT: the dated limits are not the ones recorded for this unit and family, oldest first. WHY: the chart plots them as read. HOW: read by unit, level and family, ordered by day.");
        }

        [TestCase(Level.Leaf)]
        [TestCase(Level.Upper)]
        public async Task A_unit_with_nothing_recorded_reads_no_days_rather_than_a_neighbours(Level level)
        {
            var fresh = await GivenAUnit(level);
            await GivenLimitsOfEveryFamily(await GivenAUnit(level), extraSpread: 0);

            Assert.That(WhatIsReadOfTheLimits(fresh, ProcessBehaviorMetricType.Throughput), Is.Empty);
        }

        [Test]
        public async Task A_leaf_unit_asking_for_feature_size_reads_no_days()
        {
            var leafUnit = await GivenAUnit(Level.Leaf);
            await GivenLimitsOfEveryFamily(leafUnit, extraSpread: 0);
            await GivenLimitsOfEveryFamily(await GivenAUnit(Level.Upper), extraSpread: 0);

            Assert.That(WhatIsReadOfTheLimits(leafUnit, ProcessBehaviorMetricType.FeatureSize), Is.Empty,
                "Nothing records Feature Size for a leaf unit, so it reads an empty series and no upper unit's days.");
        }

        [TestCase(Level.Leaf)]
        [TestCase(Level.Upper)]
        public async Task A_unit_reads_its_recorded_percentiles_unchanged_beside_its_recorded_limits(Level level)
        {
            var unit = await GivenAUnit(level);
            await GivenLimitsOfEveryFamily(unit, extraSpread: 0);
            await GivenPercentiles(unit, MetricType.CycleTime, 30, (SecondDay, 5, 7, 9, 12), (FirstDay, 4, 5, 7, 10));

            var read = WhatIsReadOfThePercentiles(unit, MetricType.CycleTime, 30);

            (DateOnly, MetricType, int, int, int, int)[] expected =
            [
                (FirstDay, MetricType.CycleTime, 4, 5, 7, 10),
                (SecondDay, MetricType.CycleTime, 5, 7, 9, 12),
            ];
            Assert.That(read, Is.EqualTo(expected).AsCollection);
        }

        [TestCase(Level.Leaf)]
        [TestCase(Level.Upper)]
        public async Task A_unit_reads_its_one_series_of_recorded_Work_Item_Ages_whatever_horizon_it_asks_for(Level level)
        {
            const int horizonAnAgeIsRecordedUnder = 0;
            var unit = await GivenAUnit(level);
            await GivenPercentiles(unit, MetricType.CycleTime, 30, (FirstDay, 4, 5, 7, 10));
            await GivenPercentiles(unit, MetricType.WorkItemAge, horizonAnAgeIsRecordedUnder, (SecondDay, 12, 16, 21, 28), (FirstDay, 10, 14, 18, 24));

            var withoutAHorizon = WhatIsReadOfThePercentiles(unit, MetricType.WorkItemAge, null);
            var withTheHorizonOfACycleTime = WhatIsReadOfThePercentiles(unit, MetricType.WorkItemAge, 30);
            var cycleTimes = WhatIsReadOfThePercentiles(unit, MetricType.CycleTime, 30);

            (DateOnly, MetricType, int, int, int, int)[] ages =
            [
                (FirstDay, MetricType.WorkItemAge, 10, 14, 18, 24),
                (SecondDay, MetricType.WorkItemAge, 12, 16, 21, 28),
            ];
            using (Assert.EnterMultipleScope())
            {
                Assert.That(withoutAHorizon, Is.EqualTo(ages).AsCollection);
                Assert.That(withTheHorizonOfACycleTime, Is.EqualTo(ages).AsCollection, "An age has no horizon, so the one asked for changes nothing.");
                Assert.That(string.Join(", ", cycleTimes.Select(day => day.P50)), Is.EqualTo("4"), "The ages recorded beside them are no Cycle Times.");
            }
        }

        private static void Register(IServiceCollection services)
        {
            services.AddSingleton(Mock.Of<IOverTimeGapReconciler>());
            services.AddSingleton(Mock.Of<IWithinSleOverTimeSeriesQuery>());
            services.AddScoped<PercentilesOverTimeSnapshotRepository>();
            services.AddScoped<IPercentilesOverTimeSnapshotRepository>(provider => provider.GetRequiredService<PercentilesOverTimeSnapshotRepository>());
            services.AddScoped<ProcessBehaviorSnapshotRepository>();
            services.AddScoped<IProcessBehaviorSnapshotRepository>(provider => provider.GetRequiredService<ProcessBehaviorSnapshotRepository>());
            services.AddScoped<PercentilesOverTimeSeriesQuery>();
            services.AddScoped<IPercentilesOverTimeSeriesQuery, GapAskingPercentilesOverTimeSeriesQuery>();
            services.AddScoped<ProcessBehaviorSeriesQuery>();
            services.AddScoped<IProcessBehaviorSeriesQuery, GapAskingProcessBehaviorSeriesQuery>();
            services.AddScoped<IOverTimeHistory, OverTimeHistory>();
        }

        private List<(DateOnly, int, int, int)> WhatIsReadOfTheLimits(UnitId unit, ProcessBehaviorMetricType family)
        {
            using var scope = harness.NewScope();
            var answer = scope.ServiceProvider.GetRequiredService<IOverTimeHistory>().ProcessBehavior(unit, family, null, null);

            return answer.Match(
                refused => throw new AssertionException($"The read was refused: {refused}"),
                () => throw new AssertionException("The unit was not found."),
                recorded => recorded.Select(day => (day.RecordedAt, day.Unpl, day.Average, day.Lnpl)).ToList());
        }

        private List<(DateOnly Day, MetricType Family, int P50, int P70, int P85, int P95)> WhatIsReadOfThePercentiles(UnitId unit, MetricType family, int? horizon)
        {
            using var scope = harness.NewScope();
            var answer = scope.ServiceProvider.GetRequiredService<IOverTimeHistory>().Percentiles(unit, family, horizon, null, null);

            return answer.Match(
                refused => throw new AssertionException($"The read was refused: {refused}"),
                () => throw new AssertionException("The unit was not found."),
                recorded => recorded.Select(day => (day.RecordedAt, day.MetricType, day.P50, day.P70, day.P85, day.P95)).ToList());
        }

        private async Task<UnitId> GivenAUnit(Level level)
        {
            using var scope = harness.NewScope();
            var connection = new WorkTrackingSystemConnection { Name = $"Tracker {Guid.NewGuid():N}", WorkTrackingSystem = WorkTrackingSystems.Jira };

            if (level == Level.Leaf)
            {
                var units = scope.ServiceProvider.GetRequiredService<TeamRepository>();
                var leafUnit = new Team { Name = $"Leaf {Guid.NewGuid():N}", StoredOn = connection };
                units.Add(leafUnit);
                await units.Save();
                return UnitId.ForTeam(leafUnit.Id);
            }

            var upperUnits = scope.ServiceProvider.GetRequiredService<PortfolioRepository>();
            var upperUnit = new Portfolio { Name = $"Upper {Guid.NewGuid():N}", StoredOn = connection };
            upperUnits.Add(upperUnit);
            await upperUnits.Save();
            return UnitId.ForPortfolio(upperUnit.Id);
        }

        /// <summary>Stored newest first, so the order read back cannot be the order of writing.</summary>
        private async Task GivenLimitsOfEveryFamily(UnitId unit, int extraSpread)
        {
            using var scope = harness.NewScope();
            var repository = scope.ServiceProvider.GetRequiredService<ProcessBehaviorSnapshotRepository>();
            ProcessBehaviorMetricType[] families = unit.IsTeam
                ? FamiliesEveryLevelRecords
                : [.. FamiliesEveryLevelRecords, ProcessBehaviorMetricType.FeatureSize];
            (DateOnly Day, int Index)[] newestFirst = [(ThirdDay, 2), (SecondDay, 1), (FirstDay, 0)];

            foreach (var family in families)
            {
                var spread = (((int)family + 1) * 100) + extraSpread;
                foreach (var (day, index) in newestFirst)
                {
                    repository.Add(new ProcessBehaviorSnapshot
                    {
                        OwnerId = unit.Number,
                        OwnerType = unit.IsTeam ? OwnerType.Team : OwnerType.Portfolio,
                        RecordedAt = day,
                        MetricType = family,
                        Unpl = spread + 12 + index,
                        Average = spread + 7 + index,
                        Lnpl = spread + 2 + index,
                    });
                }
            }

            await repository.Save();
        }

        private async Task GivenPercentiles(UnitId unit, MetricType family, int horizon, params (DateOnly Day, int P50, int P70, int P85, int P95)[] days)
        {
            using var scope = harness.NewScope();
            var repository = scope.ServiceProvider.GetRequiredService<PercentilesOverTimeSnapshotRepository>();

            foreach (var day in days)
            {
                repository.Add(new PercentilesOverTimeSnapshot
                {
                    OwnerId = unit.Number,
                    OwnerType = unit.IsTeam ? OwnerType.Team : OwnerType.Portfolio,
                    RecordedAt = day.Day,
                    MetricType = family,
                    Horizon = horizon,
                    P50 = day.P50,
                    P70 = day.P70,
                    P85 = day.P85,
                    P95 = day.P95,
                });
            }

            await repository.Save();
        }
    }
}
