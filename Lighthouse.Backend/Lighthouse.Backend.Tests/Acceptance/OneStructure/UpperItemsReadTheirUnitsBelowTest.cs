using Lighthouse.Backend.Modules.FlowMetrics.Application;
using System.Security.Claims;
using System.Text.Json;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi;
using Microsoft.TeamFoundation.WorkItemTracking.WebApi.Models;
using Microsoft.VisualStudio.Services.WebApi;
using Moq;

using static Lighthouse.Backend.Tests.TestHelpers.AzureDevOpsOrganisation;
using AdoWorkItem = Microsoft.TeamFoundation.WorkItemTracking.WebApi.Models.WorkItem;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// An item above the Teams reads the units below it and its own children the same way on every level. The
    /// installation is the upgrade fixture's, with a level of Programs, whose items are Changes, and a level of Value
    /// Streams above it. The Checkout Initiative holds the Epics Login, done, and Search, both children of the Change
    /// Portal, which the Digital Program holds beside the Change Archive; the Growth Value Stream holds Customer, the
    /// parent of Portal. Atlas works on Login with two Work Items. The scenarios ask the feature list service and the
    /// feature details of the product with no web host, and the Azure DevOps connector over a tracker that answers as
    /// the real one does: it returns only the fields it is asked for, and the parent link only when asked for the relations.
    /// </summary>
    [TestFixture]
    public class UpperItemsReadTheirUnitsBelowTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly LevelId Initiatives = LevelId.Portfolio;

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly LevelId ValueStreams = LevelId.FromNumber(4);

        private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

        private readonly HashSet<string> unitsTheReaderMayNotOpen = [];

        private ServicePortHarness? harness;

        [TearDown]
        public void RemoveTheScenariosDatabase()
        {
            harness?.Dispose();
            harness = null;
            unitsTheReaderMayNotOpen.Clear();
        }

        [Test]
        public async Task A_Change_names_the_Initiative_unit_that_holds_its_Epics_with_how_many_are_done()
        {
            await GivenTheInstallationWithItsItems();

            var rows = await WhenTheItemsAreListed(Programs, "Digital");

            ThenTheUnitsBelowAre(rows["CH-1"], [("Checkout", Initiatives.ToNumber(), 1, 2)]);
        }

        [Test]
        public async Task A_Capability_names_the_Program_unit_that_holds_its_Changes()
        {
            await GivenTheInstallationWithItsItems();

            var rows = await WhenTheItemsAreListed(ValueStreams, "Growth");

            ThenTheUnitsBelowAre(rows["VS-1"], [("Digital", Programs.ToNumber(), 0, 1)]);
        }

        [Test]
        public async Task A_unit_the_reader_may_not_open_is_not_named_on_the_Change_while_its_Epics_still_count_in_the_whole()
        {
            await GivenTheInstallationWithItsItems();
            unitsTheReaderMayNotOpen.Add("Checkout");

            var rows = await WhenTheItemsAreListed(Programs, "Digital");

            using (Assert.EnterMultipleScope())
            {
                ThenTheUnitsBelowAre(rows["CH-1"], []);
                Assert.That(
                    (rows["CH-1"].ProgressDone, rows["CH-1"].ProgressTotal),
                    Is.EqualTo((1, 2)),
                    "WHAT: the whole progress of CH-1 changed when the reader may not open Checkout. WHY: the Epics a closed unit holds still belong to the Change. HOW: count them in the whole and leave only the unit's own row out.");
                Assert.That(
                    JsonSerializer.Serialize(rows["CH-1"], Web),
                    Does.Not.Contain("Checkout"),
                    "WHAT: the name of a unit the reader may not open reached the reader on the row of CH-1. WHY: a closed unit is never named. HOW: drop the unit from every field of the row.");
            }
        }

        [Test]
        public async Task The_details_of_a_Change_list_the_Epics_below_it()
        {
            await GivenTheInstallationWithItsItems();

            var children = await WhenTheChildrenOfTheItemAreRead("CH-1");

            ThenTheChildrenAre("CH-1", children, [("EP-1", "Item EP-1"), ("EP-2", "Item EP-2")]);
        }

        [Test]
        public async Task The_details_of_an_Epic_list_the_Work_Items_below_it_as_before()
        {
            await GivenTheInstallationWithItsItems();

            var children = await WhenTheChildrenOfTheItemAreRead("EP-1");

            ThenTheChildrenAre("EP-1", children, [("WI-1", "Work Item WI-1"), ("WI-2", "Work Item WI-2")]);
        }

        [Test]
        public async Task The_details_of_a_Change_with_nothing_below_it_list_no_children()
        {
            await GivenTheInstallationWithItsItems();

            var children = await WhenTheChildrenOfTheItemAreRead("CH-2");

            ThenTheChildrenAre("CH-2", children, []);
        }

        [Test]
        public async Task A_Feature_whose_parent_link_was_added_from_its_parents_side_is_read_again_and_gets_its_parent()
        {
            var tracker = AnAzureDevOpsHoldingOneFeature();
            var stored = await GivenTheFeatureWasDownloadedWithoutAParent(tracker);
            tracker.GivenTheParentLinkWasAddedFromTheParentsSideWithoutANewChangeDate("7");

            var fetch = await WhenTheNextUpdateRuns(tracker, stored);

            ThenTheFeaturesReadAgainAre(fetch, [("1", "7")]);
        }

        [Test]
        public async Task A_Feature_that_did_not_change_at_all_is_not_read_again()
        {
            var tracker = AnAzureDevOpsHoldingOneFeature();
            var stored = await GivenTheFeatureWasDownloadedWithoutAParent(tracker);

            var fetch = await WhenTheNextUpdateRuns(tracker, stored);

            ThenTheFeaturesReadAgainAre(fetch, []);
        }

        [Test]
        public async Task A_Feature_whose_parent_was_added_from_its_parents_side_is_not_read_again_on_the_update_after()
        {
            var tracker = AnAzureDevOpsHoldingOneFeature();
            var stored = await GivenTheFeatureWasDownloadedWithoutAParent(tracker);
            tracker.GivenTheParentLinkWasAddedFromTheParentsSideWithoutANewChangeDate("7");
            var firstUpdate = await WhenTheNextUpdateRuns(tracker, stored);

            var secondUpdate = await WhenTheNextUpdateRuns(tracker, firstUpdate.Features);

            Assert.That(
                secondUpdate.Features.Select(feature => feature.ReferenceId).ToList(),
                Is.Empty,
                "WHAT: the second update read the Feature again though nothing changed on the tracker. WHY: the parent the first update stored differs from the parent the sweep reports, so the Feature looks moved on every update. HOW: store and sweep the parent in the same text.");
        }

        [Test]
        public async Task The_parent_the_sweep_names_for_a_Feature_is_the_parent_the_update_stores_for_it()
        {
            var tracker = AnAzureDevOpsHoldingOneFeature();
            tracker.GivenTheParentLinkWasAddedFromTheParentsSideWithoutANewChangeDate("7");

            var swept = await tracker.SweepEveryFeature();
            var stored = await tracker.Connector.GetFeaturesForPortfolio(tracker.Portfolio.OnItsConnection(), CancellationToken.None);

            Assert.That(
                (swept.Single().TrackersOwnParent, stored.Single().ParentReferenceId),
                Is.EqualTo(("7", "7")),
                "WHAT: the sweep stamp and the stored Feature name the same tracker parent in different text. WHY: a stamp that never equals the stored parent makes the Feature read on every update. HOW: derive both from the same id text of the tracker's parent.");
        }

        // --- Given ---

        private async Task GivenTheInstallationWithItsItems()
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
                services.AddScoped<IUnitDirectory, UnitDirectory>();
                services.AddScoped(_ => TheReadersRights());
                services.AddScoped(_ => NoItemHasAPlace());
                services.AddScoped(_ => EveryMoveIsAllowed());
            });
            queue.RunIn(harness.NewScope);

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

            using (var mapping = harness.NewScope())
            {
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

            GivenTheItems();
        }

        private async Task GivenALevelWasAddedOnTop(LevelNames names)
        {
            using var scope = harness!.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(names);
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"a level of {names.UnitPlural} must be added on top before the scenario's step; the add answered {outcome}");
        }

        private void GivenTheItems()
        {
            using var scope = harness!.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var jira = JiraId(scope.ServiceProvider);
            var atlas = new Team
            {
                Name = "Atlas",
                WorkTrackingSystemConnectionId = jira,
                DataRetrievalValue = "team = Atlas",
                WorkItemTypes = ["User Story"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
            };
            context.Teams.Add(atlas);
            var checkout = context.Portfolios.Single(unit => unit.Name == "Checkout");
            var digital = AUnitOn(Programs, "Digital", jira);
            var growth = AUnitOn(ValueStreams, "Growth", jira);
            context.Portfolios.AddRange(digital, growth);
            context.SaveChanges();

            var login = AnItem("EP-1", "CH-1", checkout, (atlas, 2));
            login.State = "Done";
            login.StateCategory = StateCategories.Done;
            context.Features.AddRange(
                login,
                AnItem("EP-2", "CH-1", checkout, (atlas, 1)),
                AnItem("CH-1", "VS-1", digital),
                AnItem("CH-2", string.Empty, digital),
                AnItem("VS-1", string.Empty, growth));
            context.WorkItems.AddRange(
                AWorkItemOf(atlas, "WI-1", "EP-1"),
                AWorkItemOf(atlas, "WI-2", "EP-1"));
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);
        }

        private static async Task<List<Feature>> GivenTheFeatureWasDownloadedWithoutAParent(TrackerOfOneFeature tracker)
        {
            var stored = await tracker.Connector.GetFeaturesForPortfolio(tracker.Portfolio.OnItsConnection(), CancellationToken.None);
            Assert.That(
                stored.Select(feature => (feature.ReferenceId, feature.ParentReferenceId)),
                Is.EqualTo(new[] { ("1", string.Empty) }),
                "the first download must hold the Feature and no parent, or the scenario starts from another state than it names");
            return stored;
        }

        // --- When ---

        private async Task<Dictionary<string, FeatureListRowDto>> WhenTheItemsAreListed(LevelId level, string unitName)
        {
            using var scope = harness!.NewScope();
            var answer = await TheUnitService(scope.ServiceProvider).Items(level.ToNumber(), UnitIdOf(scope.ServiceProvider, unitName));

            return ((FeatureListDto)((OkObjectResult)answer.Result!).Value!).Features.ToDictionary(row => row.ReferenceId);
        }

        private async Task<IReadOnlyList<WorkItemDto>> WhenTheChildrenOfTheItemAreRead(string reference)
        {
            using var scope = harness!.NewScope();
            var services = scope.ServiceProvider;
            var itemId = services.GetRequiredService<LighthouseAppContext>().Features.Single(item => item.ReferenceId == reference).Id;
            var details = BuiltAsTheHostBuildsIt<FeaturesController>(services);
            details.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal() } };

            var answer = await details.GetFeatureWorkItems(itemId);

            return ((ItemChildrenDto)((OkObjectResult)answer.Result!).Value!).Items;
        }

        private static async Task<FeatureDownload.RemoteFeatureFetch> WhenTheNextUpdateRuns(TrackerOfOneFeature tracker, List<Feature> stored)
        {
            var factory = new Mock<IWorkTrackingConnectorFactory>();
            factory.Setup(created => created.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(tracker.Connector);
            var features = new Mock<IFeatureRepository>();
            features.Setup(repository => repository.GetStoredFeatureCreatedDates()).Returns(new StoredFeatures(new Dictionary<string, DateTime?>()));
            var download = new FeatureDownload(
                Mock.Of<ILogger<FeatureDownload>>(),
                new UpdateCancellationContext(),
                factory.Object,
                new ParentPlacementPolicy(Mock.Of<ILogger<ParentPlacementPolicy>>(), features.Object),
                new RefreshFindingsReporter(Mock.Of<ILogger<RefreshFindingsReporter>>()));

            return await download.ResolveRemoteFeatureFetch(tracker.Portfolio.OnItsConnection(), stored, fetchShapeChanged: false);
        }

        // --- Then ---

        private static void ThenTheUnitsBelowAre(FeatureListRowDto row, (string Name, int Level, int Done, int Total)[] expected)
            => Assert.That(
                row.UnitsBelow.Select(unit => (unit.Name, unit.Level, unit.Done, unit.Total)).ToList(),
                Is.EqualTo(expected),
                $"WHAT: {row.ReferenceId} names other units below it than {string.Join(", ", expected)}. WHY: an item above the Teams shows, in its Progress, each unit below that holds its items and how many of them are done, as far as the reader may open the unit. HOW: take the readable units from the units that hold the item's own children, not from the units that hold the listed items.");

        private static void ThenTheChildrenAre(string reference, IReadOnlyList<WorkItemDto> children, (string Reference, string Name)[] expected)
            => Assert.That(
                children.Select(child => (child.ReferenceId, child.Name)).Order().ToList(),
                Is.EqualTo(expected),
                $"WHAT: the details of {reference} list other children than {string.Join(", ", expected.Select(child => child.Reference))}. WHY: the details of an item list its own children on every level, the Work Items of an Epic and the Epics of a Change. HOW: read the children by the item's own reference through one read for every level.");

        private static void ThenTheFeaturesReadAgainAre(FeatureDownload.RemoteFeatureFetch fetch, (string Reference, string Parent)[] expected)
            => Assert.That(
                fetch.Features.Select(feature => (feature.ReferenceId, feature.ParentReferenceId)).ToList(),
                Is.EqualTo(expected),
                $"WHAT: the update read {string.Join(", ", fetch.Features.Select(feature => $"{feature.ReferenceId} under '{feature.ParentReferenceId}'"))} instead of {string.Join(", ", expected.Select(feature => $"{feature.Reference} under '{feature.Parent}'"))}. WHY: a Feature whose parent link changed must be read again even when the tracker kept its changed date, and one that did not change must not be. HOW: make the change stamp of the Feature differ when only its parent changed.");

        // --- The unit service and the readers' rights ---

        // The unit service of the product, its endpoints built from what the container holds; what a read does not use is a double.
        private static UnitController TheUnitService(IServiceProvider services)
            => new(
                null!,
                BuiltAsTheHostBuildsIt<UpperUnitEndpoints>(services),
                services.GetRequiredService<IUnitReader>(),
                new SettingBodies(Options.Create(new JsonOptions())),
                TheFeatureListService(services),
                ActivatorUtilities.CreateInstance<FeatureListRows>(services))
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal() } },
            };

        private static T BuiltAsTheHostBuildsIt<T>(IServiceProvider services)
        {
            var constructor = typeof(T).GetConstructors().Single();
            var arguments = constructor.GetParameters()
                .Select(parameter => WhatTheContainerBuilds(services, parameter.ParameterType) ?? ADoubleOf(parameter.ParameterType, services))
                .ToArray();

            return (T)constructor.Invoke(arguments);
        }

        // A service the installation registers without all it needs is one a read does not use, so it becomes a double too.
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

        // The unit feature list service of the product; the order, the moves and the Teams' active work are doubles that allow everything.
        private static FeatureListService TheFeatureListService(IServiceProvider services)
        {
            var listReader = services.GetRequiredService<IFeatureListReader>();
            var rights = services.GetRequiredService<IRbacAdministrationService>();
            var decision = new DependencyDecision(new DependencyHonourPolicy(), Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
            var units = services.GetRequiredService<IUnitReader>();
            var metrics = new Mock<IWorkOnFeatures>();
            metrics.Setup(service => service.InProgressReferences(It.IsAny<Team>(), It.IsAny<DateTime>())).Returns([]);

            return ActivatorUtilities.CreateInstance<FeatureListService>(
                services,
                listReader,
                rights,
                NoItemHasAPlace(),
                EveryMoveIsAllowed(),
                new FeatureDependencyRendering(listReader, rights, decision, services.GetRequiredService<IItemForecastReader>()),
                new FeatureListActiveWork(metrics.Object, rights, services.GetRequiredService<ILighthouseClock>(), units),
                new FeatureListOwners(units));
        }

        private static IFeaturePositionMap NoItemHasAPlace()
        {
            var positions = new Mock<IFeaturePositionMap>();
            positions.Setup(map => map.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<int, int>());
            return positions.Object;
        }

        private static IFeatureMoveAuthorization EveryMoveIsAllowed()
        {
            var moves = new Mock<IFeatureMoveAuthorization>();
            moves.Setup(authorization => authorization.GetVerdictsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IReadOnlyCollection<Feature>>(), It.IsAny<ISet<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IReadOnlyCollection<Feature> requested, ISet<int> _, CancellationToken _) => requested.ToDictionary(feature => feature.Id, _ => FeatureMoveVerdict.Allowed));
            return moves.Object;
        }

        // The reader may open every unit and read every Team except the units the scenario closes to them.
        private IRbacAdministrationService TheReadersRights()
        {
            var rights = new Mock<IRbacAdministrationService>();
            rights.Setup(service => service.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => (IReadOnlyList<int>)[.. ids]);
            rights.Setup(service => service.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) =>
                {
                    var closed = ClosedUnitIds();
                    return (IReadOnlyList<int>)[.. ids.Where(id => !closed.Contains(id))];
                });
            return rights.Object;
        }

        private HashSet<int> ClosedUnitIds()
        {
            using var scope = harness!.NewScope();
            return [.. scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Where(unit => unitsTheReaderMayNotOpen.Contains(unit.Name)).Select(unit => unit.Id)];
        }

        // --- Fixture builders ---

        private static int JiraId(IServiceProvider services)
            => services.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(candidate => candidate.Name == Jira).Id;

        private static int UnitIdOf(IServiceProvider services, string unitName)
            => services.GetRequiredService<LighthouseAppContext>().Portfolios.Single(unit => unit.Name == unitName).Id;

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

        private static Feature AnItem(string reference, string parent, Portfolio holder, params (Team Team, int Total)[] work)
        {
            var item = new Feature(new WorkItemBase
            {
                ReferenceId = reference,
                Name = $"Item {reference}",
                Type = "Epic",
                ParentReferenceId = parent,
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                Order = reference,
            }, []);
            foreach (var (team, total) in work)
            {
                item.AddOrUpdateWorkForTeam(team, total, total);
            }

            item.UpperUnits.Add(holder);

            return item;
        }

        private static Lighthouse.Backend.Models.WorkItem AWorkItemOf(Team team, string reference, string parent)
            => new() { ReferenceId = reference, Name = $"Work Item {reference}", ParentReferenceId = parent, Order = reference, Team = team };

        // --- The tracker ---

        private static TrackerOfOneFeature AnAzureDevOpsHoldingOneFeature()
        {
            var (connector, portfolio, ado) = AnAzureDevOpsPortfolioThatHolds(1);
            var tracker = new TrackerOfOneFeature(connector, portfolio);
            tracker.AnswerPayloadReadsAsTheRealOneDoes(ado);

            return tracker;
        }

        /// <summary>
        /// One Feature on Azure DevOps with a fixed change date. A payload read answers with the fields it asked for and
        /// the parent link only when it asks for the relations, as the tracker does.
        /// </summary>
        private sealed class TrackerOfOneFeature(AzureDevOpsWorkTrackingConnector connector, Portfolio portfolio)
        {
            private string parent = string.Empty;

            public AzureDevOpsWorkTrackingConnector Connector { get; } = connector;

            public Portfolio Portfolio { get; } = portfolio;

            public void GivenTheParentLinkWasAddedFromTheParentsSideWithoutANewChangeDate(string parentId) => parent = parentId;

            public async Task<List<RemoteRecordStamp>> SweepEveryFeature()
                => (await Connector.SweepFeaturesForPortfolio(Portfolio.OnItsConnection(), CancellationToken.None)).ToList();

            public void AnswerPayloadReadsAsTheRealOneDoes(AzureDevOpsOrganisation ado)
                => Mock.Get(ado.Client)
                    .Setup(client => client.GetWorkItemsAsync(It.IsAny<IEnumerable<int>>(), It.IsAny<IEnumerable<string>>(), It.IsAny<DateTime?>(), It.IsAny<WorkItemExpand?>(), It.IsAny<WorkItemErrorPolicy?>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
                    .Returns((IEnumerable<int> ids, IEnumerable<string> fields, DateTime? _, WorkItemExpand? expand, WorkItemErrorPolicy? _, object _, CancellationToken _) =>
                        Task.FromResult(ids.Select(id => TheFeature(id, fields?.ToList() ?? [], expand, ado.ChangedDate)).ToList()));

            private AdoWorkItem TheFeature(int id, List<string> asked, WorkItemExpand? expand, DateTime? changedDate)
            {
                var everyField = new Dictionary<string, object>
                {
                    [AzureDevOpsFieldNames.State] = "Active",
                    [AzureDevOpsFieldNames.Title] = $"Feature {id}",
                    [AzureDevOpsFieldNames.WorkItemType] = "Feature",
                    [AzureDevOpsFieldNames.CreatedDate] = new DateTime(2026, 7, 1, 8, 0, 0, DateTimeKind.Utc),
                    [AzureDevOpsFieldNames.StackRank] = $"{id}",
                };
                if (changedDate.HasValue)
                {
                    everyField[AzureDevOpsFieldNames.ChangedDate] = changedDate.Value;
                }

                if (parent.Length > 0)
                {
                    everyField[AzureDevOpsFieldNames.Parent] = int.Parse(parent);
                }

                var fields = everyField
                    .Where(field => asked.Contains(field.Key, StringComparer.OrdinalIgnoreCase))
                    .ToDictionary(field => field.Key, field => field.Value);
                fields[AzureDevOpsFieldNames.Id] = id;

                var item = new AdoWorkItem { Id = id, Fields = fields, Links = new ReferenceLinks() };
                item.Links.AddLink(AzureDevOpsFieldNames.UrlPropertyName, $"https://dev.azure.com/lighthouse-test/_workitems/edit/{id}");
                if (parent.Length > 0 && expand is WorkItemExpand.Relations or WorkItemExpand.All)
                {
                    item.Relations =
                    [
                        new WorkItemRelation
                        {
                            Rel = "System.LinkTypes.Hierarchy-Reverse",
                            Url = $"https://dev.azure.com/lighthouse-test/_apis/wit/workItems/{parent}",
                            Attributes = new Dictionary<string, object> { ["name"] = "Parent" },
                        },
                    ];
                }

                return item;
            }
        }
    }
}
