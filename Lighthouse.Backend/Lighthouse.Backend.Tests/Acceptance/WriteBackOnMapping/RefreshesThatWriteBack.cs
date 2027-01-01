using System.Collections.Concurrent;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Application.Policies;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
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
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DatabaseManagement;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Serilog;
using Serilog.Extensions.Logging;

using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lighthouse.Backend.Tests.Acceptance.WriteBackOnMapping
{
    /// <summary>
    /// The scheduled refreshes of one installation, run by the product's update queue with no web host, so that what
    /// one refresh round collects reaches the tracker the way it does in the product. The tracker, the licence and
    /// the three services that read from the tracker or draw a forecast are doubles, so every recorded call of the
    /// tracker is a write-back. The two that read answer only once everything a round asks for is in the queue, so units
    /// refreshed together overlap every time.
    /// </summary>
    internal sealed class RefreshesThatWriteBack : IDisposable
    {
        public const string FieldReference = "customfield_10042";

        public const string ForecastFieldReference = "customfield_10099";

        public const string StaleSize = "1";

        public const string StaleForecast = "1999-01-01";

        private static readonly TimeSpan TheLongestARefreshTakes = TimeSpan.FromSeconds(30);

        private readonly Mock<IForecastService> forecasting = new();

        private readonly Mock<IWorkTrackingConnector> connector = new();

        private readonly Mock<IUpperUnitRefresh> upperUnitRefresh = new();

        private readonly Mock<ILeafUnitRefresh> leafUnitRefresh = new();

        private readonly ServicePortHarness harness;

        private Exception? writeFailure;

        private TaskCompletionSource everythingIsAskedFor = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private int turnsWaitedFor;

        public RefreshesThatWriteBack()
        {
            connector.As<IWriteBackTarget>()
                .Setup(target => target.WriteFieldsToWorkItems(It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<WriteBackFieldUpdate>>()))
                .Returns((WorkTrackingSystemConnection _, IReadOnlyList<WriteBackFieldUpdate> updates) => Answer(updates));

            upperUnitRefresh.Setup(refresh => refresh.UpdateFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>())).Returns(NothingNewOnceEverythingIsAskedFor);
            leafUnitRefresh.Setup(refresh => refresh.UpdateWorkItemsForTeam(It.IsAny<TeamOnItsConnection>())).Returns(NothingNewOnceEverythingIsAskedFor);

            harness = new ServicePortHarness(Register);

            using var scope = harness.NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                seeder.Seed().GetAwaiter().GetResult();
            }
        }

        /// <summary>Every call of the tracker, in order, with what it carried.</summary>
        public List<IReadOnlyList<WriteBackFieldUpdate>> Writes { get; } = [];

        public CapturedLogMessages Logs { get; } = new();

        /// <summary>Every new delivery date that was announced; nothing stores how often that happened.</summary>
        public CapturedDomainEvents Announcements { get; } = new();

        public NotificationSuppression Suppression { get; set; } = NotificationSuppression.Suppressed;

        public string? RefusedField { get; set; }

        public void TheTrackerIsUnreachable() => writeFailure = new HttpRequestException("The tracker is unreachable");

        public void TheTrackerIsReachableAgain() => writeFailure = null;

        public UpperUnitThatWritesBack AnUpperUnitWhoseSizeAndForecastAreWrittenBack(WorkTrackingSystems system = WorkTrackingSystems.Jira)
        {
            var size = new AdditionalFieldDefinition { Reference = FieldReference, DisplayName = "Size" };
            var forecast = new AdditionalFieldDefinition { Reference = ForecastFieldReference, DisplayName = "Forecast" };
            var connectionId = AConnection(system,
                (size, WriteBackValueSource.FeatureSize, WriteBackAppliesTo.Portfolio, WriteBackTargetValueType.FormattedText),
                (forecast, WriteBackValueSource.ForecastPercentile85, WriteBackAppliesTo.Portfolio, WriteBackTargetValueType.Date));

            using var scope = harness.NewScope();
            var unit = Configure(new Portfolio { Name = "Checkout" }, connectionId, "Epic", scope.ServiceProvider);
            var units = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
            units.Add(unit);
            units.Save().GetAwaiter().GetResult();

            return new UpperUnitThatWritesBack(unit.Id, size.Id, forecast.Id, ALeafUnit(connectionId));
        }

        public LeafUnitThatWritesBack ALeafUnitWhoseItemAgeIsWrittenBack()
        {
            var age = new AdditionalFieldDefinition { Reference = FieldReference, DisplayName = "Age" };
            var connectionId = AConnection(WorkTrackingSystems.Jira,
                (age, WriteBackValueSource.WorkItemAgeCycleTime, WriteBackAppliesTo.Team, WriteBackTargetValueType.FormattedText));

            return new LeafUnitThatWritesBack(ALeafUnit(connectionId), age.Id);
        }

        public void AnItemWhoseStoredSizeAndForecastAreBothOutOfDate(UpperUnitThatWritesBack unit, string referenceId, int size, int furtherLeafUnits = 0)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var leafUnits = services.GetRequiredService<IRepository<Team>>();
            var firstLeafUnit = leafUnits.GetById(unit.LeafUnitId)!;
            var feature = new Feature(firstLeafUnit, size)
            {
                Name = $"Feature {referenceId}",
                ReferenceId = referenceId,
                Type = "Epic",
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                Order = "1",
            };
            feature.UpperUnits.Add(services.GetRequiredService<IRepository<Portfolio>>().GetById(unit.Id)!);
            for (var further = 0; further < furtherLeafUnits; further++)
            {
                var leafUnit = leafUnits.GetById(ALeafUnit(firstLeafUnit.WorkTrackingSystemConnectionId))!;
                feature.FeatureWork.Add(new FeatureWork(leafUnit, size, size, feature));
            }

            feature.AdditionalFieldValues[unit.SizeFieldId] = StaleSize;
            feature.AdditionalFieldValues[unit.ForecastFieldId] = StaleForecast;

            var features = services.GetRequiredService<IRepository<Feature>>();
            features.Add(feature);
            features.Save().GetAwaiter().GetResult();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(services.GetRequiredService<LighthouseAppContext>());
        }

        public void AWorkItemWhoseStoredAgeIsOutOfDate(LeafUnitThatWritesBack unit, string referenceId, int ageInDays)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var workItem = new WorkItem
            {
                Name = $"Work item {referenceId}",
                ReferenceId = referenceId,
                Type = "Story",
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                TeamId = unit.Id,
                ParentReferenceId = string.Empty,
                Order = string.Empty,
                StartedDate = services.GetRequiredService<ILighthouseClock>().TodayAsUtcMidnight.AddDays(-ageInDays),
            };
            workItem.AdditionalFieldValues[unit.FieldId] = StaleSize;

            var workItems = services.GetRequiredService<IWorkItemRepository>();
            workItems.Add(workItem);
            workItems.Save().GetAwaiter().GetResult();
        }

        /// <summary>The forecast service stores forecasts and the write-back reads them back; the double stores a fixed number of days.</summary>
        public void TheForecastRunCompletesIn(int days)
        {
            forecasting
                .Setup(service => service.UpdateForecastsForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
                .Callback((Portfolio unit, DateOnly _, CancellationToken _) =>
                {
                    using var scope = harness.NewScope();
                    var store = scope.ServiceProvider.GetRequiredService<IItemForecastStore>();
                    var items = scope.ServiceProvider.GetRequiredService<IFeatureListReader>().FeaturesOfUpperUnit(unit.Id);
                    var forecasts = store.ForecastsToReplace([.. items.Select(item => item.Id)], CancellationToken.None).GetAwaiter().GetResult();

                    foreach (var forecast in forecasts.Values)
                    {
                        var simulation = new SimulationResult();
                        simulation.SimulationResults[days] = 100;
                        forecast.ReplaceCompletion([new WhenForecast(simulation, TestToday.FrozenNow.UtcDateTime) { HasSufficientData = true }]);
                    }

                    store.SaveReplaced(CancellationToken.None).GetAwaiter().GetResult();
                })
                .ReturnsAsync(ForecastServiceDoubles.Computed);
        }

        public Task TheScheduledRefreshRuns(UpperUnitThatWritesBack unit)
            => Run(services => services.GetRequiredService<IUnitRefresh>().TriggerUpdate(UnitId.ForPortfolio(unit.Id)));

        public Task TheForecastRefreshRunsOnItsOwn(UpperUnitThatWritesBack unit)
            => Run(services => services.GetRequiredService<IForecastUpdater>().TriggerUpdate(unit.Id));

        public Task TheScheduledRefreshRuns(LeafUnitThatWritesBack unit)
            => Run(services => services.GetRequiredService<IUnitRefresh>().TriggerUpdate(UnitId.ForTeam(unit.Id)));

        /// <summary>What the two background loops do: every leaf unit is asked for, then every upper unit.</summary>
        public Task TheScheduledRefreshOfEveryUnitRuns()
            => Run(services =>
            {
                var units = services.GetRequiredService<IUnitReader>();
                Refresh(services, [.. units.AllTeams().Select(unit => UnitId.ForTeam(unit.Id)), .. units.AllPortfolios().Select(unit => UnitId.ForPortfolio(unit.Id))]);
            });

        public Task TheScheduledRefreshRunsTogetherWithTheOneOfItsLeafUnit(UpperUnitThatWritesBack unit)
            => Run(services => Refresh(services, [UnitId.ForPortfolio(unit.Id), UnitId.ForTeam(unit.LeafUnitId)]));

        public int TimesTheForecastWasDrawnFor(UpperUnitThatWritesBack unit)
            => forecasting.Invocations.Count(call => call.Arguments is [Portfolio drawn, ..] && drawn.Id == unit.Id);

        public string? TheStoredValueOf(string referenceId, int fieldId)
        {
            using var scope = harness.NewScope();
            var database = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var values = database.Features.FirstOrDefault(item => item.ReferenceId == referenceId)?.AdditionalFieldValues
                ?? database.WorkItems.FirstOrDefault(item => item.ReferenceId == referenceId)?.AdditionalFieldValues;

            return values != null && values.TryGetValue(fieldId, out var value) ? value : null;
        }

        public bool TheRoundOfWasRecorded(UpperUnitThatWritesBack unit)
        {
            using var scope = harness.NewScope();

            return scope.ServiceProvider.GetRequiredService<IRefreshLogService>().GetRefreshLogs()
                .Any(entry => entry.Type == RefreshType.Portfolio && entry.EntityId == unit.Id);
        }

        public string DescribeWrites()
            => string.Join(" | ", Writes.Select(write =>
                string.Join(", ", write.Select(update => $"{update.WorkItemId}/{update.TargetFieldReference}={update.Value}"))));

        public void Dispose() => harness.Dispose();

        private Task<WriteBackResult> Answer(IReadOnlyList<WriteBackFieldUpdate> updates)
        {
            Writes.Add([.. updates]);

            if (writeFailure != null)
            {
                throw writeFailure;
            }

            return Task.FromResult(new WriteBackResult
            {
                ItemResults = [.. updates.Select(update => new WriteBackItemResult
                {
                    WorkItemId = update.WorkItemId,
                    TargetFieldReference = update.TargetFieldReference,
                    Success = update.TargetFieldReference != RefusedField,
                    ErrorMessage = update.TargetFieldReference == RefusedField ? "Field is not on the screen" : null,
                    NotificationSuppression = Suppression,
                })],
            });
        }

        private int AConnection(WorkTrackingSystems system, params (AdditionalFieldDefinition Field, WriteBackValueSource Source, WriteBackAppliesTo AppliesTo, WriteBackTargetValueType Type)[] mappings)
        {
            var connection = new WorkTrackingSystemConnection { Name = $"Connection {Guid.NewGuid():N}", WorkTrackingSystem = system };

            foreach (var (field, source, appliesTo, type) in mappings)
            {
                connection.AdditionalFieldDefinitions.Add(field);
                connection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition
                {
                    ValueSource = source,
                    AppliesTo = appliesTo,
                    AdditionalFieldDefinition = field,
                    TargetValueType = type,
                });
            }

            using var scope = harness.NewScope();
            var connections = scope.ServiceProvider.GetRequiredService<IRepository<WorkTrackingSystemConnection>>();
            connections.Add(connection);
            connections.Save().GetAwaiter().GetResult();

            return connection.Id;
        }

        private int ALeafUnit(int connectionId)
        {
            using var scope = harness.NewScope();
            var unit = Configure(new Team { Name = $"Unit {Guid.NewGuid():N}" }, connectionId, "Story", scope.ServiceProvider);
            var units = scope.ServiceProvider.GetRequiredService<IRepository<Team>>();
            units.Add(unit);
            units.Save().GetAwaiter().GetResult();

            return unit.Id;
        }

        private static TUnit Configure<TUnit>(TUnit unit, int connectionId, string itemType, IServiceProvider services)
            where TUnit : Unit
        {
            unit.StoredOn = services.GetRequiredService<IRepository<WorkTrackingSystemConnection>>().GetById(connectionId)!;
            unit.DoneItemsCutoffDays = 365;
            unit.DataRetrievalValue = "project = TEST";
            unit.WorkItemTypes = [itemType];
            unit.ToDoStates = ["New"];
            unit.DoingStates = ["In Progress"];
            unit.DoneStates = ["Done"];
            unit.UpdateTime = services.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;

            return unit;
        }

        private static void Refresh(IServiceProvider services, IReadOnlyList<UnitId> units)
        {
            foreach (var unit in units)
            {
                services.GetRequiredService<IUnitRefresh>().TriggerUpdate(unit);
            }
        }

        private async Task<SyncOutcome> NothingNewOnceEverythingIsAskedFor()
        {
            await everythingIsAskedFor.Task;

            return SyncOutcome.None;
        }

        private async Task Run(Action<IServiceProvider> trigger)
        {
            using var scope = harness.NewScope();

            everythingIsAskedFor = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            trigger(scope.ServiceProvider);
            everythingIsAskedFor.SetResult();

            using var tooLong = new CancellationTokenSource(TheLongestARefreshTakes);
            try
            {
                await TheQueueOwesNothingMore(scope.ServiceProvider, tooLong.Token);
            }
            catch (OperationCanceledException) when (tooLong.IsCancellationRequested)
            {
                Assert.Fail("The update queue did not go idle, so the refresh never completed.");
            }
        }

        /// <summary>
        /// A forecast that waits for a leaf unit is held outside the queue, and between leaving the hold and joining the
        /// queue it is in neither. The queue runs one thing at a time, so a turn of our own only comes once the work
        /// before it has let go of what it held; the second quiet turn lets a write that work left behind go out as well.
        /// </summary>
        private async Task TheQueueOwesNothingMore(IServiceProvider services, CancellationToken tooLong)
        {
            var queue = services.GetRequiredService<IUpdateQueueService>();
            var statuses = services.GetRequiredService<IUpdateStatusStore>();
            var forecastsThatMayBeHeld = services.GetRequiredService<IUnitReader>().AllPortfolios().Select(unit => new UpdateKey(UpdateType.Forecasts, unit.Id)).ToList();
            var quietTurns = 0;

            while (quietTurns < 2)
            {
                tooLong.ThrowIfCancellationRequested();
                await queue.EnqueueAndAwaitAsync(UpdateType.Forecasts, int.MaxValue - turnsWaitedFor++, _ => Task.CompletedTask, tooLong);
                quietTurns = statuses.HasActiveWork() || forecastsThatMayBeHeld.Exists(queue.IsHeld) ? 0 : quietTurns + 1;
            }
        }

        private void Register(IServiceCollection services)
        {
            var today = DateOnly.FromDateTime(TestToday.FrozenNow.UtcDateTime);

            services.AddWorkItems();
            services.AddForecasting();
            services.AddPromises();
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();
            UpgradeFixture.RegisterTheForecastingInstallation(services, today);

            services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
            services.AddScoped<TeamRepository>();
            services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
            services.AddScoped<PortfolioRepository>();
            services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IRepository<Feature>, FeatureRepository>();
            services.AddScoped<IRefreshLogStore, RefreshLogStore>();
            services.AddScoped<IRefreshLogService, RefreshLogService>();
            services.AddScoped<IRepository<WorkTrackingSystemConnection>, WorkTrackingSystemConnectionRepository>();
            services.AddScoped<ITerminologyStore, TerminologyStore>();
            services.AddScoped<TerminologySeeder>();
            services.AddScoped<ITerminologyService, TerminologyService>();
            services.AddScoped<SetUpLicence>();
            services.TryAddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
            services.AddScoped<IRuleEvaluator<Feature>, RuleEvaluator<Feature>>();
            services.AddScoped<IRuleFieldProvider<Feature>, FeatureFieldProvider>();
            services.AddScoped(_ => Mock.Of<IOAuthCredentialReader>());
            services.AddScoped(_ => Mock.Of<IConnectionHealthCheck>());

            services.AddScoped(_ => forecasting.Object);
            services.AddScoped(_ => upperUnitRefresh.Object);
            services.AddScoped(_ => leafUnitRefresh.Object);
            services.AddScoped<IDomainEventHandler<TeamDataRefreshed>, TeamDataRefreshedForecastTriggerHandler>();
            services.AddScoped<IDomainEventHandler<PortfolioForecastsUpdated>>(_ => new CapturingDomainEventHandler<PortfolioForecastsUpdated>(Announcements));
            services.AddScoped(_ => Mock.Of<IWorkTrackingConnectorFactory>(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>()) == connector.Object));

            services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();
            services.AddSingleton<TeamUpdater>();
            services.AddSingleton<UpperUnitUpdater>();
            services.AddSingleton<IUpdateStatusStore>(provider => new InProcessUpdateStatusStore(new ConcurrentDictionary<UpdateKey, UpdateStatus>(), provider.GetRequiredService<ILighthouseClock>()));
            services.AddSingleton<DatabaseMaintenanceGate>();
            services.AddSingleton<IUpdateQueueService>(TheProductsQueue);

            // Some outcomes reach an administrator only as a warning, so the whole pipeline writes into one capture.
            services.AddSingleton<ILoggerFactory>(_ => new SerilogLoggerFactory(
                new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(Logs).CreateLogger(),
                dispose: true));
        }

        private static UpdateQueueService TheProductsQueue(IServiceProvider services)
        {
            var hub = new Mock<IHubContext<UpdateNotificationHub>>();
            hub.Setup(context => context.Clients.Group(It.IsAny<string>())).Returns(Mock.Of<IClientProxy>());

            return new UpdateQueueService(
                services.GetRequiredService<ILogger<UpdateQueueService>>(),
                hub.Object,
                new UpdateSubstrate(services.GetRequiredService<IUpdateStatusStore>(), new InProcessUpdateExecutionLock(), new InProcessUpdateCompletionNotifier(), new InProcessUpdateCancellationNotifier()),
                services.GetRequiredService<IServiceScopeFactory>(),
                services.GetRequiredService<DatabaseMaintenanceGate>(),
                services.GetRequiredService<Lighthouse.Backend.Modules.Forecasting.Application.WriteBack.WriteBackRoundContext>(),
                services.GetRequiredService<UpdateCancellationContext>());
        }
    }
}
