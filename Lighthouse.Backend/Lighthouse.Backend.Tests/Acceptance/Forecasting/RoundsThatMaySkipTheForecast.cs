using System.Collections.Concurrent;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Dependencies;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Application.Policies;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Policies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.API;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;

using Lighthouse.Backend.Modules.Licensing.Contracts;

using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lighthouse.Backend.Tests.Acceptance.Forecasting
{
    /// <summary>
    /// One upper unit with one item, unless a scenario adds to it, delivered by one leaf unit, refreshed the way the background rounds refresh it and
    /// with no web host. The refreshes, the simulation, what a forecast records about its inputs and the refresh log are
    /// the product's. The tracker, the clock, the draws and the throughput a forecast is handed are doubles, and an
    /// update runs as soon as it is asked for, so a round is over when its method returns.
    /// </summary>
    internal sealed class RoundsThatMaySkipTheForecast : IDisposable
    {
        private const string LeafItemType = "Story";

        private const string UpperItemType = "Epic";

        private const string UpperItem = "PAY-88";

        private const string SecondUpperItem = "PAY-90";

        private const string UpperItemOfAnotherUnit = "LOY-1";

        private static readonly DateTimeOffset TheFirstRoundIsAt = new(2026, 10, 23, 10, 0, 0, TimeSpan.Zero);

        private static readonly DateTime TheTrackerLastChangedAt = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly TimeSpan BetweenTwoRounds = TimeSpan.FromMinutes(15);

        private const int RoundsTheRefreshLogKeeps = 30;

        private const int RunsBegunBeforeAForecastIsHeld = 5;

        private static readonly TimeSpan TheLongestAScenarioWaits = TimeSpan.FromSeconds(30);

        private static readonly ForecastSimulationLimits AFewShortRuns = new(20, 60) { CoresSeen = 2 };

        // Every run draws the first day, so that day has to be one that delivered something.
        private static readonly int[] DeliveredEachDay = [1, 0, 1];

        private readonly Mock<IWorkTrackingConnector> tracker = new();

        private readonly Mock<IForecastThroughput> throughput = new();

        private readonly FakeTimeProvider time = new(TheFirstRoundIsAt);

        private readonly CountedDrawStream draws = new();

        private readonly QueueThatRunsAtOnce queue = new();

        private readonly ServicePortHarness harness;

        private readonly List<WorkItemBase> leafItems = [];

        private readonly Dictionary<int, List<WorkItemBase>> itemsOfUpperUnits = [];

        private bool theTrackerCanBeScanned;

        private readonly UnitId leafUnit;

        private readonly UnitId upperUnit;

        public RoundsThatMaySkipTheForecast()
        {
            tracker.Setup(connector => connector.GetWorkItemsForTeam(It.IsAny<TeamOnItsConnection>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((TeamOnItsConnection asked, CancellationToken _) =>
                    [.. leafItems.Select(item => new WorkItem(item, asked.Team))]);
            tracker.As<IFeatureSource>()
                .Setup(connector => connector.GetFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((PortfolioOnItsConnection asked, CancellationToken _) => [.. itemsOfUpperUnits[asked.Portfolio.Id].Select(item => new Feature(item))]);
            var scans = tracker.As<IIncrementalSource>();
            scans.Setup(connector => connector.SupportsIncrementalSync(It.IsAny<WorkTrackingSystemConnection>())).Returns(() => theTrackerCanBeScanned);
            scans.Setup(connector => connector.SweepWorkItemsForTeam(It.IsAny<TeamOnItsConnection>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => StampsOf(leafItems));
            scans.Setup(connector => connector.SweepFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((PortfolioOnItsConnection asked, CancellationToken _) => StampsOf(itemsOfUpperUnits[asked.Portfolio.Id]));
            TheLeafUnitDelivers(DeliveredEachDay);

            harness = new ServicePortHarness(Register);
            queue.RunIn(harness.NewScope);

            TheInstanceStarts();
            (leafUnit, upperUnit) = StoreTheUnits();
            TheTrackerHolds(upperUnit, UpperItem, order: "1", "PAY-1", "PAY-2");
        }

        /// <summary>What every start of the instance does to the database it finds, the first one and each restart.</summary>
        public void TheInstanceStarts()
        {
            using var scope = harness.NewScope();
            DatabaseConfigurator.SeedDatabase(scope.ServiceProvider);
        }

        /// <summary>From here on the tracker says cheaply what moved, so a refresh downloads only that.</summary>
        public void TheTrackerCanBeScanned() => theTrackerCanBeScanned = true;

        public void TheUpperUnitHoldsASecondItem() => TheTrackerHolds(upperUnit, SecondUpperItem, order: "2", "PAY-3");

        public void AnotherUpperUnitHoldsAnItemTheLeafUnitWorksOn()
        {
            using var scope = harness.NewScope();
            var database = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var another = Configure(new Portfolio { Name = "Loyalty" }, database.WorkTrackingSystemConnections.Single(), UpperItemType);
            database.Portfolios.Add(another);
            database.SaveChanges();

            TheTrackerHolds(UnitId.ForPortfolio(another.Id), UpperItemOfAnotherUnit, order: "1", "LOY-2", "LOY-3");
        }

        public void OneOfTheLeafItemsLeavesTheQuery() => leafItems.RemoveAll(item => item.ReferenceId == "PAY-2");

        public void ALeafItemOfTheOtherUpperUnitLeavesTheQuery() => leafItems.RemoveAll(item => item.ReferenceId == "LOY-3");

        public void TheTwoItemsOfTheUpperUnitSwapTheirOrder()
        {
            var items = itemsOfUpperUnits[upperUnit.Number];
            (items[0].Order, items[1].Order) = (items[1].Order, items[0].Order);
        }

        public void TheSecondItemNowWaitsForTheFirst()
        {
            using var scope = harness.NewScope();
            var database = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var waiting = database.Features.Include(feature => feature.DependsOnReferences).Single(feature => feature.ReferenceId == SecondUpperItem);
            waiting.ReplaceDependsOnReferences([new FeatureDependencyReference(waiting.Id, UpperItem, DependencySource.TrackerLink)]);
            database.SaveChanges();
        }

        public async Task TheLeafUnitNowWorksOnTwoItemsAtOnce()
        {
            using var scope = harness.NewScope();
            var capacities = scope.ServiceProvider.GetRequiredService<ILeafCapacityStore>();
            var held = await capacities.ForTeam(leafUnit, CancellationToken.None);
            await capacities.Stage(
                leafUnit,
                new LeafCapacityValues(2, held.UseFixedDatesForThroughput, held.ThroughputHistoryDays, held.ThroughputHistoryStartDate, held.ThroughputHistoryEndDate, held.ForecastFilterRuleSetJson),
                CancellationToken.None);
            await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().SaveChangesAsync();
        }

        public void TheLeafUnitDelivers(params int[] eachDay)
            => throughput
                .Setup(service => service.StatusOf(It.IsAny<Team>(), It.IsAny<Func<DateOnly, ForecastWindow>>(), It.IsAny<ThroughputFilterMode>()))
                .Returns(new ForecastThroughputStatus(RunChartDataGenerator.GenerateThroughput(eachDay), false, null));

        public void TheThroughputCannotBeRead()
            => throughput
                .Setup(service => service.StatusOf(It.IsAny<Team>(), It.IsAny<Func<DateOnly, ForecastWindow>>(), It.IsAny<ThroughputFilterMode>()))
                .Throws(new InvalidOperationException("The throughput could not be read."));

        public ForecastOfARound EveryUnitRefreshes() => ARoundOf([leafUnit, .. itemsOfUpperUnits.Keys.Select(UnitId.ForPortfolio)]);

        public ForecastOfARound TheLeafUnitRefreshes() => ARoundOf(leafUnit);

        public ForecastOfARound TheUpperUnitRefreshes() => ARoundOf(upperUnit);

        /// <summary>
        /// The leaf unit refreshes, and the forecast that causes is stopped part-way through its runs. Only a forecast that
        /// computes can be held there, so the round needs a change to work on. The product's queue hands every update the
        /// token its stop cancels; the queue of these scenarios has no stop, so the token is handed over here.
        /// </summary>
        public async Task<ForecastOfARound> TheLeafUnitRefreshesAndItsForecastIsStopped()
        {
            var recordedBefore = TheNextRoundBegins();
            using var stop = new CancellationTokenSource();
            draws.HoldOnceRunsHaveBegun(RunsBegunBeforeAForecastIsHeld);
            var round = Task.Factory.StartNew(() => RefreshUntilStopped(stop.Token), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

            try
            {
                Assert.That(draws.IsHeldWithin(TheLongestAScenarioWaits), Is.True, "The round's forecast never computed, so there was nothing to stop.");
                await stop.CancelAsync();
            }
            finally
            {
                draws.LetItCarryOn();
                await round;
            }

            return new ForecastOfARound(draws.RunsBegun, ForecastsRecordedAfter(recordedBefore));
        }

        public async Task<ForecastOfARound> APersonAsksForANewForecast()
        {
            var recordedBefore = TheNextRoundBegins();

            await AskForANewForecast();

            return new ForecastOfARound(draws.RunsBegun, ForecastsRecordedAfter(recordedBefore));
        }

        /// <summary>
        /// The leaf unit refreshes, and the person asks while the forecast that causes is part-way through its runs. Only a
        /// forecast that computes can be held there, so the round needs a change to work on. Answers with every forecast
        /// recorded once both are done, oldest first.
        /// </summary>
        public async Task<IReadOnlyList<RefreshLog>> APersonAsksForANewForecastWhileTheOneOfARoundRuns()
        {
            var recordedBefore = TheNextRoundBegins();
            draws.HoldOnceRunsHaveBegun(RunsBegunBeforeAForecastIsHeld);
            var round = Task.Factory.StartNew(() => Refresh(leafUnit), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

            try
            {
                Assert.That(draws.IsHeldWithin(TheLongestAScenarioWaits), Is.True, "The round's forecast never computed, so nobody asked for one while it ran.");
                await AskForANewForecast();
            }
            finally
            {
                draws.LetItCarryOn();
                await round;
            }

            return ForecastsRecordedAfter(recordedBefore);
        }

        /// <summary>The moment of the round that ran last. Rounds are a quarter of an hour apart.</summary>
        public DateTime TheLatestRoundWasAt => time.GetUtcNow().UtcDateTime;

        /// <summary>What a reader is shown about the forecast of every item, by its reference.</summary>
        public async Task<IReadOnlyDictionary<string, ForecastAsShown>> TheForecastsAReaderIsShown()
        {
            using var scope = harness.NewScope();
            var items = scope.ServiceProvider.GetRequiredService<IFeatureRepository>().GetAll().ToList();
            var forecasts = await scope.ServiceProvider.GetRequiredService<IItemForecastReader>().ForecastsOf([.. items.Select(item => item.Id)], ForecastParts.CompletionAndStarts);
            var clock = scope.ServiceProvider.GetRequiredService<ILighthouseClock>();

            return items.ToDictionary(
                item => item.ReferenceId,
                item => ForecastAsShown.In(new FeatureDto(item, forecasts[item.Id], clock, [], false, null, OpenToTheReader.Nothing)));
        }

        /// <summary>What the refresh log says about the latest refresh of the leaf unit itself.</summary>
        public RefreshLog TheLatestRefreshOfTheLeafUnit()
        {
            using var scope = harness.NewScope();

            return scope.ServiceProvider.GetRequiredService<IRefreshLogService>().GetRefreshLogs()
                .Where(entry => entry.Type == RefreshType.Team)
                .MaxBy(entry => entry.Id)!;
        }

        public void Dispose()
        {
            harness.Dispose();
            draws.Dispose();
        }

        private ForecastOfARound ARoundOf(params UnitId[] units)
        {
            var recordedBefore = TheNextRoundBegins();

            Refresh(units);

            return new ForecastOfARound(draws.RunsBegun, ForecastsRecordedAfter(recordedBefore));
        }

        private int TheNextRoundBegins()
        {
            time.Advance(BetweenTwoRounds);
            draws.Reset();

            return ForecastsRecorded().Count;
        }

        private void Refresh(params UnitId[] units)
        {
            using var scope = harness.NewScope();

            foreach (var unit in units)
            {
                scope.ServiceProvider.GetRequiredService<IUnitRefresh>().TriggerUpdate(unit);
            }
        }

        private void RefreshUntilStopped(CancellationToken stop)
        {
            using (var scope = harness.NewScope())
            {
                scope.ServiceProvider.GetRequiredService<UpdateCancellationContext>().Current = stop;
            }

            Refresh(leafUnit);
        }

        /// <summary>What the button asks for: it decides itself what is forgotten and what is queued.</summary>
        private async Task AskForANewForecast()
        {
            using var scope = harness.NewScope();
            var requested = await scope.ServiceProvider.GetRequiredService<ForecastRequests>().Ask(upperUnit, CancellationToken.None);

            Assert.That(requested, Is.EqualTo(1), "The request for a new forecast was not accepted.");
        }

        private List<RefreshLog> ForecastsRecordedAfter(int recordedBefore) => [.. ForecastsRecorded().Skip(recordedBefore)];

        private List<RefreshLog> ForecastsRecorded()
        {
            using var scope = harness.NewScope();

            return [.. scope.ServiceProvider.GetRequiredService<IRefreshLogService>().GetRefreshLogs()
                .Where(entry => entry.Type == RefreshType.Forecast && entry.EntityId == upperUnit.Number)
                .OrderBy(entry => entry.Id)];
        }

        private (UnitId LeafUnit, UnitId UpperUnit) StoreTheUnits()
        {
            using var scope = harness.NewScope();
            var database = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = "Tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
            database.WorkTrackingSystemConnections.Add(connection);
            database.SaveChanges();

            var leaf = Configure(new Team { Name = "Card Payments" }, connection, LeafItemType);
            var upper = Configure(new Portfolio { Name = "Payments Platform" }, connection, UpperItemType);
            database.Teams.Add(leaf);
            database.Portfolios.Add(upper);
            database.SaveChanges();

            return (UnitId.ForTeam(leaf.Id), UnitId.ForPortfolio(upper.Id));
        }

        private void TheTrackerHolds(UnitId unit, string upperItem, string order, params string[] itsLeafItems)
        {
            if (!itemsOfUpperUnits.TryGetValue(unit.Number, out var items))
            {
                itemsOfUpperUnits[unit.Number] = items = [];
            }

            items.Add(AsTheTrackerHoldsIt(upperItem, UpperItemType, parent: string.Empty, order));
            leafItems.AddRange(itsLeafItems.Select(item => AsTheTrackerHoldsIt(item, LeafItemType, upperItem, order: "1")));
        }

        private static List<RemoteRecordStamp> StampsOf(List<WorkItemBase> items) => items.ConvertAll(item => new RemoteRecordStamp(item.ReferenceId, TheTrackerLastChangedAt));

        private static TUnit Configure<TUnit>(TUnit unit, WorkTrackingSystemConnection connection, string itemType)
            where TUnit : Unit
        {
            unit.WorkTrackingSystemConnectionId = connection.Id;
            unit.DataRetrievalValue = "project = PAY";
            unit.WorkItemTypes = [itemType];
            unit.ToDoStates = ["New"];
            unit.DoingStates = ["In Progress"];
            unit.DoneStates = ["Done"];

            return unit;
        }

        private static WorkItemBase AsTheTrackerHoldsIt(string referenceId, string type, string parent, string order) => new()
        {
            ReferenceId = referenceId,
            Name = referenceId,
            Type = type,
            State = "New",
            StateCategory = StateCategories.ToDo,
            Order = order,
            ParentReferenceId = parent,
            CreatedDate = TheTrackerLastChangedAt,
            LastChangedRemote = TheTrackerLastChangedAt,
        };

        private void Register(IServiceCollection services)
        {
            services.AddWorkItems();
            services.AddPromises();
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();
            UpgradeFixture.RegisterTheForecastingInstallation(services, DateOnly.FromDateTime(TheFirstRoundIsAt.UtcDateTime));

            // After the installation, which registers a forecast of its own: here it is composed as the product composes it.
            services.AddForecasting();
            services.AddSingleton<IDrawStreamFactory>(draws);
            services.AddSingleton(AFewShortRuns);
            services.AddScoped(_ => throughput.Object);
            services.AddScoped(_ => Mock.Of<IWorkTrackingConnectorFactory>(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>()) == tracker.Object));

            services.AddSingleton<TimeProvider>(time);
            services.AddSingleton<ILighthouseClock>(new LighthouseClock(TimeZoneInfo.Utc, time));

            services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
            services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IRefreshLogStore, RefreshLogStore>();
            services.AddScoped<IRefreshLogService, RefreshLogService>();
            services.AddScoped(_ => Mock.Of<IAppSettingService>(settings => settings.GetRefreshLogRetentionRuns() == RoundsTheRefreshLogKeeps));
            services.AddScoped<ITerminologyStore, TerminologyStore>();
            services.AddScoped<TerminologySeeder>();
            services.AddScoped<ITerminologyService, TerminologyService>();
            services.AddScoped<SetUpLicence>();
            services.TryAddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
            services.AddScoped<IRuleEvaluator<Feature>, RuleEvaluator<Feature>>();
            services.AddScoped<IRuleFieldProvider<Feature>, FeatureFieldProvider>();
            services.AddScoped(_ => Mock.Of<IOAuthCredentialReader>());
            services.AddScoped(_ => Mock.Of<IConnectionHealthCheck>());

            services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();
            services.AddScoped<IDomainEventHandler<TeamDataRefreshed>, TeamDataRefreshedForecastTriggerHandler>();
            services.AddScoped<IDomainEventHandler<ForecastRoundFinished>, ForecastRoundFinishedRefreshLogHandler>();
            services.AddSingleton<TeamUpdater>();
            services.AddSingleton<UpperUnitUpdater>();
            services.AddSingleton<IUpdateQueueService>(queue);
            services.AddSingleton<IUpdateStatusStore>(provider => new InProcessUpdateStatusStore(new ConcurrentDictionary<UpdateKey, UpdateStatus>(), provider.GetRequiredService<ILighthouseClock>()));
        }
    }
}
