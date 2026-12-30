using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Modules.TrackerIntegration;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Application.Policies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Serilog;
using Serilog.Events;
using Serilog.Extensions.Logging;

namespace Lighthouse.Backend.Tests.Acceptance.ConnectionsOverGraphQl
{
    /// <summary>
    /// One connection with leaf units and upper units on it, with no web host. Saving the connection, telling the units, their
    /// refresh, the refresh log and the application's log are the product's own; an update runs as soon as it is queued, and the
    /// tracker is a stand-in that hangs each item under what the first source it was asked to read holds.
    /// </summary>
    internal sealed class UnitsThatFollowAConnection : IDisposable
    {
        public const string CausedBy = "Caused by";

        public const string ParentLink = "Parent Link";

        public const string ReleaseTrain = "Release Train";

        public const string TheTrackersOwnParent = "own parent";

        private const int TheConnection = 7;

        private const int RefreshesTheLogKeeps = 30;

        private static readonly Dictionary<string, int> Fields = new() { [CausedBy] = 101, [ParentLink] = 102, [ReleaseTrain] = 103 };

        private static readonly DateTime TheItemsLastChangedAt = new(2026, 9, 1, 8, 0, 0, DateTimeKind.Utc);

        private static readonly JsonSerializerOptions OnTheWire = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

        private readonly Mock<IWorkTrackingConnector> tracker = new();

        private readonly QueueThatRunsAtOnce queue = new();

        private readonly UnitEventsSeen seen = new();

        private readonly CapturedLogMessages log = new();

        private readonly Dictionary<string, UnitId> units = [];

        private readonly Dictionary<string, string> askedToRead = [];

        private readonly ServicePortHarness harness;

        private int refreshesBeforeTheSave;

