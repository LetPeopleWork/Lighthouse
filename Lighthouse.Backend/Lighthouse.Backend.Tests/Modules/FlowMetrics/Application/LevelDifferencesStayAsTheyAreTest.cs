using System.Globalization;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// A leaf unit and an upper unit answer a metric alike. These are the differences that have a reason: only a leaf
    /// unit has a throughput filter, an item can be shared by several leaf units, a leaf unit is not told when an upper
    /// unit's items change size, and the lists of items hold Work Items on one level and Features on the other.
    /// </summary>
    [TestFixture]
    public class LevelDifferencesStayAsTheyAreTest
    {
        private static readonly DateTime FourthOfMarch = new(2026, 3, 4, 0, 0, 0, DateTimeKind.Utc);

        private LeafAndUpperUnit units = null!;

        [SetUp]
        public void GiveEachUnitItsItems() => units = new LeafAndUpperUnit();

        [TearDown]
        public void Forget() => units.Dispose();

        [Test]
        public void Only_the_predictability_score_of_a_leaf_unit_follows_the_throughput_filter_and_no_throughput_chart_does()
        {
            units.TheLeafUnitFiltersOut("Bug");

            var leafUnitScore = units.Metrics.PredictabilityScore(units.LeafUnit, units.FirstDay, units.LastDay).PredictabilityScore;
            var leafUnitForecastFrom = units.LastForecastFrom;
            var upperUnitScore = units.Metrics.PredictabilityScore(units.UpperUnit, units.FirstDay, units.LastDay).PredictabilityScore;
            var upperUnitForecastFrom = units.LastForecastFrom;
            var leafUnitChart = units.Metrics.ThroughputProcessBehaviour(units.LeafUnit, units.FirstDay, units.LastDay);
            var upperUnitChart = units.Metrics.ThroughputProcessBehaviour(units.UpperUnit, units.FirstDay, units.LastDay);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(leafUnitForecastFrom, Is.EqualTo("0 0 1 0 0 0 0 0 0 0 1 0 1 0"),
                    "The score of a leaf unit is forecast without the blackout day, 6 March, and without the Bug finished on 11 March, whose day stays.");
                Assert.That(leafUnitScore, Is.EqualTo(0.3));
                Assert.That(upperUnitForecastFrom, Is.EqualTo("0 0 1 0 0 0 0 0 0 1 1 0 1 0"), "An upper unit has no filter; only the blackout day is left out.");
                Assert.That(upperUnitScore, Is.EqualTo(0.4));
                Assert.That(leafUnitChart.DataPoints.Sum(day => day.YValue), Is.EqualTo(5), "The throughput chart of a leaf unit shows the Bug and the blackout day.");
                Assert.That(upperUnitChart.DataPoints.Sum(day => day.YValue), Is.EqualTo(5));
            }
        }

        [Test]
        public void A_leaf_unit_counts_its_own_share_of_an_item_and_an_upper_unit_the_whole_item()
        {
            units.AnItemSharedWithAnotherLeafUnitWasFinished(ownShare: 3, shareOfTheOther: 5);

            var ofTheLeafUnit = units.Sizes.Percentiles(units.LeafUnit, units.FirstDay, units.LastDay);
            var ofTheUpperUnit = units.Sizes.Percentiles(units.UpperUnit, units.FirstDay, units.LastDay);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Median(ofTheLeafUnit), Is.EqualTo(3), "The other leaf unit's 5 Work Items are not the work of this one.");
                Assert.That(Median(ofTheUpperUnit), Is.EqualTo(8), "The upper unit has the whole item, whoever works on it.");
            }
        }

        [Test]
        public void The_item_sizes_of_a_leaf_unit_are_read_anew_and_those_of_an_upper_unit_are_remembered_until_dropped()
        {
            var item = units.AnItemSharedWithAnotherLeafUnitWasFinished(ownShare: 3, shareOfTheOther: 5);
            SizesOfTheLeafUnit();
            SizesOfTheUpperUnit();

            item.AddOrUpdateWorkForTeam(units.LeafUnit, 0, 6);
            var leafUnit = SizesOfTheLeafUnit();
            var upperUnit = SizesOfTheUpperUnit();
            units.Metrics.DropRemembered(units.UpperUnit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(leafUnit, Is.EqualTo((6, 6)), "A refresh of the upper unit changes sizes and drops nothing of the leaf unit, so a remembered size would be an old one.");
                Assert.That(upperUnit, Is.EqualTo((8, 8)));
                Assert.That(SizesOfTheUpperUnit(), Is.EqualTo((11, 11)));
            }
        }

        [Test]
        public void On_a_past_day_an_item_of_a_leaf_unit_carries_its_state_of_that_day_and_an_upper_unit_answers_it_separately()
        {
            var ofTheLeafUnit = units.LeafUnitItems.InProgressOn(units.LeafUnit, FourthOfMarch).ToList();
            var ofTheUpperUnit = units.UpperUnitItems.InProgressOn(units.UpperUnit, FourthOfMarch).ToList();
            var statesOnThatDay = units.UpperUnitItems.StatesOn(FourthOfMarch, units.UpperUnit, ofTheUpperUnit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(StatesOf(ofTheLeafUnit), Is.EqualTo("3 Build, 4 Build, 5 Build, 6 Analysis"));
                Assert.That(StatesOf(ofTheUpperUnit), Is.EqualTo("3 Closed, 4 Closed, 5 Closed, 6 Build"), "A Feature is handed out as it is stored, so it has its state of today.");
                Assert.That(string.Join(", ", statesOnThatDay.OrderBy(entry => entry.Key).Select(entry => $"{entry.Key} {entry.Value.State}")), Is.EqualTo("3 Build, 4 Build, 5 Build, 6 Analysis"));
            }
        }

        private (int Median, int MedianOfTheComparison) SizesOfTheLeafUnit() => (
            Median(units.Sizes.Percentiles(units.LeafUnit, units.FirstDay, units.LastDay)),
            units.Sizes.PercentilesComparison(units.LeafUnit, units.FirstDay, units.LastDay).Percentiles.Single(size => size.Percentile == 50).Value);

        private (int Median, int MedianOfTheComparison) SizesOfTheUpperUnit() => (
            Median(units.Sizes.Percentiles(units.UpperUnit, units.FirstDay, units.LastDay)),
            units.Sizes.PercentilesComparison(units.UpperUnit, units.FirstDay, units.LastDay).Percentiles.Single(size => size.Percentile == 50).Value);

        private static int Median(IEnumerable<PercentileValue> percentiles) => percentiles.Single(value => value.Percentile == 50).Value;

        private static string StatesOf(IEnumerable<WorkItemBase> items) => string.Join(", ", items.OrderBy(item => item.Id).Select(item => $"{item.Id} {item.State}"));
    }

    public enum UnitLevel
    {
        Leaf,
        Upper,
    }

    /// <summary>
    /// A leaf unit 3 and an upper unit 3 with the same settings, whose items have the same numbers, dates, state changes
    /// and estimates, and the metrics services built on them, all remembering in one cache. The instance is in Zurich,
    /// one hour ahead of UTC, and it is 20 March 2026. The metrics are asked for 1 to 15 March; the 15 days before
    /// are also the baseline of the process behaviour charts. 6 March is a blackout day.
    /// </summary>
    internal sealed class LeafAndUpperUnit : IDisposable
    {
        public const int BuildToReview = 7;

        public const int PlannedToClosed = 8;

        private const int SharedNumber = 3;

        private const int EstimateField = 1;

        private static readonly BlackoutPeriod CompanyDay = new(new DateOnly(2026, 3, 6), new DateOnly(2026, 3, 6), "Company day");

        private static readonly Team AnotherLeafUnit = new() { Id = 4, Name = "Leaf unit 4" };

        private readonly WorkTrackingSystemConnection connection = new() { Id = 1, Name = "Tracker" };

        private readonly List<WorkItem> workItems = [];

        private readonly List<WorkItemStateTransition> workItemMoves = [];

        private readonly List<Feature> features = [];

        private readonly List<FeatureStateTransition> featureMoves = [];

        private readonly Mock<IFeatureRepository> featureRepository = new();

        private readonly FilterOfTheLeafUnit filter = new();

        private readonly ForecasterThatNotesTheThroughput forecaster = new();

        private readonly ServiceProvider services;

        public LeafAndUpperUnit()
        {
            LeafUnit = WithTheSameSettings(new Team { Id = SharedNumber, Name = "Leaf unit 3" });
            UpperUnit = WithTheSameSettings(new Portfolio { Id = SharedNumber, Name = "Upper unit 3" });
            GiveBothUnitsTheirItems();

            services = new ServiceCollection()
                .AddLogging()
                .AddSingleton(WorkItemsOfTheLeafUnit())
                .AddSingleton(StateChangesOfTheLeafUnit())
                .AddSingleton(FeaturesOfTheUpperUnit())
                .AddSingleton(StateChangesOfTheUpperUnit())
                .AddSingleton(ItemSizesWithoutLevels.Read())
                .AddSingleton(TheCalendar())
                .AddSingleton(MetricsServiceBuilder.CachesOfTheirOwn())
                .AddSingleton<ILighthouseClock>(new FakeLighthouseClock(new DateTimeOffset(2026, 3, 20, 10, 0, 0, TimeSpan.Zero), TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich")))
                .AddSingleton<IThroughputFilter>(filter)
                .AddSingleton<IHowManyForecaster>(forecaster)
                .AddSingleton<ITeamForecastWindow, ForecastWindowFromTheTeam>()
                .AddMetricsServices()
                .BuildServiceProvider();
        }

        public Team LeafUnit { get; }

        public Portfolio UpperUnit { get; }

        public DateTime FirstDay { get; } = At(3, 1, 0);

        public DateTime LastDay { get; } = At(3, 15, 0);

        public IUnitMetrics Metrics => services.GetRequiredService<IUnitMetrics>();

        public IUnitSizeMetrics Sizes => services.GetRequiredService<IUnitSizeMetrics>();

        public ILeafUnitItems LeafUnitItems => services.GetRequiredService<ILeafUnitItems>();

        public IUpperUnitItems UpperUnitItems => services.GetRequiredService<IUpperUnitItems>();

        /// <summary>The names <c>UnitMetricsTest</c> asks by. That file is approved and stays as it is, so they lead to the classes that answer now.</summary>
        public AskedOfALeafUnit LeafUnitMetrics => new(LeafUnitItems);

        /// <summary>The same for the upper unit.</summary>
        public AskedOfAnUpperUnit UpperUnitMetrics => new(Metrics, UpperUnitItems);

        public sealed record AskedOfALeafUnit(ILeafUnitItems Items)
        {
            public IEnumerable<WorkItem> GetWipSnapshotForTeam(Team leafUnit, DateTime day) => Items.InProgressOn(leafUnit, day);

            public IReadOnlyList<CycleTimeWorkItem> GetCycleTimeDataForTeam(Team leafUnit, DateTime from, DateTime to, int? definition)
                => Items.CycleTimeData(leafUnit, from, to, definition);
        }

        public sealed record AskedOfAnUpperUnit(IUnitMetrics Metrics, IUpperUnitItems Items)
        {
            public void InvalidateUnitMetrics(Portfolio upperUnit) => Metrics.DropRemembered(upperUnit);

            public IEnumerable<Feature> GetInProgressFeaturesForPortfolio(Portfolio upperUnit, DateTime day) => Items.InProgressOn(upperUnit, day);

            public IReadOnlyList<CycleTimeFeature> GetNamedCycleTimeDataForPortfolio(Portfolio upperUnit, DateTime from, DateTime to, int? definition)
                => Items.CycleTimeData(upperUnit, from, to, definition);
        }

        /// <summary>The finished items per day the last forecast was made from.</summary>
        public string LastForecastFrom => forecaster.LastAskedWith;

        public UnitOnItsConnection On(UnitLevel level)
            => level == UnitLevel.Leaf ? new TeamOnItsConnection(LeafUnit, connection) : new PortfolioOnItsConnection(UpperUnit, connection);

        public void TheLeafUnitFiltersOut(string type) => filter.LeavesOut = type;

        public void DoneItemsAreKeptFor(int days)
        {
            LeafUnit.DoneItemsCutoffDays = days;
            UpperUnit.DoneItemsCutoffDays = days;
        }

        /// <summary>Enough new items in both periods to change every metric once it is calculated again.</summary>
        public void MoreItemsArrive()
        {
            AnItemWent(21, "Story", "13", At(2, 1), ("Analysis", At(2, 2)), ("Build", At(2, 3)), ("Review", At(2, 21)), ("Closed", At(2, 27)));
            AnItemWent(22, "Story", "13", At(2, 1), ("Analysis", At(2, 2)), ("Build", At(2, 3)), ("Review", At(3, 13)), ("Closed", At(3, 14)));
            AnItemWent(23, "Story", "13", At(2, 1), ("Analysis", At(3, 1)), ("Build", At(3, 3)), ("Review", At(3, 13)), ("Closed", At(3, 14)));
            AnItemWent(24, "Story", "13", At(1, 1), ("Analysis", At(1, 2)));
            AnItemWent(25, "Story", "13", At(1, 1), ("Analysis", At(3, 2)));
        }

        public Feature AnItemSharedWithAnotherLeafUnitWasFinished(int ownShare, int shareOfTheOther)
        {
            var item = Stored(new Feature { Id = 31, State = "Closed", StateCategory = StateCategories.Done, CreatedDate = At(3, 1), StartedDate = At(3, 2), ClosedDate = At(3, 3) });
            item.AddOrUpdateWorkForTeam(LeafUnit, 0, ownShare);
            item.AddOrUpdateWorkForTeam(AnotherLeafUnit, 0, shareOfTheOther);
            featureRepository
                .Setup(repository => repository.FeaturesWithRealWorkForTeam(SharedNumber, StateCategories.Done))
                .Returns([item]);

            return item;
        }

        public void Dispose() => services.Dispose();

        private void GiveBothUnitsTheirItems()
        {
            // Finished in the 15 days before.
            AnItemWent(1, "Story", "5", At(2, 2), ("Analysis", At(2, 10)), ("Build", At(2, 12)), ("Review", At(2, 18)), ("Closed", At(2, 20)));
            AnItemWent(10, "Story", "3", At(2, 15), ("Analysis", At(2, 17)), ("Build", At(2, 19)), ("Review", At(2, 23)), ("Closed", At(2, 26)));

            // Finished in the 15 days asked for: 3 went back a state and was closed after midnight in Zurich, 4 on the blackout day.
            AnItemWent(2, "Story", "5", At(2, 10), ("Analysis", At(2, 16)), ("Build", At(2, 18)), ("Review", At(2, 24)), ("Closed", At(3, 3)));
            AnItemWent(3, "Bug", "3", At(3, 1), ("Analysis", At(3, 2)), ("Build", At(3, 3)), ("Analysis", At(3, 5)), ("Build", At(3, 6)), ("Review", At(3, 8)), ("Closed", At(3, 10, 23, 30)));
            AnItemWent(4, "Story", "1", At(3, 3), ("Analysis", At(3, 4)), ("Build", At(3, 4, 15)), ("Review", At(3, 5)), ("Closed", At(3, 6)));
            AnItemWent(5, "Story", "8", At(2, 20), ("Analysis", At(2, 26)), ("Build", At(2, 27)), ("Review", At(3, 10)), ("Closed", At(3, 12)));
            AnItemWithoutRecordedChanges(8, "Closed", StateCategories.Done, created: At(3, 12), started: At(3, 13), closed: At(3, 14), inStateSince: At(3, 14));

            // Still open: 7 has no start date and no recorded change, 9 is not started.
            AnItemWent(6, "Story", null, At(2, 20), ("Analysis", At(2, 26)), ("Build", At(3, 5)));
            AnItemWithoutRecordedChanges(7, "Review", StateCategories.Doing, created: At(3, 9), started: null, closed: null, inStateSince: At(3, 9));
            AnItemWithoutRecordedChanges(9, "Planned", StateCategories.ToDo, created: At(3, 11), started: null, closed: null, inStateSince: At(3, 11));
        }

        private void AnItemWent(int id, string type, string? estimate, DateTime created, params (string State, DateTime At)[] path)
        {
            var (state, since) = path[^1];
            var isClosed = state == "Closed";
            StoreOnBothLevels(id, type, estimate, state, isClosed ? StateCategories.Done : StateCategories.Doing, created, path[0].At, isClosed ? since : null, since);

            var from = "Planned";
            foreach (var (to, at) in path)
            {
                workItemMoves.Add(new WorkItemStateTransition { WorkItemId = id, FromState = from, ToState = to, TransitionedAt = at });
                featureMoves.Add(new FeatureStateTransition { FeatureId = id, FromState = from, ToState = to, TransitionedAt = at });
                from = to;
            }
        }

        private void AnItemWithoutRecordedChanges(int id, string state, StateCategories category, DateTime created, DateTime? started, DateTime? closed, DateTime inStateSince)
            => StoreOnBothLevels(id, "Story", null, state, category, created, started, closed, inStateSince);

        private void StoreOnBothLevels(int id, string type, string? estimate, string state, StateCategories category, DateTime created, DateTime? started, DateTime? closed, DateTime inStateSince)
        {
            Stored(Item<WorkItem>());
            Stored(Item<Feature>());

            TItem Item<TItem>() where TItem : WorkItemBase, new() => new()
            {
                Id = id,
                ReferenceId = $"ITEM-{id}",
                Name = $"Item {id}",
                Type = type,
                Url = $"https://example.test/ITEM-{id}",
                State = state,
                StateCategory = category,
                CreatedDate = created,
                StartedDate = started,
                ClosedDate = closed,
                CurrentStateEnteredAt = inStateSince,
                AdditionalFieldValues = new Dictionary<int, string?> { [EstimateField] = estimate },
            };
        }

        private void Stored(WorkItem item)
        {
            item.Team = LeafUnit;
            item.TeamId = LeafUnit.Id;
            workItems.Add(item);
        }

        private Feature Stored(Feature item)
        {
            item.UpperUnits.Add(UpperUnit);
            features.Add(item);
            return item;
        }

        private TUnit WithTheSameSettings<TUnit>(TUnit unit) where TUnit : Unit
        {
            unit.WorkTrackingSystemConnectionId = connection.Id;
            unit.ToDoStates = ["Planned"];
            unit.DoingStates = ["Analysis", "Build", "Review"];
            unit.DoneStates = ["Closed"];
            unit.WaitStates = ["Review"];
            unit.CycleTimeDefinitions =
            [
                new CycleTimeDefinition { Id = BuildToReview, Name = "Build to Review", StartState = "Build", EndState = "Review" },
                new CycleTimeDefinition { Id = PlannedToClosed, Name = "Planned to Closed", StartState = "Planned", EndState = "Closed" },
            ];
            unit.ProcessBehaviourChartBaselineStartDate = At(2, 14, 0);
            unit.ProcessBehaviourChartBaselineEndDate = At(2, 28, 0);
            unit.OwnEstimation(new EstimationBundle(EstimateField, "Points", false, []));
            return unit;
        }

        private IWorkItemRepository WorkItemsOfTheLeafUnit()
        {
            var repository = new Mock<IWorkItemRepository>();
            repository.AnswersTeamReadsFrom(workItems);
            return repository.Object;
        }

        private IWorkItemStateTransitionRepository StateChangesOfTheLeafUnit()
        {
            var repository = new Mock<IWorkItemStateTransitionRepository>();
            repository.AnswersTransitionReadsFrom(workItemMoves);
            return repository.Object;
        }

        private IFeatureRepository FeaturesOfTheUpperUnit()
        {
            featureRepository.AnswersPortfolioReadsFrom(() => features);
            return featureRepository.Object;
        }

        private IFeatureStateTransitionRepository StateChangesOfTheUpperUnit()
        {
            var repository = new Mock<IFeatureStateTransitionRepository>();
            repository.AnswersTransitionReadsFrom(featureMoves);
            return repository.Object;
        }

        private static IBlackoutPeriodService TheCalendar()
        {
            var calendar = new Mock<IBlackoutPeriodService>();
            calendar.Setup(service => service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([CompanyDay]);
            return calendar.Object;
        }

        private static DateTime At(int month, int day, int hour = 9, int minute = 0) => new(2026, month, day, hour, minute, 0, DateTimeKind.Utc);

        /// <summary>The filter setting of the leaf unit. Applying the filter whatever the setting says would leave nothing.</summary>
        private sealed class FilterOfTheLeafUnit : IThroughputFilter
        {
            public string? LeavesOut { get; set; }

            public FilteredThroughput Filter(Throughput throughput, Team team, ThroughputFilterMode mode)
            {
                var kept = throughput.ItemsPerDay.SelectMany(day => day).Where(item => mode switch
                {
                    ThroughputFilterMode.RespectTeamSetting => item.Type != LeavesOut,
                    ThroughputFilterMode.ApplyFilter => false,
                    _ => true,
                });

                return new FilteredThroughput(throughput.Keeping(kept), LeavesOut is not null, null);
            }
        }

        /// <summary>Notes what it is asked and forecasts so that ten finished items score 1, and each one fewer 0.1 less.</summary>
        private sealed class ForecasterThatNotesTheThroughput : IHowManyForecaster
        {
            public string LastAskedWith { get; private set; } = "nothing";

            public HowManyForecast HowMany(Throughput throughput, int days)
            {
                Assert.That(days, Is.EqualTo(30), "Predictability is scored on the next 30 days.");
                LastAskedWith = string.Join(' ', throughput.CountPerDay.Select(count => count.ToString(CultureInfo.InvariantCulture)));

                return new HowManyForecast(new Dictionary<int, int> { [10] = 60, [throughput.Total] = 40 }, days, DateTime.UnixEpoch);
            }
        }
    }
}
