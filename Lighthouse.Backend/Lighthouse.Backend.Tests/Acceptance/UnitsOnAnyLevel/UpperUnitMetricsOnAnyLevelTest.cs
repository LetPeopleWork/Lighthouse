using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.Architecture;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.UnitsOnAnyLevel
{
    /// <summary>
    /// A unit on any level above the Teams has today's metrics with its history. The installation is the upgrade
    /// fixture's, whose Initiatives hold Epics, with a level of Programs (items: Changes) and a level of Value Streams
    /// above it. The Digital Program holds three closed Changes: CH-1 with the three Epics EP-1 to EP-3 below it (EP-1
    /// done), CH-2 with the two Epics EP-4 and EP-5, and CH-3 with nothing below it. The Epics belong to the Checkout
    /// Initiative and hold 5, 4, 4, 3 and 4 Work Items, so a size taken from the Work Items below a Change differs from
    /// the number of Epics below it. The scenarios refresh a unit and read its metrics through the metrics routes of
    /// the product, built in-process with no web host.
    /// </summary>
    [TestFixture]
    public class UpperUnitMetricsOnAnyLevelTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly DateTime WindowStart = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime WindowEnd = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime ClosedInTheWindow = new(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc);

        private static readonly LevelId Initiatives = LevelId.Portfolio;

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly LevelId ValueStreams = LevelId.FromNumber(4);

        private static readonly string[] TeamNames = ["Atlas", "Borealis"];

        private static IReadOnlyList<ServiceDescriptor> recordersOfARefresh = [];

        private ServicePortHarness harness = null!;

        [OneTimeSetUp]
        public void ReadTheReactionsToARefreshTheStartUpCodeRegisters()
        {
            recordersOfARefresh = [.. StartUpDomainEventHandlers.RegistrationsOf(typeof(UnitItemsRefreshed))
                .Where(registration => registration.ImplementationType is { } type
                    && (type.Name.EndsWith("RecordingHandler", StringComparison.Ordinal) || type.Name.EndsWith("InvalidationHandler", StringComparison.Ordinal)))];
        }

        [SetUp]
        public async Task GiveTheScenarioItsInstallation()
        {
            var queue = new QueueThatRunsAtOnce();
            harness = new ServicePortHarness(services =>
            {
                services.AddForecasting();
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddLeafCapacity();
                services.AddDefaultSizeGuess();
                services.AddForecastFingerprint();
                UpgradeFixture.RegisterTheForecastingInstallation(services, Today);
                foreach (var recorder in recordersOfARefresh)
                {
                    services.Add(recorder);
                }
            });
            queue.RunIn(harness.NewScope);

            await GivenTheInstallationHasProgramsAndValueStreams();
            GivenTheTeamsAtlasAndBorealis();
            GivenTheDigitalProgramWithItsChangesAndTheEpicsBelowThem();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        /// <summary>L1/F109: a level-3 unit's snapshots are stored under its own level and read back as its history.</summary>
        [Test]
        public async Task A_Programs_refresh_keeps_its_daily_history_under_the_Program_level()
        {
            var digital = UnitNamed(Programs, "Digital");

            await WhenTheUnitIsRefreshed(digital);

            ThenEveryStoredSnapshotOfTheUnitCarries(digital);
            ThenItsHistoryShowsToday(digital);
        }

        /// <summary>L1/F108: a level-2 unit's snapshots keep the level-2 place they always had.</summary>
        [Test]
        public async Task An_Initiatives_refresh_keeps_its_daily_history_under_the_Initiative_level()
        {
            var checkout = UnitNamed(Initiatives, "Checkout");

            await WhenTheUnitIsRefreshed(checkout);

            ThenEveryStoredSnapshotOfTheUnitCarries(checkout);
            ThenItsHistoryShowsToday(checkout);
        }

        /// <summary>L1/F110: two units of level 4 refreshed on the same day each keep their own row under level 4.</summary>
        [Test]
        public async Task Two_Value_Streams_refreshed_on_the_same_day_each_keep_their_own_history()
        {
            var growth = GivenAUnitOn(ValueStreams, "Growth");
            var reach = GivenAUnitOn(ValueStreams, "Reach");

            await WhenTheUnitIsRefreshed(growth);
            await WhenTheUnitIsRefreshed(reach);

            using (Assert.EnterMultipleScope())
            {
                ThenEveryStoredSnapshotOfTheUnitCarries(growth);
                ThenEveryStoredSnapshotOfTheUnitCarries(reach);
                ThenItsHistoryShowsToday(growth);
                ThenItsHistoryShowsToday(reach);
            }
        }

        /// <summary>L2/F197, L2/F198: the size of a closed Change is the number of Epics one level below it; one with nothing below is left out.</summary>
        [Test]
        public async Task The_size_percentiles_of_a_Program_count_the_Epics_below_its_closed_Changes()
        {
            var digital = UnitNamed(Programs, "Digital");

            var percentiles = await WhenTheSizePercentilesAreRead(digital);

            // The sizes are 3 and 2; under the nearest-rank percentiles every percentile of two values falls on the smaller.
            ThenTheSizePercentilesAre(digital, percentiles, 2, 2, 2, 2);
        }

        /// <summary>L2/F197, L2/F198: the size scatter shows each closed Change with the number of Epics below it.</summary>
        [Test]
        public async Task The_size_scatter_of_a_Program_shows_each_Change_with_the_number_of_Epics_below_it()
        {
            var digital = UnitNamed(Programs, "Digital");

            var scatter = await WhenTheSizeScatterIsRead(digital);

            Assert.That(
                scatter.Where(point => point.Size > 0).ToDictionary(point => point.ReferenceId, point => point.Size),
                Is.EquivalentTo(new Dictionary<string, int> { ["CH-1"] = 3, ["CH-2"] = 2 }),
                $"WHAT: the size scatter of Digital shows {Describe(scatter)}, expected CH-1 with 3 and CH-2 with 2 and no other sized point. WHY: on a level above the Epics the size of an item is the number of its children one level below, done or not, not the Work Items further down. HOW: read the sizes of the Program's items by their position, counting the items one level below for an item above the Epics.");
        }

        /// <summary>L2/F199: an Initiative right above the Teams keeps sizing its Epics by their Work Items.</summary>
        [Test]
        public async Task The_size_metrics_of_an_Initiative_keep_counting_the_Work_Items_of_its_Epics()
        {
            var checkout = UnitNamed(Initiatives, "Checkout");

            var percentiles = await WhenTheSizePercentilesAreRead(checkout);
            var scatter = await WhenTheSizeScatterIsRead(checkout);

            using (Assert.EnterMultipleScope())
            {
                ThenTheSizePercentilesAre(checkout, percentiles, 5, 5, 5, 5);
                Assert.That(
                    scatter.ToDictionary(point => point.ReferenceId, point => point.Size),
                    Is.EquivalentTo(new Dictionary<string, int> { ["EP-1"] = 5, ["EP-2"] = 4, ["EP-3"] = 4, ["EP-4"] = 3, ["EP-5"] = 4 }),
                    $"WHAT: the size scatter of Checkout shows {Describe(scatter)}, expected the Epics with 5, 4, 4, 3 and 4. WHY: right above the Teams an item's size stays the number of its Work Items. HOW: keep the Work Item count for items whose children are Work Items.");
            }
        }

        // --- Given ---

        private async Task GivenTheInstallationHasProgramsAndValueStreams()
        {
            using (var scope = harness.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);
            }

            using (var starting = harness.NewScope())
            {
                await starting.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                foreach (var seeder in starting.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            await GivenALevelWasAddedOnTop(new LevelNames("Program", "Programs", "Change", "Changes"));
            await GivenALevelWasAddedOnTop(new LevelNames("Value Stream", "Value Streams", "Capability", "Capabilities"));

            using var mapping = harness.NewScope();
            await mapping.ServiceProvider.GetRequiredService<IConnectionMappingStore>().Save(
                ConnectionMapping.From(JiraId(mapping.ServiceProvider), new Dictionary<LevelId, IReadOnlyList<string>>
                {
                    [LevelId.Team] = ["User Story", "Bug"],
                    [Initiatives] = ["Epic"],
                    [Programs] = ["Change"],
                    [ValueStreams] = ["Story"],
                }),
                CancellationToken.None);
        }

        private async Task GivenALevelWasAddedOnTop(LevelNames names)
        {
            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(names);
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"a level of {names.UnitPlural} must be added on top before the scenario's step; the add answered {outcome}");
        }

        private void GivenTheTeamsAtlasAndBorealis()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var jira = JiraId(scope.ServiceProvider);
            context.Teams.AddRange(TeamNames.Select(name => new Team
            {
                Name = name,
                WorkTrackingSystemConnectionId = jira,
                DataRetrievalValue = $"team = {name}",
                WorkItemTypes = ["User Story"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
            }));
            context.SaveChanges();
        }

        private void GivenTheDigitalProgramWithItsChangesAndTheEpicsBelowThem()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var checkout = context.Portfolios.Single(unit => unit.Name == "Checkout");
            var digital = AUnitOn(Programs, "Digital", JiraId(scope.ServiceProvider));
            context.Portfolios.Add(digital);
            context.SaveChanges();

            var teams = context.Teams.ToDictionary(team => team.Name);
            context.Features.AddRange(
                AClosedItem("EP-1", "CH-1", checkout, (teams["Atlas"], 5)),
                AnOpenItem("EP-2", "CH-1", checkout, (teams["Borealis"], 4)),
                AnOpenItem("EP-3", "CH-1", checkout, (teams["Atlas"], 4)),
                AnOpenItem("EP-4", "CH-2", checkout, (teams["Borealis"], 3)),
                AnOpenItem("EP-5", "CH-2", checkout, (teams["Atlas"], 4)),
                AClosedItem("CH-1", string.Empty, digital),
                AClosedItem("CH-2", string.Empty, digital),
                AClosedItem("CH-3", string.Empty, digital));
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);
        }

        private UnitId GivenAUnitOn(LevelId level, string name)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var unit = AUnitOn(level, name, JiraId(scope.ServiceProvider));
            context.Portfolios.Add(unit);
            context.SaveChanges();
            return new UnitId(level, unit.Id);
        }

        // --- When ---

        private async Task WhenTheUnitIsRefreshed(UnitId unit)
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>().PublishAsync(TheRefreshOf(unit));
        }

        private async Task<IReadOnlyList<PercentileValue>> WhenTheSizePercentilesAreRead(UnitId unit)
        {
            using var scope = harness.NewScope();
            var answer = await Task.FromResult(TheMetricsRoutes(scope.ServiceProvider).GetSizePercentiles(unit.Number, WindowStart, WindowEnd));
            return [.. ValueOf(answer)];
        }

        private async Task<IReadOnlyList<FeatureDto>> WhenTheSizeScatterIsRead(UnitId unit)
        {
            using var scope = harness.NewScope();
            var answer = await TheMetricsRoutes(scope.ServiceProvider).GetAllFeaturesForSizeChart(unit.Number, WindowStart, WindowEnd);
            return [.. ValueOf(answer)];
        }

        // --- Then ---

        private void ThenEveryStoredSnapshotOfTheUnitCarries(UnitId unit)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var levels = context.BlockedCountSnapshots.AsNoTracking().Where(row => row.OwnerId == unit.Number).Select(row => row.LevelId).ToList()
                .Concat(context.PercentilesOverTimeSnapshots.AsNoTracking().Where(row => row.OwnerId == unit.Number).Select(row => row.LevelId).ToList())
                .Concat(context.ProcessBehaviorSnapshots.AsNoTracking().Where(row => row.OwnerId == unit.Number).Select(row => row.LevelId).ToList())
                .Concat(context.WithinSleSnapshots.AsNoTracking().Where(row => row.OwnerId == unit.Number).Select(row => row.LevelId).ToList())
                .ToList();

            Assert.That(
                levels,
                Is.Not.Empty.And.All.EqualTo(unit.Level.ToNumber()),
                $"WHAT: the refresh of unit {unit.Number} on level {unit.Level.ToNumber()} stored snapshots on the levels [{string.Join(", ", levels)}]. WHY: a snapshot a unit records belongs to that unit's own level and number, on any level; a level-3 unit's history stored under level 2 names a unit that does not exist there. HOW: take the snapshot's level from the unit the refresh names, not from the old owner type.");
        }

        private void ThenItsHistoryShowsToday(UnitId unit)
        {
            using var scope = harness.NewScope();
            var history = ValueOf(TheMetricsRoutes(scope.ServiceProvider).GetBlockedCountHistory(unit.Number, WindowStart, WindowEnd)).ToList();

            Assert.That(
                history.Select(point => point.RecordedAt),
                Does.Contain(Today.ToString("yyyy-MM-dd")),
                $"WHAT: the blocked history of unit {unit.Number} on level {unit.Level.ToNumber()} has no point for {Today:yyyy-MM-dd} after it was refreshed that day. WHY: what a refresh records is the unit's history, read back on its Metrics tab. HOW: read the history of the unit at the level and number it was recorded under.");
        }

        private static void ThenTheSizePercentilesAre(UnitId unit, IReadOnlyList<PercentileValue> percentiles, int p50, int p70, int p85, int p95)
            => Assert.That(
                percentiles.Select(value => (value.Percentile, value.Value)),
                Is.EqualTo(new[] { (50, p50), (70, p70), (85, p85), (95, p95) }),
                $"WHAT: the size percentiles of unit {unit.Number} on level {unit.Level.ToNumber()} are [{string.Join(", ", percentiles.Select(value => $"{value.Percentile}:{value.Value}"))}], expected 50:{p50}, 70:{p70}, 85:{p85}, 95:{p95}. WHY: the size of a closed item is the number of its children one level below on a level above the Epics, and its Work Item count right above the Teams; an item of size 0 is left out. HOW: read the sizes of the unit's items by their position before computing the percentiles.");

        // --- The routes and the refresh as the product builds them ---

        // The refresh event names its unit by the type the event declares, so the scenario says which unit is refreshed and nothing about how the event carries it.
        private static UnitItemsRefreshed TheRefreshOf(UnitId unit)
        {
            var parameter = typeof(UnitItemsRefreshed).GetConstructors().Single(constructor => constructor.GetParameters().Length == 1).GetParameters()[0];
            object argument = parameter.ParameterType == typeof(UnitId) ? unit : unit.Number;
            return (UnitItemsRefreshed)Activator.CreateInstance(typeof(UnitItemsRefreshed), argument)!;
        }

        private static PortfolioMetricsController TheMetricsRoutes(IServiceProvider services)
        {
            var routes = BuiltAsTheHostBuildsIt<PortfolioMetricsController>(services);
            routes.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal() } };
            return routes;
        }

        private static T BuiltAsTheHostBuildsIt<T>(IServiceProvider services)
        {
            var constructor = typeof(T).GetConstructors().Single();
            var arguments = constructor.GetParameters()
                .Select(parameter => WhatTheContainerBuilds(services, parameter.ParameterType) ?? ADoubleOf(parameter.ParameterType, services))
                .ToArray();

            return (T)constructor.Invoke(arguments);
        }

        private static object? WhatTheContainerBuilds(IServiceProvider services, Type type)
        {
            try
            {
                return services.GetService(type);
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        private static object ADoubleOf(Type type, IServiceProvider services)
            => type.IsInterface || type.IsAbstract
                ? ((Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(type))!).Object
                : ActivatorUtilities.CreateInstance(services, type);

        private static IEnumerable<TValue> ValueOf<TValue>(ActionResult<IEnumerable<TValue>> answer)
            => answer.Value ?? (IEnumerable<TValue>)((ObjectResult)answer.Result!).Value!;

        // --- Fixture builders ---

        private UnitId UnitNamed(LevelId level, string name)
        {
            using var scope = harness.NewScope();
            return new UnitId(level, scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Single(unit => unit.Name == name).Id);
        }

        private static int JiraId(IServiceProvider services)
            => services.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(candidate => candidate.Name == Jira).Id;

        private static Portfolio AUnitOn(LevelId level, string name, int connection)
        {
            var unit = new Portfolio
            {
                Name = name,
                WorkTrackingSystemConnectionId = connection,
                DataRetrievalValue = $"project = PAY AND unit = {name}",
                WorkItemTypes = ["Epic"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            if (level != Initiatives)
            {
                unit.PlaceOnUpperLevel(level);
            }

            return unit;
        }

        private static Feature AnOpenItem(string reference, string parent, Portfolio holder, params (Team Team, int Total)[] work)
            => AnItem(reference, parent, holder, "In Progress", StateCategories.Doing, null, work);

        private static Feature AClosedItem(string reference, string parent, Portfolio holder, params (Team Team, int Total)[] work)
            => AnItem(reference, parent, holder, "Done", StateCategories.Done, ClosedInTheWindow, work);

        private static Feature AnItem(string reference, string parent, Portfolio holder, string state, StateCategories category, DateTime? closed, (Team Team, int Total)[] work)
        {
            var item = new Feature(new WorkItemBase
            {
                ReferenceId = reference,
                Name = $"Item {reference}",
                Type = "Epic",
                ParentReferenceId = parent,
                State = state,
                StateCategory = category,
                StartedDate = ClosedInTheWindow.AddDays(-20),
                ClosedDate = closed,
                Order = reference,
            }, []);
            foreach (var (team, total) in work)
            {
                item.AddOrUpdateWorkForTeam(team, 0, total);
            }

            item.UpperUnits.Add(holder);
            return item;
        }

        private static string Describe(IEnumerable<FeatureDto> scatter)
            => string.Join(", ", scatter.Select(point => $"{point.ReferenceId}:{point.Size}"));
    }
}
