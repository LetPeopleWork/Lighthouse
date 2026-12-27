using System.Globalization;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class UnitSizeMetricsTest
    {
        private UnitWorld world = null!;

        [SetUp]
        public void GiveEachUnitItsItems()
        {
            world = new UnitWorld();
            GiveTheUnitsTheirItems(world);
        }

        [TearDown]
        public void Forget() => world.Dispose();

        private IUnitSizeMetrics Sizes => world.Get<IUnitSizeMetrics>();

        [Test]
        public void A_leaf_unit_counts_its_own_share_of_the_items_it_finished_in_each_period()
        {
            var march = Sizes.Percentiles(world.LeafUnit, At(3, 1), At(3, 15));
            var february = Sizes.Percentiles(world.LeafUnit, At(2, 14), At(2, 28));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Written(march), Is.EqualTo("50=3, 70=3, 85=9, 95=9"), "Items sized by the default and items without work of this unit are left out.");
                Assert.That(Written(february), Is.EqualTo("50=13, 70=13, 85=13, 95=13"));
            }
        }

        [Test]
        public void An_upper_unit_counts_the_whole_item_in_each_period_and_leaves_out_items_without_work()
        {
            var march = Sizes.Percentiles(world.UpperUnit, At(3, 1), At(3, 15));
            var february = Sizes.Percentiles(world.UpperUnit, At(2, 14), At(2, 28));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Written(march), Is.EqualTo("50=6, 70=11, 85=11, 95=11"));
                Assert.That(Written(february), Is.EqualTo("50=2, 70=2, 85=2, 95=2"));
            }
        }

        [Test]
        public void The_comparison_of_each_unit_sets_a_period_next_to_the_one_right_before_it()
        {
            var leafUnit = Sizes.PercentilesComparison(world.LeafUnit, At(3, 1), At(3, 15));
            var upperUnit = Sizes.PercentilesComparison(world.UpperUnit, At(3, 1), At(3, 15));
            var upperUnitLaterPeriod = Sizes.PercentilesComparison(world.UpperUnit, At(3, 9), At(3, 15));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Written(leafUnit), Is.EqualTo("50=3, 70=3, 85=9, 95=9 | down from 13 13 13 13"));
                Assert.That(Written(upperUnit), Is.EqualTo("50=6, 70=11, 85=11, 95=11 | up from 2 2 2 2"));
                Assert.That(Written(upperUnitLaterPeriod), Is.EqualTo("50=6, 70=6, 85=6, 95=6 | down from 11 11 11 11"));
            }
        }

        [Test]
        public void A_period_without_any_sized_item_has_no_percentiles_and_no_trend([Values] UnitLevel level)
        {
            Unit unit = level == UnitLevel.Leaf ? world.LeafUnit : world.UpperUnit;

            var comparison = Sizes.PercentilesComparison(unit, At(1, 1), At(1, 15));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Sizes.Percentiles(unit, At(1, 1), At(1, 15)), Is.Empty);
                Assert.That(comparison.Percentiles, Is.Empty);
                Assert.That(comparison.Comparison.Direction, Is.EqualTo("none"));
                Assert.That(comparison.Comparison.MetricLabel, Is.EqualTo("Feature Size Percentiles"));
            }
        }

        [Test]
        public void The_sizes_of_a_leaf_unit_are_read_anew_on_every_question()
        {
            var before = (Written(Sizes.Percentiles(world.LeafUnit, At(3, 1), At(3, 15))), Written(Sizes.PercentilesComparison(world.LeafUnit, At(3, 1), At(3, 15))));

            world.AddLeafFeature(120, own: 40, others: 0, StateCategories.Done, At(3, 13));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(before.Item1, Is.EqualTo("50=3, 70=3, 85=9, 95=9"));
                Assert.That(Written(Sizes.Percentiles(world.LeafUnit, At(3, 1), At(3, 15))), Is.EqualTo("50=3, 70=9, 85=21, 95=21"));
                Assert.That(Written(Sizes.PercentilesComparison(world.LeafUnit, At(3, 1), At(3, 15))), Is.EqualTo("50=3, 70=9, 85=21, 95=21 | down from 13 13 13 13"));
            }
        }

        [Test]
        public void The_sizes_of_an_upper_unit_are_remembered_until_the_unit_is_dropped()
        {
            string Percentiles() => Written(Sizes.Percentiles(world.UpperUnit, At(3, 1), At(3, 15)));
            string Comparison() => Written(Sizes.PercentilesComparison(world.UpperUnit, At(3, 1), At(3, 15)));
            var before = (Percentiles(), Comparison());

            world.AddUpperFeature(220, size: 40, StateCategories.Done, At(3, 12));
            var remembered = (Percentiles(), Comparison());
            world.Drop(world.UpperUnit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(before.Item1, Is.EqualTo("50=6, 70=11, 85=11, 95=11"));
                Assert.That(remembered, Is.EqualTo(before));
                Assert.That(Percentiles(), Is.EqualTo("50=11, 70=11, 85=20, 95=20"));
                Assert.That(Comparison(), Is.EqualTo("50=11, 70=11, 85=20, 95=20 | up from 2 2 2 2"));
            }
        }

        [Test]
        public void A_leaf_unit_never_sees_the_sizes_remembered_for_the_upper_unit_with_its_number()
        {
            var upperUnit = Sizes.Percentiles(world.UpperUnit, At(3, 1), At(3, 15));
            var leafUnit = Sizes.Percentiles(world.LeafUnit, At(3, 1), At(3, 15));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(world.LeafUnit.Id, Is.EqualTo(world.UpperUnit.Id));
                Assert.That(Written(upperUnit), Is.EqualTo("50=6, 70=11, 85=11, 95=11"));
                Assert.That(Written(leafUnit), Is.EqualTo("50=3, 70=3, 85=9, 95=9"));
            }
        }

        [TestCase(UnitLevel.Leaf, "101, 102, 106, 107, 108, 109", "105, 106, 107")]
        [TestCase(UnitLevel.Upper, "201, 202, 203, 204, 206, 207", "205, 206, 207, 208")]
        public void The_size_chart_shows_the_items_closed_in_the_period_and_every_open_item(UnitLevel level, string inMarch, string inFebruary)
        {
            Unit unit = level == UnitLevel.Leaf ? world.LeafUnit : world.UpperUnit;
            var march = Sizes.ForSizeChart(unit, At(3, 1), At(3, 15));
            var february = Sizes.ForSizeChart(unit, At(2, 14), At(2, 28));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Ids(march), Is.EqualTo(inMarch));
                Assert.That(Ids(february), Is.EqualTo(inFebruary));
            }
        }

        [Test]
        public void The_size_chart_of_an_upper_unit_without_Features_is_empty()
        {
            var chart = Sizes.ForSizeChart(new Portfolio { Id = 9, Name = "Upper unit 9" }, At(3, 1), At(3, 15));

            Assert.That(chart, Is.Empty);
        }

        [Test]
        public void The_size_process_behaviour_chart_judges_the_closed_items_against_the_baseline_in_closing_order()
        {
            world.BaselineFromFebruary(world.UpperUnit);

            var march = Sizes.ProcessBehaviour(world.UpperUnit, At(3, 1), At(3, 15));
            var shorter = Sizes.ProcessBehaviour(world.UpperUnit, At(3, 1), At(3, 10));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Written(march), Is.EqualTo("Ready avg=3 upper=8 | 11, 6, 20"));
                Assert.That(march.BaselineConfigured, Is.True);
                Assert.That(Written(shorter), Is.EqualTo("Ready avg=3 upper=8 | 11, 6"));
            }
        }

        [Test]
        public void The_size_process_behaviour_chart_has_no_points_when_nothing_closed_in_the_period_has_a_size()
        {
            world.BaselineFromFebruary(world.UpperUnit);

            var chart = Sizes.ProcessBehaviour(world.UpperUnit, At(3, 14), At(3, 15));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(chart.Status, Is.EqualTo(BaselineStatus.InsufficientData));
                Assert.That(chart.DataPoints, Is.Empty);
            }
        }

        [Test]
        public void The_size_process_behaviour_chart_judges_the_baseline_as_of_the_day_asked_for()
        {
            world.BaselineFromFebruary(world.UpperUnit);

            var today = Sizes.ProcessBehaviour(world.UpperUnit, At(3, 1), At(3, 15));
            var beforeTheBaselineEnded = Sizes.ProcessBehaviour(world.UpperUnit, At(3, 1), At(3, 15), new DateOnly(2026, 2, 20));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(today.Status, Is.EqualTo(BaselineStatus.Ready));
                Assert.That(beforeTheBaselineEnded.Status, Is.EqualTo(BaselineStatus.BaselineInvalid));
            }
        }

        [Test]
        public void The_sizes_of_an_upper_unit_are_set_against_the_estimates_of_the_items_the_size_chart_shows()
        {
            var connection = new PortfolioOnItsConnection(world.UpperUnit, world.Connection);

            var march = Sizes.AgainstEstimate(connection, At(3, 1), At(3, 15));
            var february = Sizes.AgainstEstimate(connection, At(2, 14), At(2, 28));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(march.Status, Is.EqualTo(EstimationVsCycleTimeStatus.Ready));
                Assert.That(Written(march), Is.EqualTo("201=1, 202=2, 203=3, 204=4, 206=6, 207=7"));
                Assert.That(Written(february), Is.EqualTo("205=5, 206=6, 207=7, 208=8"));
            }
        }

        [Test]
        public void An_upper_unit_one_level_higher_up_counts_the_child_items_of_each_item()
        {
            using var higherUp = new UnitWorld(sizes: ItemSizesAboveTheUpperUnits(new Dictionary<int, int> { [301] = 2, [302] = 5, [303] = 7 }));
            higherUp.UpperUnit.PlaceOnUpperLevel(UnitWorld.Programs);
            higherUp.AddUpperFeature(301, size: 30, StateCategories.Done, At(3, 4));
            higherUp.AddUpperFeature(302, size: 1, StateCategories.Done, At(3, 5));
            higherUp.AddUpperFeature(303, size: 40, StateCategories.Done, At(3, 6));

            var percentiles = higherUp.Get<IUnitSizeMetrics>().Percentiles(higherUp.UpperUnit, At(3, 1), At(3, 15));

            Assert.That(Written(percentiles), Is.EqualTo("50=2, 70=5, 85=5, 95=5"));
        }

        private static void GiveTheUnitsTheirItems(UnitWorld world)
        {
            world.AddLeafFeature(101, own: 3, others: 5, StateCategories.Done, At(3, 3));
            world.AddLeafFeature(102, own: 2, others: 0, StateCategories.Done, At(3, 10, 23, 30));
            world.AddLeafFeature(103, own: 8, others: 0, StateCategories.Done, At(3, 12)).IsUsingDefaultFeatureSize = true;
            world.AddLeafFeature(104, own: 0, others: 4, StateCategories.Done, At(3, 14));
            world.AddLeafFeature(108, own: 9, others: 0, StateCategories.Done, At(3, 5));
            world.AddLeafFeature(109, own: 21, others: 0, StateCategories.Done, At(3, 8));
            world.AddLeafFeature(105, own: 13, others: 0, StateCategories.Done, At(2, 20));
            world.AddLeafFeature(106, own: 1, others: 0, StateCategories.Doing, null);
            world.AddLeafFeature(107, own: 1, others: 0, StateCategories.ToDo, null);

            world.AddUpperFeature(201, size: 11, StateCategories.Done, At(3, 4), estimate: 1);
            world.AddUpperFeature(202, size: 6, StateCategories.Done, At(3, 9), estimate: 2);
            world.AddUpperFeature(203, size: 20, StateCategories.Done, At(3, 13), estimate: 3);
            world.AddUpperFeature(204, size: 0, StateCategories.Done, At(3, 14), estimate: 4);
            world.AddUpperFeature(205, size: 2, StateCategories.Done, At(2, 18), estimate: 5);
            world.AddUpperFeature(208, size: 4, StateCategories.Done, At(2, 24), estimate: 8);
            world.AddUpperFeature(206, size: 3, StateCategories.Doing, null, estimate: 6);
            world.AddUpperFeature(207, size: 0, StateCategories.ToDo, null, estimate: 7);
        }

        private static ItemSizes ItemSizesAboveTheUpperUnits(IReadOnlyDictionary<int, int> childrenPerItem)
        {
            var work = new Mock<IFeatureWorkReader>();
            work.Setup(reader => reader.ChildrenOf(It.IsAny<IReadOnlyCollection<int>>())).ReturnsAsync(
                childrenPerItem.ToDictionary(
                    item => item.Key,
                    item => (IReadOnlyList<Feature>)[.. Enumerable.Range(1, item.Value).Select(child => new Feature { Id = (item.Key * 100) + child })]));
            var structure = new Mock<IOrganisationStructureQuery>();
            structure.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(new StructureRead.Migrated(new OrganisationStructureView([
                new LevelView(LevelId.Team, 1, "Team", "Teams", "Work Item", "Work Items"),
                new LevelView(LevelId.Portfolio, 2, "Initiative", "Initiatives", "Epic", "Epics"),
                new LevelView(UnitWorld.Programs, 3, "Program", "Programs", "Change", "Changes"),
            ])));
            return new ItemSizes(work.Object, structure.Object);
        }

        private static DateTime At(int month, int day, int hour = 9, int minute = 0) => UnitWorld.At(month, day, hour, minute);

        private static string Ids(IEnumerable<Feature> items) => string.Join(", ", items.Select(item => item.Id).Order());

        private static string Written(IEnumerable<PercentileValue> percentiles)
            => string.Join(", ", percentiles.Select(value => $"{value.Percentile}={value.Value}"));

        private static string Written(FeatureSizePercentilesInfoDto info)
            => $"{string.Join(", ", info.Percentiles.Select(value => $"{value.Percentile}={value.Value}"))} | {info.Comparison.Direction} from {string.Join(" ", (info.Comparison.DetailRows ?? []).Select(row => row.PreviousValue))}";

        private static string Written(ProcessBehaviourChart chart)
            => string.Create(CultureInfo.InvariantCulture, $"{chart.Status} avg={chart.Average} upper={chart.UpperNaturalProcessLimit} | {string.Join(", ", chart.DataPoints.Select(point => point.YValue))}");

        private static string Written(FeatureSizeEstimationResponse response)
            => string.Join(", ", response.FeatureEstimations.OrderBy(entry => entry.FeatureId).Select(entry => string.Create(CultureInfo.InvariantCulture, $"{entry.FeatureId}={entry.EstimationNumericValue}")));
    }

    /// <summary>
    /// A leaf unit 3 and an upper unit 3 and the items a test gives them, with the metrics classes built as the product
    /// builds them, all remembering in one cache. The instance is in Zurich and it is 20 March 2026, 6 March is a
    /// blackout day, and the leaf unit leaves Bugs out of its throughput when its filter is on.
    /// </summary>
    internal sealed class UnitWorld : IDisposable
    {
        private const int SharedNumber = 3;

        private const int EstimateField = 1;

        public static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly Team AnotherLeafUnit = new() { Id = 4, Name = "Leaf unit 4" };

        private readonly List<WorkItem> workItems = [];

        private readonly List<WorkItemStateTransition> workItemMoves = [];

        private readonly List<Feature> features = [];

        private readonly List<FeatureStateTransition> featureMoves = [];

        private readonly CountedWarnings warnings = new();

        private readonly ServiceProvider services;

        public UnitWorld(ItemSizes? sizes = null, IHowManyForecaster? forecaster = null)
        {
            LeafUnit = WithTheSameSettings(new Team { Id = SharedNumber, Name = "Leaf unit 3" });
            UpperUnit = WithTheSameSettings(new Portfolio { Id = SharedNumber, Name = "Upper unit 3" });

            services = new ServiceCollection()
                .AddLogging(logging => logging.AddProvider(warnings))
                .AddSingleton(WorkItems())
                .AddSingleton(WorkItemChanges())
                .AddSingleton(Features())
                .AddSingleton(FeatureChanges())
                .AddSingleton(sizes ?? ItemSizesWithoutLevels.Read())
                .AddSingleton(TheCalendar())
                .AddSingleton(MetricsServiceBuilder.CachesOfTheirOwn())
                .AddSingleton<ILighthouseClock>(Clock)
                .AddSingleton<IThroughputFilter>(Filter)
                .AddSingleton(forecaster ?? new TenFinishedItemsScoreOne())
                .AddSingleton<ITeamForecastWindow, ForecastWindowFromTheTeam>()
                .AddMetricsServices()
                .BuildServiceProvider();
        }

        public Team LeafUnit { get; }

        public Portfolio UpperUnit { get; }

        public WorkTrackingSystemConnection Connection { get; } = new() { Id = 1, Name = "Tracker" };

        public FakeLighthouseClock Clock { get; } = new(new DateTimeOffset(2026, 3, 20, 10, 0, 0, TimeSpan.Zero), TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich"));

        public LeafUnitFilter Filter { get; } = new();

        public List<BlackoutPeriod> BlackoutDays { get; } = [new(new DateOnly(2026, 3, 6), new DateOnly(2026, 3, 6), "Company day")];

        public Mock<IFeatureRepository> FeatureStore { get; } = new();

        public int Warnings => warnings.Count;

        public static DateTime At(int month, int day, int hour = 9, int minute = 0) => new(2026, month, day, hour, minute, 0, DateTimeKind.Utc);

        public T Get<T>() where T : notnull => services.GetRequiredService<T>();

        public void Drop(Unit unit) => Get<IUnitMetrics>().DropRemembered(unit);

        public void BaselineFromFebruary(Unit unit)
        {
            unit.ProcessBehaviourChartBaselineStartDate = At(2, 14, 0);
            unit.ProcessBehaviourChartBaselineEndDate = At(2, 28, 0);
        }

        /// <summary>A Work Item of the leaf unit that went the given way; without a way it has not left Planned.</summary>
        public WorkItem AddWorkItem(int id, DateTime? created, (string State, DateTime At)[]? way = null, string type = "Story", string parent = "")
        {
            var item = Item<WorkItem>(id, type, created, way ?? []);
            item.ParentReferenceId = parent;
            item.Team = LeafUnit;
            item.TeamId = LeafUnit.Id;
            workItems.Add(item);

            var from = "Planned";
            foreach (var (to, at) in way ?? [])
            {
                workItemMoves.Add(new WorkItemStateTransition { WorkItemId = id, FromState = from, ToState = to, TransitionedAt = at });
                from = to;
            }

            return item;
        }

        /// <summary>A Feature of the upper unit that went the given way; without a way it has not left Planned.</summary>
        public Feature AddUpperFeatureThatWent(int id, DateTime created, params (string State, DateTime At)[] way)
        {
            var item = Item<Feature>(id, "Epic", created, way);
            item.UpperUnits.Add(UpperUnit);
            features.Add(item);

            var from = "Planned";
            foreach (var (to, at) in way)
            {
                featureMoves.Add(new FeatureStateTransition { FeatureId = id, FromState = from, ToState = to, TransitionedAt = at });
                from = to;
            }

            return item;
        }

        public Feature AddUpperFeature(int id, int size, StateCategories category, DateTime? closed, int estimate = 0)
        {
            var item = AStoredFeature(id, category, closed);
            item.UpperUnits.Add(UpperUnit);
            item.AdditionalFieldValues = new Dictionary<int, string?> { [EstimateField] = estimate.ToString(CultureInfo.InvariantCulture) };
            if (size > 0)
            {
                item.AddOrUpdateWorkForTeam(AnotherLeafUnit, 0, size);
            }

            return item;
        }

        public Feature AddLeafFeature(int id, int own, int others, StateCategories category, DateTime? closed)
        {
            var item = AStoredFeature(id, category, closed);
            item.AddOrUpdateWorkForTeam(LeafUnit, 0, own);
            item.AddOrUpdateWorkForTeam(AnotherLeafUnit, 0, others);
            return item;
        }

        public Feature AStoredFeature(int id, StateCategories category = StateCategories.Doing, DateTime? closed = null, string? reference = null)
        {
            var item = new Feature
            {
                Id = id,
                ReferenceId = reference ?? $"F-{id}",
                Name = $"Feature {id}",
                State = category switch { StateCategories.Done => "Closed", StateCategories.ToDo => "Planned", _ => "Build" },
                StateCategory = category,
                CreatedDate = At(2, 1),
                StartedDate = category == StateCategories.ToDo ? null : At(2, 2),
                ClosedDate = closed,
            };
            features.Add(item);
            return item;
        }

        public void Dispose() => services.Dispose();

        private static TItem Item<TItem>(int id, string type, DateTime? created, (string State, DateTime At)[] way) where TItem : WorkItemBase, new()
        {
            var state = way.Length == 0 ? "Planned" : way[^1].State;
            var category = state switch { "Planned" => StateCategories.ToDo, "Closed" => StateCategories.Done, _ => StateCategories.Doing };

            return new TItem
            {
                Id = id,
                ReferenceId = $"ITEM-{id}",
                Name = $"Item {id}",
                Type = type,
                State = state,
                StateCategory = category,
                CreatedDate = created,
                StartedDate = way.Length == 0 ? null : way[0].At,
                ClosedDate = category == StateCategories.Done ? way[^1].At : null,
                CurrentStateEnteredAt = way.Length == 0 ? created : way[^1].At,
            };
        }

        private TUnit WithTheSameSettings<TUnit>(TUnit unit) where TUnit : Unit
        {
            unit.WorkTrackingSystemConnectionId = 1;
            unit.ToDoStates = ["Planned"];
            unit.DoingStates = ["Analysis", "Build"];
            unit.DoneStates = ["Closed"];
            unit.CycleTimeDefinitions =
            [
                new CycleTimeDefinition { Id = 7, Name = "Build to Closed", StartState = "Build", EndState = "Closed" },
                new CycleTimeDefinition { Id = 8, Name = "Analysis to Closed", StartState = "Analysis", EndState = "Closed" },
            ];
            unit.OwnEstimation(new EstimationBundle(EstimateField, "Points", false, []));
            return unit;
        }

        private IWorkItemRepository WorkItems()
        {
            var repository = new Mock<IWorkItemRepository>();
            repository.AnswersTeamReadsFrom(workItems);
            return repository.Object;
        }

        private IWorkItemStateTransitionRepository WorkItemChanges()
        {
            var repository = new Mock<IWorkItemStateTransitionRepository>();
            repository.AnswersTransitionReadsFrom(workItemMoves);
            return repository.Object;
        }

        private IFeatureRepository Features()
        {
            var repository = FeatureStore;
            repository.AnswersPortfolioReadsFrom(() => features);
            repository.Setup(r => r.GetAll()).Returns(() => features);
            repository
                .Setup(r => r.FeaturesWithReferenceIds(It.IsAny<IReadOnlyCollection<string>>()))
                .Returns((IReadOnlyCollection<string> references) => features.Where(feature => references.Contains(feature.ReferenceId)).ToList());
            repository
                .Setup(r => r.FeaturesWithRealWorkForTeam(It.IsAny<int>(), It.IsAny<StateCategories?>()))
                .Returns((int leafUnit, StateCategories? onlyIn) => features.Where(feature =>
                    (onlyIn == null || feature.StateCategory == onlyIn) &&
                    !feature.IsUsingDefaultFeatureSize &&
                    feature.FeatureWork.Exists(work => work.TeamId == leafUnit && work.TotalWorkItems > 0)).ToList());
            return repository.Object;
        }

        private IFeatureStateTransitionRepository FeatureChanges()
        {
            var repository = new Mock<IFeatureStateTransitionRepository>();
            repository.AnswersTransitionReadsFrom(featureMoves);
            return repository.Object;
        }

        private IBlackoutPeriodService TheCalendar()
        {
            var calendar = new Mock<IBlackoutPeriodService>();
            calendar.Setup(service => service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(() => [.. BlackoutDays]);
            return calendar.Object;
        }

        internal sealed class LeafUnitFilter : IThroughputFilter
        {
            public bool IsOn { get; set; }

            public FilteredThroughput Filter(Throughput throughput, Team team, ThroughputFilterMode mode)
            {
                var applies = mode == ThroughputFilterMode.ApplyFilter || (mode == ThroughputFilterMode.RespectTeamSetting && IsOn);
                var kept = throughput.ItemsPerDay.SelectMany(day => day).Where(item => !applies || item.Type != "Bug");

                return new FilteredThroughput(throughput.Keeping(kept), IsOn, null);
            }
        }

        private sealed class TenFinishedItemsScoreOne : IHowManyForecaster
        {
            public HowManyForecast HowMany(Throughput throughput, int days)
                => new(new Dictionary<int, int> { [10] = 60, [throughput.Total] = 40 }, days, DateTime.UnixEpoch);
        }

        private sealed class CountedWarnings : ILoggerProvider, ILogger
        {
            public int Count { get; private set; }

            public ILogger CreateLogger(string categoryName) => this;

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (logLevel == LogLevel.Warning)
                {
                    Count++;
                }
            }

            public void Dispose()
            {
                // Nothing to release.
            }
        }
    }
}
