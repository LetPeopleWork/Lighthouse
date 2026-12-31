using Lighthouse.Backend.Modules.FlowMetrics.Application;
using System.Security.Claims;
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
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.UnitsOnAnyLevel
{
    /// <summary>
    /// A unit above the level right above the Teams finds its Teams, and its items their size and children, through the
    /// items below them. The installation is the upgrade fixture's, with a level of Programs, whose items are Changes, and
    /// a level of Value Streams above it. The Checkout Initiative holds the Epics Login, worked on by Atlas with 3 Work
    /// Items, and Search, worked on by Borealis with 2. The Digital Program holds the Change Portal, the parent of both
    /// Epics, and the Change Archive, with nothing below it. The Growth Value Stream holds Customer, the parent of Portal.
    /// The scenarios ask the unit service of the product, with no web host.
    /// </summary>
    [TestFixture]
    public class UpperItemTeamsAndSizeTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private const int GeneratedTrees = 12;

        private const int Seed = 6455;

        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly LevelId Initiatives = LevelId.Portfolio;

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly LevelId ValueStreams = LevelId.FromNumber(4);

        private static readonly string[] AtlasAndBorealis = ["Atlas", "Borealis"];

        private static readonly string[] OnlyAtlas = ["Atlas"];

        private static readonly string[] GeneratedTeamNames = ["Atlas", "Borealis", "Comet"];

        private readonly HashSet<string> teamsTheReaderMayNotRead = [];

        private ServicePortHarness harness = null!;

        [SetUp]
        public async Task GiveTheScenarioItsInstallation()
        {
            teamsTheReaderMayNotRead.Clear();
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

            await GivenTheInstallationHasProgramsAndValueStreams();
            GivenTheTeamsAtlasBorealisAndComet();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task A_Program_names_the_Teams_working_on_the_Epics_below_its_Changes()
        {
            GivenTheCheckoutDigitalAndGrowthItems();

            var program = await WhenTheUnitIsOpened(Programs, "Digital");

            ThenTheTeamsAre("Digital", program.InvolvedTeams, AtlasAndBorealis);
        }

        [Test]
        public async Task The_settings_of_a_Program_name_the_Teams_working_on_the_Epics_below_its_Changes()
        {
            GivenTheCheckoutDigitalAndGrowthItems();

            var settings = await WhenTheSettingsAreOpened(Programs, "Digital");

            ThenTheTeamsAre("Digital", settings.InvolvedTeams, AtlasAndBorealis);
        }

        [Test]
        public async Task The_list_of_Programs_names_the_Teams_working_on_the_Epics_below_each_Program()
        {
            GivenTheCheckoutDigitalAndGrowthItems();

            var programs = await WhenTheUnitsOfTheLevelAreListed(Programs);

            ThenTheTeamsAre("Digital", programs.Single(unit => unit.Name == "Digital").InvolvedTeams, AtlasAndBorealis);
        }

        [Test]
        public async Task The_details_of_a_Change_show_the_size_of_the_Epics_below_it_and_that_it_has_children()
        {
            GivenTheCheckoutDigitalAndGrowthItems();

            var portal = await WhenTheDetailsOfTheItemAreRead("CH-1");

            Assert.That(
                (portal.Size, portal.HasNoChildWorkItemsYet),
                Is.EqualTo((5, false)),
                $"WHAT: the details of CH-1 show size {portal.Size} and no-children {portal.HasNoChildWorkItemsYet}, expected 5 and False. WHY: the details of an item above the Teams must agree with its row: the summed size of the Epics below it, and children because Epics are below it. HOW: hand the details the same facts from the walk below the item.");
        }

        [Test]
        public async Task A_Change_shows_the_size_of_the_Epics_below_it_and_that_it_has_children()
        {
            GivenTheCheckoutDigitalAndGrowthItems();

            var rows = await WhenTheItemsAreListed(Programs, "Digital");

            ThenTheSizeAndChildrenAre(rows["CH-1"], 5, hasNoChildrenYet: false);
        }

        [Test]
        public async Task A_Change_with_nothing_below_it_shows_size_0_and_that_it_has_no_children_yet()
        {
            GivenTheCheckoutDigitalAndGrowthItems();

            var rows = await WhenTheItemsAreListed(Programs, "Digital");

            ThenTheSizeAndChildrenAre(rows["CH-2"], 0, hasNoChildrenYet: true);
        }

        [Test]
        public async Task A_Value_Stream_two_levels_above_the_Epics_finds_the_same_Teams_and_size()
        {
            GivenTheCheckoutDigitalAndGrowthItems();

            var valueStream = await WhenTheUnitIsOpened(ValueStreams, "Growth");
            var rows = await WhenTheItemsAreListed(ValueStreams, "Growth");

            using (Assert.EnterMultipleScope())
            {
                ThenTheTeamsAre("Growth", valueStream.InvolvedTeams, AtlasAndBorealis);
                ThenTheSizeAndChildrenAre(rows["VS-1"], 5, hasNoChildrenYet: false);
            }
        }

        [Test]
        public async Task The_Initiative_keeps_its_Teams_and_the_size_and_children_of_its_Epics()
        {
            GivenTheCheckoutDigitalAndGrowthItems();

            var initiative = await WhenTheUnitIsOpened(Initiatives, "Checkout");
            var rows = await WhenTheItemsAreListed(Initiatives, "Checkout");

            using (Assert.EnterMultipleScope())
            {
                ThenTheTeamsAre("Checkout", initiative.InvolvedTeams, AtlasAndBorealis);
                ThenTheSizeAndChildrenAre(rows["EP-1"], 3, hasNoChildrenYet: false);
                ThenTheSizeAndChildrenAre(rows["EP-2"], 2, hasNoChildrenYet: false);
            }
        }

        [Test]
        public async Task A_Team_the_reader_may_not_read_is_not_named_on_the_Program()
        {
            GivenTheCheckoutDigitalAndGrowthItems();
            teamsTheReaderMayNotRead.Add("Borealis");

            var program = await WhenTheUnitIsOpened(Programs, "Digital");

            ThenTheTeamsAre("Digital", program.InvolvedTeams, OnlyAtlas);
        }

        /// <summary>
        /// Over generated trees of items on levels 2 to 4, each unit names the union of the Teams of the items
        /// right above the Teams below its items, and each item shows the sum of their sizes and has no children only when
        /// nothing is below it; items on level 2 keep their own answers, and one that no unit holds is below nothing.
        /// </summary>
        [Test]
        public async Task Every_unit_and_item_on_any_level_finds_its_Teams_size_and_children_through_the_items_below()
        {
            var random = new Random(Seed);
            var trees = Enumerable.Range(0, GeneratedTrees).Select(index => AGeneratedTree(random, index)).ToList();
            GivenTheGeneratedTrees(trees);

            foreach (var tree in trees)
            {
                foreach (var level in new[] { Initiatives, Programs, ValueStreams })
                {
                    var unitName = tree.UnitOn(level);
                    var unit = await WhenTheUnitIsOpened(level, unitName);
                    var rows = await WhenTheItemsAreListed(level, unitName);
                    var held = tree.Items.Where(item => item.HolderLevel == level.ToNumber()).ToList();

                    using (Assert.EnterMultipleScope())
                    {
                        Assert.That(
                            unit.InvolvedTeams.Select(team => team.Name).Order(StringComparer.Ordinal),
                            Is.EqualTo(held.SelectMany(tree.TeamsOf).Distinct().Order(StringComparer.Ordinal)),
                            $"WHAT: unit {unitName} of tree {tree.Index}, seed {Seed}, names other Teams than the union over its items. Tree: {tree}. WHY: a unit's Teams are the Team work of the items right above the Teams below each of its items. HOW: walk below each held item to the items right above the Teams and join their Team work.");
                        foreach (var item in held)
                        {
                            var row = rows[item.Reference];
                            Assert.That(
                                (row.Size, row.HasNoChildWorkItemsYet),
                                Is.EqualTo((tree.SizeOf(item), tree.HasNoChildrenYet(item))),
                                $"WHAT: item {item.Reference} of tree {tree.Index}, seed {Seed}, shows size {row.Size} and no-children {row.HasNoChildWorkItemsYet}. Tree: {tree}. WHY: an item above the Teams sums the sizes of the distinct items right above the Teams below it and has no children only when nothing is below it; an item on level 2 keeps its own answers. HOW: take an upper item's size and children from the walk below it.");
                        }
                    }
                }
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

        private void GivenTheTeamsAtlasBorealisAndComet()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var jira = JiraId(scope.ServiceProvider);
            context.Teams.AddRange(GeneratedTeamNames.Select(name => new Team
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

        private void GivenTheCheckoutDigitalAndGrowthItems()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var checkout = context.Portfolios.Single(unit => unit.Name == "Checkout");
            var digital = AUnitOn(Programs, "Digital", JiraId(scope.ServiceProvider));
            var growth = AUnitOn(ValueStreams, "Growth", JiraId(scope.ServiceProvider));
            context.Portfolios.AddRange(digital, growth);
            context.SaveChanges();

            var teams = context.Teams.ToDictionary(team => team.Name);
            context.Features.AddRange(
                AnItem("EP-1", "CH-1", checkout, (teams["Atlas"], 3)),
                AnItem("EP-2", "CH-1", checkout, (teams["Borealis"], 2)),
                AnItem("CH-1", "VS-1", digital),
                AnItem("CH-2", string.Empty, digital),
                AnItem("VS-1", string.Empty, growth));
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);
        }

        private void GivenTheGeneratedTrees(IReadOnlyList<GeneratedTree> trees)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var jira = JiraId(scope.ServiceProvider);
            var teams = context.Teams.ToDictionary(team => team.Name);

            foreach (var tree in trees)
            {
                var units = new[] { Initiatives, Programs, ValueStreams }.ToDictionary(level => level.ToNumber(), level => AUnitOn(level, tree.UnitOn(level), jira));
                context.Portfolios.AddRange(units.Values);
                context.SaveChanges();

                foreach (var item in tree.Items)
                {
                    var feature = AnItem(item.Reference, item.Parent, item.HolderLevel is { } level ? units[level] : null, [.. item.Work.Select(work => (teams[work.Team], work.Total))]);
                    feature.IsUsingDefaultFeatureSize = item.DefaultSized;
                    context.Features.Add(feature);
                }

                context.SaveChanges();
            }

            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);
        }

        // --- When ---

        private async Task<PortfolioDto> WhenTheUnitIsOpened(LevelId level, string unitName)
        {
            using var scope = harness.NewScope();
            var answer = await TheUnitService(scope.ServiceProvider).Get(level.ToNumber(), UnitIdOf(scope.ServiceProvider, unitName));

            return (PortfolioDto)((OkObjectResult)answer).Value!;
        }

        private async Task<PortfolioSettingDto> WhenTheSettingsAreOpened(LevelId level, string unitName)
        {
            using var scope = harness.NewScope();
            var answer = await TheUnitService(scope.ServiceProvider).Settings(level.ToNumber(), UnitIdOf(scope.ServiceProvider, unitName));

            return (PortfolioSettingDto)((OkObjectResult)answer).Value!;
        }

        private async Task<Dictionary<string, FeatureListRowDto>> WhenTheItemsAreListed(LevelId level, string unitName)
        {
            using var scope = harness.NewScope();
            var answer = await TheUnitService(scope.ServiceProvider).Items(level.ToNumber(), UnitIdOf(scope.ServiceProvider, unitName));

            return ((FeatureListDto)((OkObjectResult)answer.Result!).Value!).Features.ToDictionary(row => row.ReferenceId);
        }

        private async Task<IReadOnlyList<PortfolioDto>> WhenTheUnitsOfTheLevelAreListed(LevelId level)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var units = new UnitsController(null!, BuiltAsTheHostBuildsIt<UpperUnitCollectionEndpoints>(services), new SettingBodies(Options.Create(new JsonOptions())))
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal() } },
            };

            var answer = await units.All(level.ToNumber());

            return [.. (IEnumerable<PortfolioDto>)((OkObjectResult)answer).Value!];
        }

        private async Task<FeatureDto> WhenTheDetailsOfTheItemAreRead(string reference)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var itemId = services.GetRequiredService<LighthouseAppContext>().Features.Single(item => item.ReferenceId == reference).Id;
            var details = BuiltAsTheHostBuildsIt<FeaturesController>(services);
            details.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal() } };

            var answer = await details.GetFeatureDetailsById([itemId]);

            return ((List<FeatureDto>)((OkObjectResult)answer.Result!).Value!).Single();
        }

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
            var positions = new Mock<IFeaturePositionMap>();
            positions.Setup(map => map.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<int, int>());
            var moves = new Mock<IFeatureMoveAuthorization>();
            moves.Setup(authorization => authorization.GetVerdictsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IReadOnlyCollection<Feature>>(), It.IsAny<ISet<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IReadOnlyCollection<Feature> requested, ISet<int> _, CancellationToken _) => requested.ToDictionary(feature => feature.Id, _ => FeatureMoveVerdict.Allowed));
            var decision = new DependencyDecision(new DependencyHonourPolicy(), Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
            var units = services.GetRequiredService<IUnitReader>();
            var metrics = new Mock<IWorkOnFeatures>();
            metrics.Setup(service => service.InProgressReferences(It.IsAny<Team>(), It.IsAny<DateTime>())).Returns([]);

            return ActivatorUtilities.CreateInstance<FeatureListService>(
                services,
                listReader,
                rights,
                positions.Object,
                moves.Object,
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

        // The reader may read every unit and every Team except those the scenario hides from them.
        private IRbacAdministrationService TheReadersRights()
        {
            var rights = new Mock<IRbacAdministrationService>();
            rights.Setup(service => service.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => (IReadOnlyList<int>)[.. ids.Where(id => !HiddenTeamIds().Contains(id))]);
            rights.Setup(service => service.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => (IReadOnlyList<int>)[.. ids]);
            return rights.Object;
        }

        private HashSet<int> HiddenTeamIds()
        {
            using var scope = harness.NewScope();
            return [.. scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Teams.Where(team => teamsTheReaderMayNotRead.Contains(team.Name)).Select(team => team.Id)];
        }

        // --- Then ---

        private static void ThenTheTeamsAre(string unitName, IEnumerable<EntityReferenceDto> teams, string[] expected)
            => Assert.That(
                teams.Select(team => team.Name).Order(StringComparer.Ordinal),
                Is.EqualTo(expected),
                $"WHAT: {unitName} names other Teams than {string.Join(", ", expected)}. WHY: a unit's Teams are those working on the items right above the Teams below its items, as far as the reader may read them. HOW: find the Teams through the items below the unit's items, not from the items' own work.");

        private static void ThenTheSizeAndChildrenAre(FeatureListRowDto row, int size, bool hasNoChildrenYet)
            => Assert.That(
                (row.Size, row.HasNoChildWorkItemsYet),
                Is.EqualTo((size, hasNoChildrenYet)),
                $"WHAT: {row.ReferenceId} shows size {row.Size} and no-children {row.HasNoChildWorkItemsYet}, expected {size} and {hasNoChildrenYet}. WHY: an item above the Teams sums the sizes of the items right above the Teams below it, and has no children only when nothing is below it. HOW: take its size and children from the walk below it.");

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

        private static Feature AnItem(string reference, string parent, Portfolio? holder, params (Team Team, int Total)[] work)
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

            if (holder is not null)
            {
                item.UpperUnits.Add(holder);
            }

            return item;
        }

        // --- Generated trees ---

        // Each tree starts from one of the shapes the laws must meet, then grows at random: a level-3 item with nothing
        // below, a level-4 item two levels above the Teams, or a level-2 child held by no unit.
        private static GeneratedTree AGeneratedTree(Random random, int index)
        {
            var items = new List<GeneratedItem>();
            string NextReference() => $"T{index}-{items.Count}";

            switch (index % 3)
            {
                case 0:
                    items.Add(new GeneratedItem(NextReference(), 3, string.Empty, 3, false, []));
                    break;
                case 1:
                    var top = new GeneratedItem(NextReference(), 4, string.Empty, 4, false, []);
                    items.Add(top);
                    var middle = new GeneratedItem(NextReference(), 3, top.Reference, 3, false, []);
                    items.Add(middle);
                    items.Add(new GeneratedItem(NextReference(), 2, middle.Reference, 2, false, [new GeneratedWork("Atlas", 2)]));
                    break;
                default:
                    var parent = new GeneratedItem(NextReference(), 3, string.Empty, 3, false, []);
                    items.Add(parent);
                    items.Add(new GeneratedItem(NextReference(), 2, parent.Reference, null, false, [new GeneratedWork("Comet", 4)]));
                    break;
            }

            var more = random.Next(0, 13 - items.Count);
            for (var count = 0; count < more; count++)
            {
                var level = random.Next(2, 5);
                var above = items.Where(item => item.Level == level + 1).ToList();
                var parentReference = above.Count > 0 && random.Next(4) > 0 ? above[random.Next(above.Count)].Reference : string.Empty;
                if (level == 2)
                {
                    var work = GeneratedTeamNames.Where(_ => random.Next(2) == 0).Select(team => new GeneratedWork(team, random.Next(0, 6))).ToList();
                    items.Add(new GeneratedItem(NextReference(), 2, parentReference, random.Next(4) == 0 ? null : 2, random.Next(5) == 0, work));
                }
                else
                {
                    items.Add(new GeneratedItem(NextReference(), level, parentReference, level, false, []));
                }
            }

            return new GeneratedTree(index, items);
        }

        private sealed record GeneratedWork(string Team, int Total)
        {
            public override string ToString() => $"{Team}:{Total}";
        }

        private sealed record GeneratedItem(string Reference, int Level, string Parent, int? HolderLevel, bool DefaultSized, IReadOnlyList<GeneratedWork> Work)
        {
            public int OwnSize => DefaultSized ? 0 : Work.Sum(work => work.Total);

            public override string ToString() => $"{Reference}(level {Level}, parent '{Parent}', held on {HolderLevel?.ToString() ?? "none"}, default {DefaultSized}, work [{string.Join(" ", Work)}])";
        }

        private sealed record GeneratedTree(int Index, IReadOnlyList<GeneratedItem> Items)
        {
            public string UnitOn(LevelId level) => $"Tree {Index} level {level.ToNumber()}";

            public IEnumerable<string> TeamsOf(GeneratedItem item)
                => item.Level == 2 ? item.Work.Select(work => work.Team) : RightAboveTheTeamsBelow(item).SelectMany(below => below.Work.Select(work => work.Team));

            public int SizeOf(GeneratedItem item) => item.Level == 2 ? item.OwnSize : RightAboveTheTeamsBelow(item).Sum(below => below.OwnSize);

            public bool HasNoChildrenYet(GeneratedItem item)
                => item.Level == 2 ? item.Work.Sum(work => work.Total) == 0 && !item.DefaultSized : !Items.Any(other => IsBelow(other, item));

            // The reference: every level-2 item a unit holds whose chain of parents reaches the item.
            private IEnumerable<GeneratedItem> RightAboveTheTeamsBelow(GeneratedItem item) => Items.Where(other => other.Level == 2 && IsBelow(other, item));

            private bool IsBelow(GeneratedItem other, GeneratedItem item)
            {
                if (other.HolderLevel is null)
                {
                    return false;
                }

                var current = other;
                while (current.Parent.Length > 0 && Items.FirstOrDefault(candidate => candidate.Reference == current.Parent) is { } parent)
                {
                    if (parent == item)
                    {
                        return true;
                    }

                    current = parent;
                }

                return false;
            }

            public override string ToString() => string.Join("; ", Items);
        }
    }
}