        public UnitsThatFollowAConnection()
        {
            var scans = tracker.As<IIncrementalSource>();
            tracker.Setup(connector => connector.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
            tracker.Setup(connector => connector.GetWorkItemsForTeam(It.IsAny<TeamOnItsConnection>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((TeamOnItsConnection asked, CancellationToken _) => TheItemOf(asked));
            scans.Setup(connector => connector.SupportsIncrementalSync(It.IsAny<WorkTrackingSystemConnection>())).Returns(true);
            scans.Setup(connector => connector.SweepWorkItemsForTeam(It.IsAny<TeamOnItsConnection>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((TeamOnItsConnection asked, CancellationToken _) => [new RemoteRecordStamp(ItemOf(asked.Team.Name), TheItemsLastChangedAt)]);

            harness = new ServicePortHarness(Register);
            queue.RunIn(harness.NewScope);
            queue.NoteIn(seen);

            using var scope = harness.NewScope();
            DatabaseConfigurator.SeedDatabase(scope.ServiceProvider);
            StoreTheConnection(scope.ServiceProvider);
        }

        /// <summary>Every line about a changed default, as the console shows it.</summary>
        public IReadOnlyList<string> LinesAboutChangedDefaults
            => [.. log.At(LogEventLevel.Information).Where(line => line.Contains(" default ", StringComparison.Ordinal) && line.StartsWith("Connection \"", StringComparison.Ordinal))];

        /// <summary>The units the queue took since the connection was last saved, by name.</summary>
        public IReadOnlyList<string> UnitsQueued
            => [.. seen.Announcements.Where(line => line.StartsWith("queued ", StringComparison.Ordinal)).Select(NameOfTheQueuedUnit)];

        // --- Given ---

        public void ALeafUnit(string name, params string[] itsOwnSources) => Store(new Team { Name = name }, "Story", itsOwnSources);

        public void AnUpperUnit(string name, params string[] itsOwnSources) => Store(new Portfolio { Name = name }, "Epic", itsOwnSources);

        public void EveryLeafUnitWasRefreshedOnce()
        {
            foreach (var unit in units.Values.Where(unit => !unit.Level.IsUpper))
            {
                Refresh(unit);
            }
        }

        // --- When ---

        /// <summary>The connection is read as a client reads it, the client changes its defaults, and the whole is sent back.</summary>
        public async Task WhenTheConnectionIsSaved(Action<JsonObject> changeTheDefaults, bool andUnitsUpdated)
        {
            var read = WhatAClientReads();
            changeTheDefaults(read["defaults"]!.AsObject());
            var sent = read.Deserialize<WorkTrackingSystemConnectionDto>(OnTheWire)!;
            seen.Forget();
            log.Clear();
            refreshesBeforeTheSave = Refreshes().Count;

            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<ConnectionChanges>().Edit(sent.ToEdit(TheConnection, andUnitsUpdated));

            Assert.That(outcome, Is.InstanceOf<ConnectionChangeOutcome.Stored>(), "The save the scenario is about was refused.");
        }

        public void WhenTheNextScheduledRefreshOf(string unit) => Refresh(units[unit]);

        // --- Then ---

        public string[] TheLeafDefault() => SourcesIn(WhatAClientReads()["defaults"]!["parentSourcesForTeams"]);

        public string[] TheUpperDefault() => SourcesIn(WhatAClientReads()["defaults"]!["parentSourcesForPortfolios"]);

        /// <summary>The sources stored for the unit itself, in order; none when it follows the connection.</summary>
        public string[] TheOwnSourcesOf(string unit)
        {
            using var scope = harness.NewScope();
            var stored = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Set<Team>().AsNoTracking().Single(leaf => leaf.Name == unit);
            return [.. (stored.ParentSources?.Entries ?? []).Select(NameOf)];
        }

        /// <summary>The one field a client that does not know the lists reads, for the leaf units and for the upper units.</summary>
        public (string? LeafUnits, string? UpperUnits) TheSingleFieldAnOldClientReads()
        {
            var defaults = WhatAClientReads()["defaults"]!;
            return (NameOf(defaults["parentOverrideForTeams"]), NameOf(defaults["parentOverrideForPortfolios"]));
        }

        /// <summary>The refreshes since the connection was last saved, each as the unit's name and how much it downloaded.</summary>
        public string[] RefreshesSinceTheSave() => [.. Refreshes().Skip(refreshesBeforeTheSave).Select(entry => $"{entry.EntityName} {entry.Mode}")];

        /// <summary>The sources the tracker was last asked to read a parent from for this unit, in order.</summary>
        public string WhatTheTrackerWasAskedToReadFor(string unit) => askedToRead.GetValueOrDefault(unit, "never asked");

        public string WhereTheItemOfHangs(string unit)
        {
            using var scope = harness.NewScope();
            var item = ItemOf(unit);
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkItems.AsNoTracking().Single(stored => stored.ReferenceId == item).ParentReferenceId;
        }

        /// <summary>The field that names an item's parent holds this on every item, so an item says which field placed it.</summary>
        public static string TheParentIn(string source) => $"PAY-{Fields.GetValueOrDefault(source)}";

        // --- What a client sends ---

        public static JsonArray AsSent(params string[] sources)
            => [.. sources.Select(source => source == TheTrackersOwnParent
                ? new JsonObject { ["kind"] = "TrackerParent" }
                : new JsonObject { ["kind"] = "AdditionalField", ["additionalFieldDefinitionId"] = Fields[source] })];

        public static int NumberOf(string field) => Fields[field];

        public void Dispose() => harness.Dispose();

        // --- Behind the steps ---

        private static string ItemOf(string unit) => $"{unit}-1";

        private static string[] SourcesIn(JsonNode? list)
            => [.. (list as JsonArray ?? []).Select(entry => entry!["kind"]!.GetValue<string>() == "TrackerParent" ? TheTrackersOwnParent : NameOf(entry["additionalFieldDefinitionId"])!)];

        private static string? NameOf(JsonNode? field) => field is null ? null : NameOf(field.GetValue<int>());

        private static string NameOf(int field) => Fields.Single(known => known.Value == field).Key;

        private static string NameOf(ParentSourceEntry source) => source.AdditionalFieldDefinitionId is { } field ? NameOf(field) : TheTrackersOwnParent;

        private string NameOfTheQueuedUnit(string line)
        {
            var words = line.Split(' ');
            var isUpper = words[1] != $"{UpdateType.Team}";
            return units.Single(unit => unit.Value.Level.IsUpper == isUpper && $"{unit.Value.Number}" == words[2]).Key;
        }

        private JsonObject WhatAClientReads()
        {
            using var scope = harness.NewScope();
            var connection = scope.ServiceProvider.GetRequiredService<IConnectionReader>().Find(TheConnection)!;
            return JsonSerializer.SerializeToNode(new WorkTrackingSystemConnectionDto(connection), OnTheWire)!.AsObject();
        }

        private List<RefreshLog> Refreshes()
        {
            using var scope = harness.NewScope();
            return [.. scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().RefreshLogs.AsNoTracking().OrderBy(entry => entry.Id)];
        }

        private void Refresh(UnitId unit)
        {
            using var scope = harness.NewScope();
            scope.ServiceProvider.GetRequiredService<IUnitRefresh>().TriggerUpdate(unit);
        }

        private List<WorkItem> TheItemOf(TeamOnItsConnection asked)
        {
            var sources = asked.TheEffectiveParentSources().Entries.Select(NameOf).ToList();
            askedToRead[asked.Team.Name] = string.Join(", ", sources);
            return
            [
                new WorkItem(new WorkItemBase
                {
                    ReferenceId = ItemOf(asked.Team.Name),
                    Name = "Pay by card",
                    Type = "Story",
                    State = "In Progress",
                    StateCategory = StateCategories.Doing,
                    Order = "1",
                    StartedDate = TheItemsLastChangedAt,
                    ParentReferenceId = TheParentIn(sources[0]),
                }, asked.Team)
                {
                    LastChangedRemote = TheItemsLastChangedAt,
                },
            ];
        }

        private static void StoreTheConnection(IServiceProvider services)
        {
            var connection = new WorkTrackingSystemConnection { Id = TheConnection, Name = "Payments", WorkTrackingSystem = WorkTrackingSystems.Jira };
            connection.AdditionalFieldDefinitions.AddRange(Fields.Select(field => new AdditionalFieldDefinition { Id = field.Value, DisplayName = field.Key, Reference = $"customfield_{field.Value}" }));
            var database = services.GetRequiredService<LighthouseAppContext>();
            database.Add(connection);
            database.SaveChanges();
        }

        private void Store(Unit unit, string itemType, string[] itsOwnSources)
        {
            unit.WorkTrackingSystemConnectionId = TheConnection;
            unit.DataRetrievalValue = $"project = \"{unit.Name}\"";
            unit.WorkItemTypes = [itemType];
            unit.ToDoStates = ["New"];
            unit.DoingStates = ["In Progress"];
            unit.DoneStates = ["Done"];
            if (itsOwnSources.Length > 0)
            {
                unit.OwnParentSources(ParentSources.Of(itsOwnSources.Select(source => ParentSourceEntry.Field(Fields[source]))).List!);
            }

            using var scope = harness.NewScope();
            var database = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            database.Add(unit);
            database.SaveChanges();
            units[unit.Name] = UnitId.Of(unit);
        }

        private void Register(IServiceCollection services)
        {
            services.AddTrackerIntegration(new ConfigurationBuilder().Build());
            services.AddOrganisationSetup();
            services.AddOptionalFeatureAndTerminologySeeding();
            services.AddOrganisationStructure();
            services.AddWorkItems();
            services.AddPromises();
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();
            UpgradeFixture.RegisterTheForecastingInstallation(services, DateOnly.FromDateTime(TestToday.FrozenNow.UtcDateTime));

            // After the installation, which registers a forecast of its own: here the refresh is composed as the product composes it.
            services.AddForecasting();
            services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
            services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
            services.AddScoped(_ => Mock.Of<IAppSettingService>(settings => settings.GetRefreshLogRetentionRuns() == RefreshesTheLogKeeps));
            services.AddScoped(_ => Mock.Of<IConnectionHealthCheck>());
            services.AddScoped(_ => Mock.Of<IForecastUpdater>());
            services.AddScoped(_ => Mock.Of<IWorkTrackingConnectorFactory>(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>()) == tracker.Object));

            services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();
            services.AddScoped<IDomainEventHandler<ConnectionFetchShapeChanged>, ConnectionFetchShapeChangedUpdateTriggerHandler>();
            services.AddSingleton<TeamUpdater>();
            services.AddSingleton<UpperUnitUpdater>();
            services.AddSingleton<IUpdateQueueService>(queue);
            services.AddSingleton<IUpdateStatusStore>(provider => new InProcessUpdateStatusStore(new ConcurrentDictionary<UpdateKey, UpdateStatus>(), provider.GetRequiredService<ILighthouseClock>()));
            services.AddSingleton<ILoggerFactory>(_ => new SerilogLoggerFactory(new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(log).CreateLogger(), dispose: true));
        }
    }
}
