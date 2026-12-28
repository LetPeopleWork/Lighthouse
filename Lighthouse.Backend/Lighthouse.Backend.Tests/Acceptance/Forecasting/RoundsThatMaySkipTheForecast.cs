using System.Collections.Concurrent;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Forecasting;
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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.Forecasting
{
    /// <summary>
    /// One upper unit with one item, delivered by one leaf unit, refreshed the way the background rounds refresh it and
    /// with no web host. The refreshes, the simulation, what a forecast records about its inputs and the refresh log are
    /// the product's. The tracker, the clock, the draws and the throughput a forecast is handed are doubles, and an
    /// update runs as soon as it is asked for, so a round is over when its method returns.
    /// </summary>
    internal sealed class RoundsThatMaySkipTheForecast : IDisposable
    {
        private const string LeafItemType = "Story";

        private const string UpperItemType = "Epic";

        private const string UpperItem = "PAY-88";

        private static readonly DateTimeOffset TheFirstRoundIsAt = new(2026, 10, 23, 10, 0, 0, TimeSpan.Zero);

        private static readonly DateTime TheTrackerLastChangedAt = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly TimeSpan BetweenTwoRounds = TimeSpan.FromMinutes(15);

        private const int RoundsTheRefreshLogKeeps = 30;

        private static readonly ForecastSimulationLimits AFewShortRuns = new(20, 60) { CoresSeen = 2 };

        // Every run draws the first day, so that day has to be one that delivered something.
        private static readonly int[] DeliveredEachDay = [1, 0, 1];

        private readonly Mock<IWorkTrackingConnector> tracker = new();

        private readonly Mock<IForecastThroughput> throughput = new();

        private readonly FakeTimeProvider time = new(TheFirstRoundIsAt);

        private readonly CountedDrawStream draws = new();

        private readonly QueueThatRunsAtOnce queue = new();

        private readonly ServicePortHarness harness;

        private readonly UnitId leafUnit;

        private readonly UnitId upperUnit;

        public RoundsThatMaySkipTheForecast()
        {
            tracker.Setup(connector => connector.GetWorkItemsForTeam(It.IsAny<TeamOnItsConnection>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((TeamOnItsConnection asked, CancellationToken _) =>
                    [new WorkItem(AsTheTrackerHoldsIt("PAY-1", LeafItemType, UpperItem), asked.Team), new WorkItem(AsTheTrackerHoldsIt("PAY-2", LeafItemType, UpperItem), asked.Team)]);
            tracker.As<IFeatureSource>()
                .Setup(connector => connector.GetFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => [new Feature(AsTheTrackerHoldsIt(UpperItem, UpperItemType, parent: string.Empty))]);
            throughput
                .Setup(service => service.StatusOf(It.IsAny<Team>(), It.IsAny<Func<DateOnly, ForecastWindow>>(), It.IsAny<ThroughputFilterMode>()))
                .Returns(new ForecastThroughputStatus(RunChartDataGenerator.GenerateThroughput(DeliveredEachDay), false, null));

            harness = new ServicePortHarness(Register);
            queue.RunIn(harness.NewScope);

            TheInstanceStarts();
            (leafUnit, upperUnit) = StoreTheUnits();
        }

        /// <summary>What every start of the instance does to the database it finds, the first one and each restart.</summary>
        public void TheInstanceStarts()
        {
            using var scope = harness.NewScope();
            DatabaseConfigurator.SeedDatabase(scope.ServiceProvider);
        }

        public ForecastOfARound EveryUnitRefreshes() => ARoundOf(leafUnit, upperUnit);

        public ForecastOfARound TheLeafUnitRefreshes() => ARoundOf(leafUnit);

        public void Dispose()
        {
            harness.Dispose();
            draws.Dispose();
        }

        private ForecastOfARound ARoundOf(params UnitId[] units)
        {
            time.Advance(BetweenTwoRounds);
            draws.Reset();
            using var scope = harness.NewScope();
            var recordedBefore = ForecastsRecorded().Count;

            foreach (var unit in units)
            {
                scope.ServiceProvider.GetRequiredService<IUnitRefresh>().TriggerUpdate(unit);
            }

            return new ForecastOfARound(draws.RunsBegun, [.. ForecastsRecorded().Skip(recordedBefore)]);
        }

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

        private static WorkItemBase AsTheTrackerHoldsIt(string referenceId, string type, string parent) => new()
        {
            ReferenceId = referenceId,
            Name = referenceId,
            Type = type,
            State = "New",
            StateCategory = StateCategories.ToDo,
            Order = "1",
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
