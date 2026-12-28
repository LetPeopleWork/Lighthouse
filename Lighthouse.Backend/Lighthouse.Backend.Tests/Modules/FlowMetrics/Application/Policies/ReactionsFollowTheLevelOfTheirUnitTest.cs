using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.Persistence;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Architecture;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application.Policies
{
    /// <summary>
    /// What the reactions of Flow metrics record and drop, for a leaf unit 3 and an upper unit 3 that hold different
    /// items, with an upper unit 5 above the upper unit 3. The reactions are the ones the start-up code registers, and
    /// what they do is read from the recorded rows and from what a metric answers afterwards.
    /// </summary>
    [TestFixture]
    public class ReactionsFollowTheLevelOfTheirUnitTest
    {
        private const int SharedNumber = 3;

        private const int NumberOfTheUnitAbove = 5;

        private static readonly string PoliciesNamespace = typeof(ICycleTimeOutlierDefinition).Namespace + ".Policies";

        // Reading what the start-up code registers is slow, and it is the same for every case.
        private static readonly Lazy<ServiceDescriptor[]> StartUpReactions = new(ReadTheReactionsOfFlowMetrics);

        private readonly Portfolio unitAbove = new() { Id = NumberOfTheUnitAbove, Name = "Upper unit 5", WorkTrackingSystemConnectionId = 1 };

        private UnitWorld world = null!;

        private LighthouseAppContext database = null!;

        private ServiceProvider services = null!;

        private bool theRefreshedUnitsAreGone;

        [SetUp]
        public void GiveEachUnitItsItems()
        {
            theRefreshedUnitsAreGone = false;
            world = new UnitWorld();
            SetTheTargetAndBaseline(world.LeafUnit);
            SetTheTargetAndBaseline(world.UpperUnit);
            GiveTheLeafUnitItsItems();
            GiveTheUpperUnitsTheirItems();
            database = new LighthouseAppContext(
                new DbContextOptionsBuilder<LighthouseAppContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
                Mock.Of<ICryptoService>(),
                Mock.Of<ILogger<LighthouseAppContext>>());
            services = WiredAsTheProductWiresIt();
        }

        [TearDown]
        public void Forget()
        {
            services.Dispose();
            database.Dispose();
            world.Dispose();
        }

        [TestCase(UnitLevel.Leaf, new[]
        {
            "Team 3 blocked items: 1",
            "Team 3 percentiles: CycleTime/30 CycleTime/60 CycleTime/90 WorkItemAge/0",
            "Team 3 process behaviour: Throughput WorkItemAge Wip CycleTime Arrivals",
            "Team 3 within SLE: 30 60 90",
        })]
        [TestCase(UnitLevel.Upper, new[]
        {
            "Portfolio 3 blocked items: 2",
            "Portfolio 3 percentiles: CycleTime/30 CycleTime/60 CycleTime/90 WorkItemAge/0",
            "Portfolio 3 process behaviour: Throughput WorkItemAge Wip CycleTime Arrivals FeatureSize",
            "Portfolio 3 within SLE: 30 60 90",
        })]
        public async Task A_refresh_records_the_history_of_the_refreshed_unit_and_of_no_other(UnitLevel level, string[] expected)
        {
            await Refresh(level);

            Assert.That(Recorded(), Is.EqualTo(expected));
        }

        [TestCase(UnitLevel.Leaf, "leaf unit 3 anew, upper unit 3 remembered, upper unit 5 remembered")]
        [TestCase(UnitLevel.Upper, "leaf unit 3 remembered, upper unit 3 anew, upper unit 5 anew")]
        public async Task A_refresh_drops_what_was_remembered_of_the_refreshed_unit_and_of_the_units_above_it(UnitLevel level, string expected)
        {
            var before = Answers();
            OneMoreItemIsClosedForEveryUnit();

            await Refresh(level);

            Assert.That(AnewOrRemembered(before), Is.EqualTo(expected));
        }

        [Test]
        public async Task A_change_of_the_blackout_days_drops_what_was_remembered_of_every_unit_and_records_nothing()
        {
            var before = Answers();
            OneMoreItemIsClosedForEveryUnit();

            await Announce(new BlackoutConfigurationChanged());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(AnewOrRemembered(before), Is.EqualTo("leaf unit 3 anew, upper unit 3 anew, upper unit 5 anew"));
                Assert.That(Recorded(), Is.Empty);
            }
        }

        [Test]
        public async Task A_refresh_of_a_unit_that_no_longer_exists_records_and_drops_nothing([Values] UnitLevel level)
        {
            var before = Answers();
            OneMoreItemIsClosedForEveryUnit();
            theRefreshedUnitsAreGone = true;

            await Refresh(level);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(AnewOrRemembered(before), Is.EqualTo("leaf unit 3 remembered, upper unit 3 remembered, upper unit 5 remembered"));
                Assert.That(Recorded(), Is.Empty);
            }
        }

        private Task Refresh(UnitLevel level)
            => level == UnitLevel.Leaf ? Announce(new TeamDataRefreshed(SharedNumber)) : Announce(new UnitItemsRefreshed(SharedNumber));

        private async Task Announce<TEvent>(TEvent domainEvent) where TEvent : IDomainEvent
        {
            using var scope = services.CreateScope();

            foreach (var reaction in scope.ServiceProvider.GetServices<IDomainEventHandler<TEvent>>())
            {
                await reaction.HandleAsync(domainEvent, CancellationToken.None);
            }
        }

        private string[] Answers()
        {
            var metrics = world.Get<IUnitMetrics>();

            return [.. new Unit[] { world.LeafUnit, world.UpperUnit, unitAbove }.Select(unit => string.Join(
                " ", metrics.CycleTimePercentiles(unit, At(3, 1), At(3, 15)).Select(value => value.Value)))];
        }

        private string AnewOrRemembered(string[] before)
        {
            string[] units = ["leaf unit 3", "upper unit 3", "upper unit 5"];

            return string.Join(", ", Answers().Select((answer, index) => $"{units[index]} {(answer == before[index] ? "remembered" : "anew")}"));
        }

        private List<string> Recorded()
        {
            var percentiles = database.Set<PercentilesOverTimeSnapshot>().AsEnumerable()
                .GroupBy(row => $"{row.OwnerType} {row.OwnerId} percentiles")
                .Select(rows => $"{rows.Key}: {string.Join(" ", rows.OrderBy(row => row.MetricType).ThenBy(row => row.Horizon).Select(row => $"{row.MetricType}/{row.Horizon}"))}");
            var processBehaviour = database.Set<ProcessBehaviorSnapshot>().AsEnumerable()
                .GroupBy(row => $"{row.OwnerType} {row.OwnerId} process behaviour")
                .Select(rows => $"{rows.Key}: {string.Join(" ", rows.Select(row => row.MetricType).Order())}");
            var withinSle = database.Set<WithinSleSnapshot>().AsEnumerable()
                .GroupBy(row => $"{row.OwnerType} {row.OwnerId} within SLE")
                .Select(rows => $"{rows.Key}: {string.Join(" ", rows.Select(row => row.Horizon).Order())}");
            var blocked = database.Set<BlockedCountSnapshot>().AsEnumerable()
                .Select(row => $"{row.OwnerType} {row.OwnerId} blocked items: {row.BlockedCount}");

            return [.. percentiles.Concat(processBehaviour).Concat(withinSle).Concat(blocked).Order(StringComparer.Ordinal)];
        }

        private ServiceProvider WiredAsTheProductWiresIt()
        {
            var collection = new ServiceCollection()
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
                .AddSingleton(database)
                .AddSingleton(Units())
                .AddSingleton(Mock.Of<IUnitStore>())
                .AddSingleton(ParentsHeldByTheUnitAbove())
                .AddSingleton(EveryItemIsBlocked())
                .AddSingleton(Mock.Of<IConnectionReader>())
                .AddSingleton(Mock.Of<IBackdatedBlockedSpells>())
                .AddScoped<DemoBlockedHistory>()
                .AddScoped<IBlockedCountSnapshotRepository, BlockedCountSnapshotRepository>()
                .AddScoped<IPercentilesOverTimeSnapshotRepository, PercentilesOverTimeSnapshotRepository>()
                .AddScoped<IProcessBehaviorSnapshotRepository, ProcessBehaviorSnapshotRepository>()
                .AddScoped<IWithinSleSnapshotRepository, WithinSleSnapshotRepository>()
                .AddScoped<IPercentileSnapshotWriter, PercentileSnapshotWriter>()
                .AddScoped<IProcessBehaviorSnapshotWriter, ProcessBehaviorSnapshotWriter>()
                .AddScoped<IWithinSleSnapshotWriter, WithinSleSnapshotWriter>()
                .AddMetricsServices();

            foreach (var reaction in StartUpReactions.Value)
            {
                collection.Add(reaction);
            }

            return collection.BuildServiceProvider();
        }

        private static ServiceDescriptor[] ReadTheReactionsOfFlowMetrics()
        {
            Type[] events = [typeof(TeamDataRefreshed), typeof(UnitItemsRefreshed), typeof(BlackoutConfigurationChanged)];

            return [.. events.SelectMany(StartUpDomainEventHandlers.RegistrationsOf)
                .Where(registration => registration.ImplementationType?.Namespace == PoliciesNamespace)];
        }

        private IUnitReader Units()
        {
            var units = new Mock<IUnitReader>();
            units.Setup(reader => reader.FindTeam(SharedNumber)).Returns(() => theRefreshedUnitsAreGone ? null : world.LeafUnit);
            units.Setup(reader => reader.FindUpperUnit(SharedNumber)).Returns(() => theRefreshedUnitsAreGone ? null : world.UpperUnit);
            units.Setup(reader => reader.FindUpperUnit(NumberOfTheUnitAbove)).Returns(unitAbove);
            units.Setup(reader => reader.AllTeams()).Returns(() => [world.LeafUnit]);
            units.Setup(reader => reader.AllPortfolios()).Returns(() => [world.UpperUnit, unitAbove]);
            return units.Object;
        }

        private static IFeatureListReader ParentsHeldByTheUnitAbove()
        {
            var items = new Mock<IFeatureListReader>();
            items.Setup(reader => reader.FeaturesOfUpperUnitWithoutTheirUpperUnits(SharedNumber))
                .Returns([new Feature { ParentReferenceId = "PARENT-1" }]);
            items.Setup(reader => reader.FeaturesOfUpperUnitWithoutTheirUpperUnits(NumberOfTheUnitAbove)).Returns([]);
            items.Setup(reader => reader.ParentsOf(It.IsAny<IReadOnlyCollection<string>>()))
                .Returns((IReadOnlyCollection<string> references) => references.Contains("PARENT-1")
                    ? [new FeatureParent("PARENT-1", "Parent", string.Empty, [NumberOfTheUnitAbove])]
                    : []);
            return items.Object;
        }

        private static IBlockedItemService EveryItemIsBlocked()
        {
            var blocked = new Mock<IBlockedItemService>();
            blocked.Setup(service => service.IsBlocked(It.IsAny<WorkItem>(), It.IsAny<Team>())).Returns(true);
            blocked.Setup(service => service.IsBlocked(It.IsAny<Feature>(), It.IsAny<Portfolio>())).Returns(true);
            return blocked.Object;
        }

        private void SetTheTargetAndBaseline(Unit unit)
        {
            unit.ServiceLevelExpectationProbability = 80;
            unit.ServiceLevelExpectationRange = 5;
            world.BaselineFromFebruary(unit);
        }

        private void GiveTheLeafUnitItsItems()
        {
            world.AddWorkItem(101, At(2, 16), [("Build", At(2, 16)), ("Closed", At(2, 20))]);
            world.AddWorkItem(102, At(2, 20), [("Build", At(2, 20)), ("Closed", At(2, 25))]);
            world.AddWorkItem(103, At(3, 2), [("Build", At(3, 2)), ("Closed", At(3, 3))]);
            world.AddWorkItem(104, At(3, 4), [("Build", At(3, 4)), ("Closed", At(3, 10))]);
            world.AddWorkItem(105, At(3, 5), [("Build", At(3, 5))]);
        }

        private void GiveTheUpperUnitsTheirItems()
        {
            AddToTheUpperUnits(201, 3, ("Build", At(2, 16)), ("Closed", At(2, 18)));
            AddToTheUpperUnits(202, 8, ("Build", At(2, 20)), ("Closed", At(2, 27)));
            AddToTheUpperUnits(203, 6, ("Build", At(3, 1)), ("Closed", At(3, 9)));
            AddToTheUpperUnits(204, 11, ("Build", At(3, 3)), ("Closed", At(3, 5)));
            AddToTheUpperUnits(205, 2, ("Build", At(2, 23)), ("Closed", At(2, 24)));
            AddToTheUpperUnits(206, 4, ("Build", At(3, 2)));
            AddToTheUpperUnits(207, 5, ("Build", At(3, 4)));
        }

        private void AddToTheUpperUnits(int id, int size, params (string State, DateTime At)[] way)
        {
            var item = world.AddUpperFeatureThatWent(id, way[0].At, way);
            item.UpperUnits.Add(unitAbove);
            item.AddOrUpdateWorkForTeam(new Team { Id = 4, Name = "Leaf unit 4" }, 0, size);
        }

        private void OneMoreItemIsClosedForEveryUnit()
        {
            (string State, DateTime At)[] way = [("Build", At(3, 1)), ("Closed", At(3, 14))];
            world.AddWorkItem(190, At(3, 1), way);
            AddToTheUpperUnits(290, 1, way);
        }

        private static DateTime At(int month, int day) => UnitWorld.At(month, day);
    }
}
