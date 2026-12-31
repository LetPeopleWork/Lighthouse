using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// People link items in a tracker as they like, so an item can be named as parent by items of any level and by items
    /// no unit holds. An item above the Teams counts only those a unit on the level directly below it holds.
    ///
    /// The organisation has five levels, from the bottom: Teams (Atlas, Borealis), Initiatives (Checkout, holding Epics),
    /// Programs (Digital, holding Changes), Value Streams (Growth and Retention, holding Capabilities) and Strategies
    /// (Northstar, holding Goals). Atlas finishes its Epics in 10 days and Borealis in 40. The scenarios ask the item list
    /// of a unit and the details of an item, over a database of their own and with no web host.
    /// </summary>
    [TestFixture]
    public class AnItemCountsOnlyTheLevelDirectlyBelowTest
    {
        private const string Atlas = "Atlas";

        private const string Borealis = "Borealis";

        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly DateOnly TheDayAtlasFinishes = new(2026, 12, 11);

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly LevelId ValueStreams = LevelId.FromNumber(4);

        private static readonly LevelId Strategies = LevelId.FromNumber(5);

        private static readonly Dictionary<string, int> DaysToFinish = new() { [Atlas] = 10, [Borealis] = 40 };

        private static readonly Dictionary<string, string[]> InProgress = new() { [Atlas] = ["EP-1"], [Borealis] = ["EP-2", "EP-3", "EP-4"] };

        private ServicePortHarness harness = null!;

        [SetUp]
        public async Task GiveTheScenarioItsOrganisation()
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
                services.AddScoped(_ => TheReaderMayOpenEverything());
                services.AddScoped(_ => NoItemHasAPlace());
                services.AddScoped(_ => EveryMoveIsAllowed());
                services.AddScoped(_ => TheWorkInProgress());
            });
            queue.RunIn(harness.NewScope);

            await GivenFiveLevelsWithTheirUnits();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task The_progress_of_a_Goal_is_the_sum_of_the_units_directly_below_that_hold_its_items()
        {
            GivenAGoalWithTwoCapabilitiesAndItemsThatDoNotBelongBelowIt();

            var list = await WhenTheItemsAreListed(Strategies, "Northstar");

            var goal = TheRowOf(list, "G-1");
            using (Assert.EnterMultipleScope())
            {
                ThenTheProgressIs(goal, 1, 2);
                ThenTheUnitsBelowAre(goal, ("Growth", ValueStreams, 0, 1), ("Retention", ValueStreams, 1, 1));
            }
        }

        [Test]
        public async Task The_size_the_dates_and_the_Teams_at_work_of_a_Goal_come_only_from_items_reached_one_level_at_a_time()
        {
            GivenAGoalWithTwoCapabilitiesAndItemsThatDoNotBelongBelowIt();

            var list = await WhenTheItemsAreListed(Strategies, "Northstar");

            var goal = TheRowOf(list, "G-1");
            using (Assert.EnterMultipleScope())
            {
                ThenTheSizeIs(goal, 3);
                ThenItIsDoneOn(goal, TheDayAtlasFinishes);
                ThenTheReasonsWithoutADateAre(goal);
                ThenAtWorkUnder(list, goal, Atlas);
            }
        }

        [Test]
        public async Task The_details_of_a_Goal_list_the_items_its_progress_counts()
        {
            GivenAGoalWithTwoCapabilitiesAndItemsThatDoNotBelongBelowIt();

            var children = await WhenTheDetailsAreOpened("G-1");

            ThenTheChildrenAre(children, "CAP-1", "CAP-2");
        }

        [Test]
        public async Task A_Goal_that_only_items_of_other_levels_or_of_no_unit_name_as_parent_has_no_children()
        {
            GivenAGoalNamedAsParentOnlyByItemsThatDoNotBelongBelowIt();

            var list = await WhenTheItemsAreListed(Strategies, "Northstar");

            var goal = TheRowOf(list, "G-3");
            using (Assert.EnterMultipleScope())
            {
                ThenTheProgressIs(goal, 0, 0);
                ThenTheUnitsBelowAre(goal);
                ThenTheSizeIs(goal, 0);
                ThenTheReasonsWithoutADateAre(goal, "ItemHasNoChildren");
                ThenAtWorkUnder(list, goal);
            }
        }

        [Test]
        public async Task The_details_of_a_Goal_without_children_are_empty_even_when_a_Work_Item_names_it_as_parent()
        {
            GivenAGoalNamedAsParentOnlyByItemsThatDoNotBelongBelowIt();

            var children = await WhenTheDetailsAreOpened("G-3");

            ThenTheChildrenAre(children);
        }

        [Test]
        public async Task A_Capability_that_a_unit_of_another_level_holds_too_names_only_the_unit_directly_below()
        {
            GivenItems(
                AnItem("G-5", parent: string.Empty, "Northstar"),
                AnItem("CAP-5", parent: "G-5", "Growth", "Digital"));

            var list = await WhenTheItemsAreListed(Strategies, "Northstar");

            var goal = TheRowOf(list, "G-5");
            using (Assert.EnterMultipleScope())
            {
                ThenTheProgressIs(goal, 0, 1);
                ThenTheUnitsBelowAre(goal, ("Growth", ValueStreams, 0, 1));
            }
        }

        [Test]
        public async Task The_details_of_an_Epic_list_its_Work_Items_when_an_item_of_no_unit_names_it_as_parent_too()
        {
            GivenItems(
                AnItem("EP-9", parent: string.Empty, "Checkout"),
                AnItem("X-9", parent: "EP-9"));
            GivenWorkItems("EP-9", "WI-1", "WI-2");

            var children = await WhenTheDetailsAreOpened("EP-9");

            ThenTheChildrenAre(children, "WI-1", "WI-2");
        }

        // --- Given ---

        private async Task GivenFiveLevelsWithTheirUnits()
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
            await GivenALevelWasAddedOnTop(new LevelNames("Strategy", "Strategies", "Goal", "Goals"));

            using var units = harness.NewScope();
            var context = units.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = context.Portfolios.Single(unit => unit.Name == "Checkout").WorkTrackingSystemConnectionId;
            context.Teams.AddRange(DaysToFinish.Keys.Select(name => new Team { Name = name, WorkTrackingSystemConnectionId = connection }));
            context.Portfolios.AddRange(
                AUnitOn(Programs, "Digital", connection),
                AUnitOn(ValueStreams, "Growth", connection),
                AUnitOn(ValueStreams, "Retention", connection),
                AUnitOn(Strategies, "Northstar", connection));
            await context.SaveChangesAsync();
        }

        private async Task GivenALevelWasAddedOnTop(LevelNames names)
        {
            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(names);
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"a level of {names.UnitPlural} must be added on top before the scenario's step; the add answered {outcome}");
        }

        // Level by level below the Goal: the open Capability CAP-1 with a Change and an Epic of Atlas, and the finished
        // Capability CAP-2. The items after them name a parent they do not sit directly below.
        private void GivenAGoalWithTwoCapabilitiesAndItemsThatDoNotBelongBelowIt()
        {
            GivenItems(
                AnItem("G-1", parent: string.Empty, "Northstar"),
                AnItem("CAP-1", parent: "G-1", "Growth"),
                AnItem("CAP-2", parent: "G-1", "Retention") with { Done = true },
                AnItem("CH-1", parent: "CAP-1", "Digital"),
                AnItem("EP-1", parent: "CH-1", "Checkout") with { Work = new LeafWork(Atlas, 3) },

                AnItem("EP-2", parent: "G-1", "Checkout") with { Work = new LeafWork(Borealis, 5) },
                AnItem("G-2", parent: "G-1", "Northstar"),
                AnItem("CAP-3", parent: "G-1"),
                AnItem("EP-3", parent: "CAP-1", "Checkout") with { Work = new LeafWork(Borealis, 7) });
            GivenWorkItems("G-1", "WI-1");
        }

        private void GivenAGoalNamedAsParentOnlyByItemsThatDoNotBelongBelowIt()
        {
            GivenItems(
                AnItem("G-3", parent: string.Empty, "Northstar"),
                AnItem("EP-4", parent: "G-3", "Checkout") with { Work = new LeafWork(Borealis, 5) },
                AnItem("G-4", parent: "G-3", "Northstar"),
                AnItem("CAP-4", parent: "G-3"));
            GivenWorkItems("G-3", "WI-1");
        }

        private void GivenItems(params StoredItem[] items)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var units = context.Portfolios.ToDictionary(unit => unit.Name);
            var leafUnits = context.Teams.ToDictionary(unit => unit.Name);

            var stored = items.Select(item => (Item: item, Feature: AsItIsStored(item, units, leafUnits))).ToList();
            context.Features.AddRange(stored.Select(entry => entry.Feature));
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);

            foreach (var (item, feature) in stored.Where(entry => entry.Item.Work is not null))
            {
                context.Set<WhenForecast>().Add(AForecastOf(feature, item.Work!, leafUnits[item.Work!.LeafUnit].Id));
            }

            context.SaveChanges();
        }

        private void GivenWorkItems(string parent, params string[] references)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var atlas = context.Teams.Single(unit => unit.Name == Atlas);
            context.WorkItems.AddRange(references.Select(reference => new WorkItem { ReferenceId = reference, Name = $"Work Item {reference}", ParentReferenceId = parent, Order = reference, Team = atlas }));
            context.SaveChanges();
        }

        // --- When ---

        private async Task<ItemList> WhenTheItemsAreListed(LevelId level, string unitName)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var context = services.GetRequiredService<LighthouseAppContext>();
            var units = new UnitController(
                null!,
                BuiltAsTheHostBuildsIt<UpperUnitEndpoints>(services),
                services.GetRequiredService<IUnitReader>(),
                new SettingBodies(Options.Create(new JsonOptions())),
                BuiltAsTheHostBuildsIt<FeatureListService>(services),
                ActivatorUtilities.CreateInstance<FeatureListRows>(services))
            {
                ControllerContext = AReaderAsks(),
            };

            var answer = await units.Items(level.ToNumber(), context.Portfolios.Single(unit => unit.Name == unitName).Id);

            return new ItemList((FeatureListDto)((OkObjectResult)answer.Result!).Value!, context.Teams.ToDictionary(unit => unit.Id, unit => unit.Name));
        }

        private async Task<ItemChildrenDto> WhenTheDetailsAreOpened(string reference)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var itemId = services.GetRequiredService<LighthouseAppContext>().Features.Single(item => item.ReferenceId == reference).Id;
            var details = BuiltAsTheHostBuildsIt<FeaturesController>(services);
            details.ControllerContext = AReaderAsks();

            var answer = await details.GetFeatureWorkItems(itemId);

            return (ItemChildrenDto)((OkObjectResult)answer.Result!).Value!;
        }

        // --- Then ---

        private static FeatureListRowDto TheRowOf(ItemList list, string reference) => list.Answer.Features.Single(row => row.ReferenceId == reference);

        private static void ThenTheProgressIs(FeatureListRowDto row, int done, int total)
            => Assert.That(
                (row.ProgressDone, row.ProgressTotal),
                Is.EqualTo((done, total)),
                $"WHAT: {row.ReferenceId} shows {row.ProgressDone} of {row.ProgressTotal} as its progress, expected {done} of {total}. WHY: progress counts the items that name it as parent and that a unit on the level directly below holds. HOW: leave out an item of any other level and an item no unit holds.");

        private static void ThenTheUnitsBelowAre(FeatureListRowDto row, params (string Name, LevelId Level, int Done, int Total)[] expected)
            => Assert.That(
                row.UnitsBelow.Select(unit => (unit.Name, unit.Level, unit.Done, unit.Total)),
                Is.EqualTo(expected.Select(unit => (unit.Name, unit.Level.ToNumber(), unit.Done, unit.Total))),
                $"WHAT: {row.ReferenceId} shows other units below it than [{string.Join(", ", expected.Select(unit => unit.Name))}]. WHY: only a unit on the level directly below has a row under an item, also when a unit of another level holds the child too. HOW: name the units of that one level that hold its children.");

        private static void ThenTheSizeIs(FeatureListRowDto row, int size)
            => Assert.That(
                row.Size,
                Is.EqualTo(size),
                $"WHAT: {row.ReferenceId} has size {row.Size}, expected {size}. WHY: its size is the Work Items reached by going down one level at a time. HOW: leave out an item that skips a level, below the item itself and further down.");

        private static void ThenItIsDoneOn(FeatureListRowDto row, DateOnly day)
            => Assert.That(
                row.Forecasts.Select(forecast => DateOnly.FromDateTime(forecast.ExpectedDate)),
                Is.Not.Empty.And.All.EqualTo(day),
                $"WHAT: {row.ReferenceId} is not forecast for {day:yyyy-MM-dd} at every percentile. WHY: only Work Items reached by going down one level at a time decide when it is done. HOW: leave out an item that skips a level and an item no unit holds.");

        private static void ThenTheReasonsWithoutADateAre(FeatureListRowDto row, params string[] kinds)
            => Assert.That(
                row.OutlookReasons.Select(reason => reason.Kind),
                Is.EquivalentTo(kinds),
                $"WHAT: the reasons why {row.ReferenceId} has no date are not [{string.Join(", ", kinds)}]. WHY: an item that is not directly below gives no reason, and an open item without children says so. HOW: ask only the items reached by going down one level at a time.");

        private static void ThenAtWorkUnder(ItemList list, FeatureListRowDto row, params string[] expected)
            => Assert.That(
                list.Answer.ActiveWork.Where(work => work.FeatureReferenceIds.Contains(row.ReferenceId)).Select(work => list.LeafUnitNames[work.TeamId]),
                Is.EquivalentTo(expected),
                $"WHAT: the Teams at work under {row.ReferenceId} are not [{string.Join(", ", expected)}]. WHY: a Team is at work under an item only through items reached by going down one level at a time. HOW: leave out the Team of an item that skips a level.");

        private static void ThenTheChildrenAre(ItemChildrenDto children, params string[] expected)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    children.Items.Select(child => child.ReferenceId),
                    Is.EquivalentTo(expected),
                    $"WHAT: the details do not list exactly [{string.Join(", ", expected)}]. WHY: the details list what the progress counts: the items a unit on the level directly below holds, and Work Items only under an item right above the Teams. HOW: read the children by the same rule as the progress.");
                Assert.That(
                    children.HiddenCount,
                    Is.Zero,
                    "WHAT: the details say that children were left out for the reader. WHY: the reader may open every unit, and an item of another level is no child at all. HOW: count only the children the reader may not open.");
            }
        }

        // --- The product's services and the doubles around them ---

        private static ControllerContext AReaderAsks() => new() { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal() } };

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

        private static IRbacAdministrationService TheReaderMayOpenEverything()
        {
            var rights = new Mock<IRbacAdministrationService>();
            rights.Setup(service => service.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> asked, CancellationToken _) => [.. asked]);
            rights.Setup(service => service.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> asked, CancellationToken _) => [.. asked]);
            return rights.Object;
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
                .ReturnsAsync((ClaimsPrincipal _, IReadOnlyCollection<Feature> asked, ISet<int> _, CancellationToken _) => asked.ToDictionary(item => item.Id, _ => FeatureMoveVerdict.Allowed));
            return moves.Object;
        }

        private static IWorkOnFeatures TheWorkInProgress()
        {
            var work = new Mock<IWorkOnFeatures>();
            work.Setup(service => service.InProgressReferences(It.IsAny<Team>(), It.IsAny<DateTime>()))
                .Returns((Team leafUnit, DateTime _) => InProgress.GetValueOrDefault(leafUnit.Name) ?? []);
            return work.Object;
        }

        // --- Fixture builders ---

        private static Portfolio AUnitOn(LevelId level, string name, int connection)
        {
            var unit = new Portfolio { Name = name, WorkTrackingSystemConnectionId = connection };
            unit.PlaceOnUpperLevel(level);
            return unit;
        }

        private static StoredItem AnItem(string reference, string parent, params string[] heldBy) => new(reference, parent, heldBy);

        private static Feature AsItIsStored(StoredItem item, Dictionary<string, Portfolio> units, Dictionary<string, Team> leafUnits)
        {
            var feature = new Feature(new WorkItemBase
            {
                ReferenceId = item.Reference,
                Name = $"Item {item.Reference}",
                ParentReferenceId = item.Parent,
                State = item.Done ? "Done" : "In Progress",
                StateCategory = item.Done ? StateCategories.Done : StateCategories.Doing,
                Order = item.Reference,
            });
            feature.UpperUnits.AddRange(item.HeldBy.Select(name => units[name]));
            if (item.Work is { } work)
            {
                feature.AddOrUpdateWorkForTeam(leafUnits[work.LeafUnit], work.WorkItems, work.WorkItems);
            }

            return feature;
        }

        private static WhenForecast AForecastOf(Feature item, LeafWork work, int leafUnitId)
            => new(new Dictionary<int, int> { [DaysToFinish[work.LeafUnit]] = 100 })
            {
                FeatureId = item.Id,
                TeamId = leafUnitId,
                NumberOfItems = work.WorkItems,
                HasSufficientData = true,
                CreationTime = Today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            };

        private sealed record LeafWork(string LeafUnit, int WorkItems);

        private sealed record StoredItem(string Reference, string Parent, string[] HeldBy)
        {
            public bool Done { get; init; }

            public LeafWork? Work { get; init; }
        }

        private sealed record ItemList(FeatureListDto Answer, IReadOnlyDictionary<int, string> LeafUnitNames);
    }
}
