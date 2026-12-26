using Lighthouse.Backend.Modules.FlowMetrics.Application;
using System.Collections;
using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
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
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.UnitsOnAnyLevel
{
    /// <summary>
    /// The Active Work column of a unit's item list, on any level: an item is active when some Team has a Work Item in
    /// progress under an item right above the Teams anywhere below it. The list names the Teams the reader may read, and
    /// marks an item active through a Team the reader may not read without naming that Team.
    ///
    /// The installation is the upgrade fixture's, with a level of Programs (items: Changes) and a level of Value Streams
    /// above it. The Teams are Atlas, which the reader may read, and Hidden, which they may not. The Initiatives Checkout
    /// and Billing hold the Epics, the Program Digital holds the Changes, the Value Stream Growth holds Customer:
    ///
    ///   VS-1 Customer      (Growth)    above CH-1
    ///   CH-1 Login         (Digital)   above EP-1, which both Checkout and Billing hold, Atlas in progress
    ///   CH-2 Payments      (Digital)   above EP-2, Hidden in progress
    ///   CH-3 Search        (Digital)   above EP-3, Atlas in progress, and EP-4, Hidden in progress
    ///   CH-4 Archive       (Digital)   above EP-5, which Atlas and Hidden work on, nothing in progress
    ///   CH-5 Partners      (Digital)   above EP-6, held by Billing, Atlas in progress
    ///   CY-A and CY-B      (Digital)   each the parent of the other, CY-B above EP-8, Atlas in progress
    ///   a Change without a reference id (Digital), and EP-7 without a parent, Atlas in progress
    ///
    /// The scenarios read the list as the unit page does, through the feature list service of the product and the rows it
    /// is mapped to, with no web host.
    /// </summary>
    [TestFixture]
    public class ActiveWorkOnAnyLevelTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private const string Atlas = "Atlas";

        private const string Borealis = "Borealis";

        private const string Hidden = "Hidden";

        private const int GeneratedTrees = 6;

        private const int Seed = 6922;

        private static readonly TimeSpan LongestRead = TimeSpan.FromSeconds(20);

        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly LevelId Initiatives = LevelId.Portfolio;

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly LevelId ValueStreams = LevelId.FromNumber(4);

        private static readonly string[] TeamNames = [Atlas, Borealis, Hidden];

        private static readonly ClaimsPrincipal Reader = new();

        private readonly HashSet<string> teamsTheReaderMayNotRead = [];

        private readonly Dictionary<string, HashSet<string>> inProgressByTeam = [];

        private ServicePortHarness harness = null!;

        [SetUp]
        public async Task GiveTheScenarioItsInstallation()
        {
            teamsTheReaderMayNotRead.Clear();
            inProgressByTeam.Clear();
            harness = await AnInstallation();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [TestCase("CH-1", new[] { Atlas }, false, TestName = "A Change is active and names the Team at work on the Epic below it, once, though two units hold that Epic")]
        [TestCase("CH-2", new string[0], true, TestName = "A Change worked on only by a Team the reader may not read is active without naming a Team")]
        [TestCase("CH-3", new[] { Atlas }, true, TestName = "A Change worked on by a readable and a hidden Team names only the readable one and is marked active through a hidden Team")]
        [TestCase("CH-4", new string[0], false, TestName = "A Change whose Teams have nothing in progress below it is idle")]
        [TestCase("CH-5", new[] { Atlas }, false, TestName = "A Change is active through an Epic below it that another unit holds")]
        [TestCase("CY-A", new[] { Atlas }, false, TestName = "A Change on a loop of parent links is active through the Epic below the loop, and the read ends")]
        [TestCase("CY-B", new[] { Atlas }, false, TestName = "The other Change on the loop is active through the same Epic, named once")]
        public async Task Each_Change_of_a_Program_shows_whether_a_Team_is_at_work_below_it(string change, string[] named, bool activeThroughHiddenTeams)
        {
            GivenTheCheckoutBillingDigitalAndGrowthItems();

            var list = await WhenTheItemsAreListed("Digital");

            ThenTheItemShows(list, change, named, activeThroughHiddenTeams);
        }

        [Test]
        public async Task A_Value_Stream_two_levels_above_the_Epics_names_the_Team_at_work_below_it()
        {
            GivenTheCheckoutBillingDigitalAndGrowthItems();

            var list = await WhenTheItemsAreListed("Growth");

            ThenTheItemShows(list, "VS-1", [Atlas], activeThroughHiddenTeams: false);
        }

        [Test]
        public async Task A_Change_without_a_reference_id_is_not_walked_and_no_Team_is_named_for_it()
        {
            GivenTheCheckoutBillingDigitalAndGrowthItems();

            var list = await WhenTheItemsAreListed("Digital");

            ThenNothingIsSaidOfAnItemWithoutAReferenceId(list);
        }

        [Test]
        public async Task No_list_of_any_level_identifies_a_Team_the_reader_may_not_read()
        {
            GivenTheCheckoutBillingDigitalAndGrowthItems();

            var lists = new[] { await WhenTheItemsAreListed("Checkout"), await WhenTheItemsAreListed("Digital"), await WhenTheItemsAreListed("Growth") };

            ThenNoTeamIsIdentified(lists, Hidden);
        }

        [TestCase("EP-1", new[] { Atlas }, false, TestName = "An Epic keeps naming the Team in progress on it")]
        [TestCase("EP-3", new[] { Atlas }, false, TestName = "An Epic keeps naming its Team when a hidden Team works on its sibling")]
        [TestCase("EP-5", new string[0], false, TestName = "An Epic whose Teams have nothing in progress on it stays idle")]
        [TestCase("EP-2", new string[0], true, TestName = "An Epic worked on only by a Team the reader may not read is active without naming a Team")]
        public async Task Each_Epic_of_an_Initiative_keeps_todays_check_and_marks_hidden_Teams(string epic, string[] named, bool activeThroughHiddenTeams)
        {
            GivenTheCheckoutBillingDigitalAndGrowthItems();

            var list = await WhenTheItemsAreListed("Checkout");

            ThenTheItemShows(list, epic, named, activeThroughHiddenTeams);
        }

        /// <summary>
        /// Over generated forests of items on levels 2 to 4, with loops of parent links, reference ids stored twice,
        /// children another unit holds, items without a reference id, items active only through a hidden Team, items
        /// active through a readable and a hidden Team, and idle items: every listed item names exactly the readable Teams
        /// in progress on an item right above the Teams reachable below it (the item itself on level 2, with today's
        /// check), each once, and is marked when a hidden Team is. The expected answer is a plain fixpoint over the
        /// generated parent links, not the walk of the product, so a shared mistake cannot hide. A failing forest is
        /// shrunk by dropping one item at a time while it still fails, and printed with the seed.
        /// </summary>
        [Test]
        public async Task Every_item_on_any_level_is_active_by_the_Teams_in_progress_anywhere_below_it()
        {
            var random = new Random(Seed);
            var trees = Enumerable.Range(0, GeneratedTrees).Select(index => AGeneratedTree(random, index)).ToList();

            foreach (var tree in trees)
            {
                var failure = await TheFailureOfAFreshRead(tree);
                if (failure is not null)
                {
                    var smallest = await TheSmallestStillFailing(tree);
                    Assert.Fail($"{await TheFailureOfAFreshRead(smallest) ?? failure} Seed {Seed}, forest {tree.Index}, smallest failing forest: {smallest}. WHY: an item is active when some Team is in progress on an item right above the Teams anywhere below it, named only when the reader may read it and never more than once. HOW: walk below each listed item once, ending on loops, and match each Team's in-progress reference ids against the items it holds work on.");
                }
            }
        }

        // --- Given ---

        private async Task<ServicePortHarness> AnInstallation()
        {
            var queue = new QueueThatRunsAtOnce();
            var installation = new ServicePortHarness(services =>
            {
                services.AddForecasting();
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddLeafCapacity();
                services.AddDefaultSizeGuess();
                services.AddForecastFingerprint();
                UpgradeFixture.RegisterTheForecastingInstallation(services, Today);
                services.AddScoped<IUnitDirectory, UnitDirectory>();
                services.AddScoped(_ => TheReadersRights());
                services.AddScoped(_ => TheTeamsWorkInProgress());
                services.AddScoped<FeatureListActiveWork>();
            });
            queue.RunIn(installation.NewScope);
            harness = installation;

            using (var scope = installation.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);
            }

            using (var starting = installation.NewScope())
            {
                await starting.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                foreach (var seeder in starting.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            await GivenALevelWasAddedOnTop(installation, new LevelNames("Program", "Programs", "Change", "Changes"));
            await GivenALevelWasAddedOnTop(installation, new LevelNames("Value Stream", "Value Streams", "Capability", "Capabilities"));

            using var setUp = installation.NewScope();
            var context = setUp.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var jira = JiraId(setUp.ServiceProvider);
            await setUp.ServiceProvider.GetRequiredService<IConnectionMappingStore>().Save(
                ConnectionMapping.From(jira, new Dictionary<LevelId, IReadOnlyList<string>>
                {
                    [LevelId.Team] = ["User Story", "Bug"],
                    [Initiatives] = ["Epic"],
                    [Programs] = ["Change"],
                    [ValueStreams] = ["Story"],
                }),
                CancellationToken.None);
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

            return installation;
        }

        private static async Task GivenALevelWasAddedOnTop(ServicePortHarness installation, LevelNames names)
        {
            using var scope = installation.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(names);
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"a level of {names.UnitPlural} must be added on top before the scenario's step; the add answered {outcome}");
        }

        private void GivenTheCheckoutBillingDigitalAndGrowthItems()
        {
            teamsTheReaderMayNotRead.Add(Hidden);
            GivenInProgress(Atlas, "EP-1", "EP-3", "EP-6", "EP-7", "EP-8");
            GivenInProgress(Hidden, "EP-2", "EP-4");

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var jira = JiraId(scope.ServiceProvider);
            var checkout = context.Portfolios.Single(unit => unit.Name == "Checkout");
            var billing = AUnitOn(Initiatives, "Billing", jira);
            var digital = AUnitOn(Programs, "Digital", jira);
            var growth = AUnitOn(ValueStreams, "Growth", jira);
            context.Portfolios.AddRange(billing, digital, growth);
            context.SaveChanges();

            var teams = context.Teams.ToDictionary(team => team.Name);
            context.Features.AddRange(
                AnItem("EP-1", "CH-1", checkout, teams[Atlas]),
                AnItem("EP-1", "CH-1", billing, teams[Atlas]),
                AnItem("EP-2", "CH-2", checkout, teams[Hidden]),
                AnItem("EP-3", "CH-3", checkout, teams[Atlas]),
                AnItem("EP-4", "CH-3", checkout, teams[Hidden]),
                AnItem("EP-5", "CH-4", checkout, teams[Atlas], teams[Hidden]),
                AnItem("EP-6", "CH-5", billing, teams[Atlas]),
                AnItem("EP-7", string.Empty, checkout, teams[Atlas]),
                AnItem("EP-8", "CY-B", checkout, teams[Atlas]),
                AnItem("CH-1", "VS-1", digital),
                AnItem("CH-2", string.Empty, digital),
                AnItem("CH-3", string.Empty, digital),
                AnItem("CH-4", string.Empty, digital),
                AnItem("CH-5", string.Empty, digital),
                AnItem("CY-A", "CY-B", digital),
                AnItem("CY-B", "CY-A", digital),
                AnItem(string.Empty, string.Empty, digital),
                AnItem("VS-1", string.Empty, growth));
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);
        }

        private void GivenInProgress(string team, params string[] references)
        {
            if (!inProgressByTeam.TryGetValue(team, out var inProgress))
            {
                inProgress = new HashSet<string>(StringComparer.Ordinal);
                inProgressByTeam[team] = inProgress;
            }

            inProgress.UnionWith(references);
        }

        private void GivenTheGeneratedTree(GeneratedTree tree)
        {
            teamsTheReaderMayNotRead.Clear();
            teamsTheReaderMayNotRead.UnionWith(tree.HiddenTeams);
            inProgressByTeam.Clear();
            foreach (var item in tree.Items)
            {
                foreach (var work in item.Work.Where(work => work.InProgress))
                {
                    GivenInProgress(work.Team, item.Reference);
                }
            }

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var jira = JiraId(scope.ServiceProvider);
            var units = new Dictionary<string, Portfolio>
            {
                ["2a"] = AUnitOn(Initiatives, tree.UnitOf("2a"), jira),
                ["2b"] = AUnitOn(Initiatives, tree.UnitOf("2b"), jira),
                ["3"] = AUnitOn(Programs, tree.UnitOf("3"), jira),
                ["4"] = AUnitOn(ValueStreams, tree.UnitOf("4"), jira),
            };
            context.Portfolios.AddRange(units.Values);
            context.SaveChanges();

            var teams = context.Teams.ToDictionary(team => team.Name);
            context.Features.AddRange(tree.Items.Select(item => AnItem(item.Reference, item.Parent, item.Holder is { } holder ? units[holder] : null, [.. item.Work.Select(work => teams[work.Team])])));
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);
        }

        // --- When ---

        private async Task<ListAnswer> WhenTheItemsAreListed(string unitName)
        {
            var reading = Task.Run(async () =>
            {
                using var scope = harness.NewScope();
                var services = scope.ServiceProvider;
                var read = await TheFeatureListService(services).ForUpperUnitAsync(Reader, UnitIdOf(services, unitName), CancellationToken.None);
                var answer = await ActivatorUtilities.CreateInstance<FeatureListRows>(services).Of(read);
                var teamNames = services.GetRequiredService<LighthouseAppContext>().Teams.ToDictionary(team => team.Id, team => team.Name);
                return new ListAnswer(unitName, answer, teamNames);
            });

            try
            {
                return await reading.WaitAsync(LongestRead);
            }
            catch (TimeoutException)
            {
                Assert.Fail($"WHAT: the item list of {unitName} gave no answer within {LongestRead.TotalSeconds} seconds. WHY: parent links may form a loop, and the walk below an item must end on it rather than go round. HOW: keep the items already seen and walk each item once.");
                throw;
            }
        }

        // The feature list service of the product, its active work as the container builds it; the order, the moves and
        // the dependency rendering are doubles that allow everything, since the column reads none of them.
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

            return ActivatorUtilities.CreateInstance<FeatureListService>(
                services,
                listReader,
                rights,
                positions.Object,
                moves.Object,
                new FeatureDependencyRendering(listReader, rights, decision, services.GetRequiredService<IItemForecastReader>()),
                services.GetRequiredService<FeatureListActiveWork>(),
                new FeatureListOwners(services.GetRequiredService<IUnitReader>()));
        }

        // The reader may read every unit, and every Team but those the scenario hides from them.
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

        // What each Team has in progress today, by the reference ids of the items its Work Items sit under.
        private IWorkOnFeatures TheTeamsWorkInProgress()
        {
            var metrics = new Mock<IWorkOnFeatures>();
            metrics.Setup(service => service.InProgressReferences(It.IsAny<Team>(), It.IsAny<DateTime>()))
                .Returns((Team team, DateTime _) => (IReadOnlyList<string?>)[.. inProgressByTeam.GetValueOrDefault(team.Name) ?? []]);
            return metrics.Object;
        }

        // --- Then ---

        private static void ThenTheItemShows(ListAnswer list, string reference, string[] named, bool activeThroughHiddenTeams)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    list.TeamsNaming(reference),
                    Is.EqualTo(named.Order(StringComparer.Ordinal)),
                    $"WHAT: on the list of {list.UnitName}, {reference} is named by [{string.Join(", ", list.TeamsNaming(reference))}], expected [{string.Join(", ", named)}]. WHY: an item names, once each, the Teams the reader may read that are in progress on an item right above the Teams below it, at any depth; the item right above the Teams keeps today's check. HOW: walk below each listed item to the items right above the Teams and put the listed item's reference id into the work of each readable Team in progress on one of them.");
                ThenActiveThroughHiddenTeamsIs(list, reference, activeThroughHiddenTeams);
            }
        }

        private static void ThenActiveThroughHiddenTeamsIs(ListAnswer list, string reference, bool expected)
        {
            if (list.ActiveThroughUnreadableTeams is not { } marked)
            {
                Assert.Fail($"WHAT: the list of {list.UnitName} carries no activeThroughUnreadableTeams, so whether {reference} is active through a Team the reader may not read cannot be told (expected {expected}). WHY: an item worked on only by hidden Teams must still show as active, without naming them. HOW: add the reference ids of such items to the list answer as ActiveThroughUnreadableTeams.");
                return;
            }

            Assert.That(
                marked.Contains(reference),
                Is.EqualTo(expected),
                $"WHAT: on the list of {list.UnitName}, {reference} is {(marked.Contains(reference) ? "" : "not ")}marked active through a hidden Team; the marked items are [{string.Join(", ", marked)}]. WHY: an item is marked exactly when a Team the reader may not read is in progress on an item right above the Teams below it (or on the item itself right above the Teams). HOW: mark the listed item's reference id for each unreadable Team in progress below it, instead of dropping it.");
        }

        private static void ThenNothingIsSaidOfAnItemWithoutAReferenceId(ListAnswer list)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    list.TeamsNaming(string.Empty),
                    Is.Empty,
                    $"WHAT: on the list of {list.UnitName} an item without a reference id is named by [{string.Join(", ", list.TeamsNaming(string.Empty))}]. WHY: an item without a reference id has no children by its parent links and no Team can be in progress on it. HOW: skip items without a reference id when walking and matching.");
                ThenActiveThroughHiddenTeamsIs(list, string.Empty, expected: false);
            }
        }

        private static void ThenNoTeamIsIdentified(IEnumerable<ListAnswer> lists, string team)
        {
            foreach (var list in lists)
            {
                Assert.That(
                    list.NamedTeams,
                    Does.Not.Contain(team),
                    $"WHAT: the list of {list.UnitName} carries the active work of {team}, a Team the reader may not read. WHY: a hidden Team's id must never travel to the reader. HOW: drop unreadable Teams from the active work and only mark the items they are in progress on.");
            }
        }

        // --- Generated forests ---

        private async Task<string?> TheFailureOfAFreshRead(GeneratedTree tree)
        {
            harness.Dispose();
            harness = await AnInstallation();
            GivenTheGeneratedTree(tree);

            foreach (var holder in new[] { "2a", "3", "4" })
            {
                var list = await WhenTheItemsAreListed(tree.UnitOf(holder));
                if (list.NamedTeams.Any(tree.HiddenTeams.Contains))
                {
                    return $"WHAT: the list of {list.UnitName} identifies a hidden Team.";
                }

                foreach (var reference in tree.Items.Where(item => item.Holder == holder && item.Reference.Length > 0).Select(item => item.Reference).Distinct(StringComparer.Ordinal))
                {
                    var (named, marked) = tree.ExpectedFor(reference, holder);
                    if (!list.TeamsNaming(reference).SequenceEqual(named))
                    {
                        return $"WHAT: on the list of {list.UnitName}, {reference} is named by [{string.Join(", ", list.TeamsNaming(reference))}], expected [{string.Join(", ", named)}].";
                    }

                    if (list.ActiveThroughUnreadableTeams?.Contains(reference) != marked)
                    {
                        return $"WHAT: on the list of {list.UnitName}, {reference} is marked active through a hidden Team: {list.ActiveThroughUnreadableTeams?.Contains(reference).ToString() ?? "the answer carries no such list"}, expected {marked}.";
                    }
                }

                if (list.TeamsNaming(string.Empty).Count > 0 || list.ActiveThroughUnreadableTeams?.Contains(string.Empty) == true)
                {
                    return $"WHAT: the list of {list.UnitName} says an item without a reference id is active.";
                }
            }

            return null;
        }

        // Drops one item at a time while the forest still fails, with a fresh installation for each try.
        private async Task<GeneratedTree> TheSmallestStillFailing(GeneratedTree tree)
        {
            const int MostTries = 12;
            var tries = 0;
            var smallest = tree;
            var index = 0;
            while (index < smallest.Items.Count && tries < MostTries)
            {
                var candidate = smallest with { Items = [.. smallest.Items.Where((_, position) => position != index)] };
                tries++;
                if (await TheFailureOfAFreshRead(candidate) is not null)
                {
                    smallest = candidate;
                }
                else
                {
                    index++;
                }
            }

            return smallest;
        }

        // Each forest starts from the shapes the laws must meet, then grows at random up to 40 items.
        private static GeneratedTree AGeneratedTree(Random random, int index)
        {
            var hidden = TeamNames[random.Next(TeamNames.Length)];
            var readable = TeamNames.Where(team => team != hidden).ElementAt(random.Next(TeamNames.Length - 1));
            var third = TeamNames.Single(team => team != hidden && team != readable);
            HashSet<string> hiddenTeams = random.Next(3) == 0 ? [hidden, third] : [hidden];
            string Ref(int number) => $"G{index}-{number}";

            var items = new List<GeneratedItem>
            {
                new(Ref(11), "4", string.Empty, []),
                new(Ref(0), "3", Ref(11), []),
                new(Ref(1), "2a", Ref(0), [new(readable, true)]),
                new(Ref(2), "3", Ref(3), []),
                new(Ref(3), "3", Ref(2), []),
                new(Ref(4), "2b", Ref(3), [new(hidden, true)]),
                new(Ref(5), "3", string.Empty, []),
                new(Ref(6), "2a", Ref(5), [new(readable, true), new(hidden, true)]),
                new(Ref(6), "2b", Ref(5), [new(readable, false)]),
                new(Ref(8), "3", string.Empty, []),
                new(Ref(9), "2a", Ref(8), [new(readable, false), new(hidden, false)]),
                new(string.Empty, "3", string.Empty, []),
                new(Ref(12), null, string.Empty, [new(readable, true)]),
            };

            var more = random.Next(0, 40 - items.Count);
            for (var count = 0; count < more; count++)
            {
                var level = random.Next(2, 5);
                var reference = random.Next(10) == 0 ? string.Empty : Ref(100 + count);
                var above = items.Where(item => item.Level == level + 1 && item.Reference.Length > 0).ToList();
                var anyUpper = items.Where(item => item.Level >= 3 && item.Reference.Length > 0).ToList();
                var roll = random.Next(10);
                var parent = roll < 7 && above.Count > 0 ? above[random.Next(above.Count)].Reference
                    : roll < 8 && anyUpper.Count > 0 ? anyUpper[random.Next(anyUpper.Count)].Reference
                    : string.Empty;
                if (level == 2)
                {
                    var lower = items.Where(item => item.Level == 2 && item.Reference.Length > 0).ToList();
                    if (random.Next(8) == 0 && lower.Count > 0)
                    {
                        reference = lower[random.Next(lower.Count)].Reference;
                    }

                    var holder = random.Next(4) switch { 0 => null, 1 => "2b", _ => "2a" };
                    var work = TeamNames.Where(_ => random.Next(2) == 0).Select(team => new GeneratedWork(team, random.Next(2) == 0)).ToList();
                    items.Add(new GeneratedItem(reference, holder, parent, work));
                }
                else
                {
                    items.Add(new GeneratedItem(reference, level.ToString(System.Globalization.CultureInfo.InvariantCulture), parent, []));
                }
            }

            return new GeneratedTree(index, hiddenTeams, items);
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

        private static Feature AnItem(string reference, string parent, Portfolio? holder, params Team[] teamsWithWork)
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
            foreach (var team in teamsWithWork)
            {
                item.AddOrUpdateWorkForTeam(team, 2, 3);
            }

            if (holder is not null)
            {
                item.UpperUnits.Add(holder);
            }

            return item;
        }

        /// <summary>What one list answer says about active work, read by reference id and Team name.</summary>
        private sealed class ListAnswer(string unitName, FeatureListDto answer, IReadOnlyDictionary<int, string> teamNames)
        {
            public string UnitName { get; } = unitName;

            /// <summary>The Teams naming an item, once per time they name it, so a Team named twice shows twice.</summary>
            public IReadOnlyList<string> TeamsNaming(string reference)
                => [.. answer.ActiveWork
                    .SelectMany(work => work.FeatureReferenceIds.Where(named => named == reference).Select(_ => teamNames.GetValueOrDefault(work.TeamId, $"Team {work.TeamId}")))
                    .Order(StringComparer.Ordinal)];

            public IReadOnlyList<string> NamedTeams => [.. answer.ActiveWork.Select(work => teamNames.GetValueOrDefault(work.TeamId, $"Team {work.TeamId}"))];

            // Read by name: the answer gains this list with the change, and a missing list must fail as an answer, not a build.
            public IReadOnlyList<string>? ActiveThroughUnreadableTeams
                => answer.GetType().GetProperty("ActiveThroughUnreadableTeams")?.GetValue(answer) is IEnumerable marked
                    ? [.. marked.Cast<object>().Select(reference => reference.ToString() ?? string.Empty)]
                    : null;
        }

        private sealed record GeneratedWork(string Team, bool InProgress)
        {
            public override string ToString() => InProgress ? $"{Team}*" : Team;
        }

        /// <summary>An item and the unit holding it: 2a and 2b are two Initiatives, 3 the Program, 4 the Value Stream, none no unit.</summary>
        private sealed record GeneratedItem(string Reference, string? Holder, string Parent, IReadOnlyList<GeneratedWork> Work)
        {
            public int Level => Holder is null or "2a" or "2b" ? 2 : int.Parse(Holder, System.Globalization.CultureInfo.InvariantCulture);

            public bool IsAboveTheTeams => Level >= 3;

            public override string ToString() => $"'{Reference}'(held {Holder ?? "none"}, parent '{Parent}', work [{string.Join(" ", Work)}])";
        }

        private sealed record GeneratedTree(int Index, IReadOnlySet<string> HiddenTeams, IReadOnlyList<GeneratedItem> Items)
        {
            public string UnitOf(string holder) => $"Forest {Index} unit {holder}";

            /// <summary>The readable Teams naming a reference id on the list of a unit, and whether a hidden Team marks it.</summary>
            public (IReadOnlyList<string> Named, bool Marked) ExpectedFor(string reference, string holder)
            {
                var listed = Items.Where(item => item.Holder == holder).ToList();
                var atWork = Items.Where(item => item.Holder == holder && item.Reference == reference)
                    .SelectMany(item => item.IsAboveTheTeams ? AtWorkBelow(item) : AtWorkToday(item, listed))
                    .ToHashSet(StringComparer.Ordinal);

                return ([.. atWork.Where(team => !HiddenTeams.Contains(team)).Order(StringComparer.Ordinal)], atWork.Any(HiddenTeams.Contains));
            }

            private HashSet<string> InProgress(string team)
                => Items.Where(item => item.Reference.Length > 0 && item.Work.Any(work => work.Team == team && work.InProgress)).Select(item => item.Reference).ToHashSet(StringComparer.Ordinal);

            // Today's check right above the Teams: a Team with work on any listed item that is in progress on this one.
            private IEnumerable<string> AtWorkToday(GeneratedItem item, IReadOnlyList<GeneratedItem> listed)
                => listed.SelectMany(other => other.Work).Select(work => work.Team).Distinct().Where(team => InProgress(team).Contains(item.Reference));

            private IEnumerable<string> AtWorkBelow(GeneratedItem item)
                => Reachable(item).Where(below => !below.IsAboveTheTeams)
                    .SelectMany(below => below.Work.Where(work => below.Reference.Length > 0 && InProgress(work.Team).Contains(below.Reference)).Select(work => work.Team));

            // A plain fixpoint over the parent links: children by reference id, going on only through items above the Teams.
            private HashSet<GeneratedItem> Reachable(GeneratedItem item)
            {
                var reached = new HashSet<GeneratedItem>(ReferenceEqualityComparer.Instance);
                var grown = true;
                while (grown)
                {
                    var parents = reached.Where(found => found.IsAboveTheTeams).Append(item).Select(found => found.Reference).Where(found => found.Length > 0).ToHashSet(StringComparer.Ordinal);
                    var next = Items.Where(candidate => parents.Contains(candidate.Parent)).ToList();
                    var added = next.Where(reached.Add).ToList();
                    grown = added.Count > 0;
                }

                return reached;
            }

            public override string ToString() => $"hidden [{string.Join(", ", HiddenTeams)}]; {string.Join("; ", Items)}";
        }
    }
}
