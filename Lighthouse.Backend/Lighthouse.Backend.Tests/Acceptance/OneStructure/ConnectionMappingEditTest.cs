using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation.Seeding;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// A System Admin edits which item types a connection maps onto each level. Adding a type puts it last on its level
    /// and ticks it for no unit. Removing a type the admin confirmed the readers of narrows exactly those units, marks a
    /// unit left with none as needing a type and asks for their data to be fetched again; a removal decided on an
    /// outdated view changes nothing. A unit save that read the list before a removal committed is refused, so no unit
    /// ever keeps a type its level no longer lists.
    ///
    /// The installation is an upgraded one: a Jira connection whose Team level the upgrade filled from Team A
    /// (Story, Bug, Spike), Team B (Spike) and Team C (Story), so it lists Story, Bug, Spike; its Portfolio level holds
    /// no Portfolio and lists Jira's create default Epic. A Linear connection holds no unit.
    /// </summary>
    [TestFixture]
    public class ConnectionMappingEditTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private const string Linear = "linear.app/letpeoplework";

        private static readonly LevelId TeamLevel = LevelId.Team;

        private static readonly LevelId PortfolioLevel = LevelId.Portfolio;

        private const string TeamA = "Team A";

        private const string TeamB = "Team B";

        private const string TeamC = "Team C";

        private static readonly string[] StoryBugSpike = ["Story", "Bug", "Spike"];

        private static readonly string[] StoryBug = ["Story", "Bug"];

        private static readonly string[] JustStory = ["Story"];

        private static readonly string[] JustSpike = ["Spike"];

        private ServicePortHarness harness = null!;

        private FetchShapeChangesSeen fetchShapes = null!;

        private AnotherWriteInBetween another = null!;

        [SetUp]
        public void SetUp()
        {
            fetchShapes = new FetchShapeChangesSeen();
            another = new AnotherWriteInBetween();
            var queue = new QueueThatRunsAtOnce();
            var seen = fetchShapes;
            var inBetween = another;
            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddSingleton<IDomainEventHandler<ConnectionFetchShapeChanged>>(seen);
                services.AddScoped<UnitItemTypes>();
                services.AddScoped<IUnitItemTypes>(provider => new UnitItemTypesThatAnotherWriteOvertakes(
                    provider.GetRequiredService<UnitItemTypes>(), provider.GetRequiredService<IServiceScopeFactory>(), inBetween));
            });
            queue.RunIn(harness.NewScope);
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        public async Task The_mapping_read_lists_each_levels_types_in_order_with_how_many_units_could_read_them()
        {
            await GivenTheUpgradedInstallationHasStarted();

            var mapping = await WhenTheMappingIsRead(Jira);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(mapping.ConnectionId, Is.EqualTo(ConnectionNamed(Jira)),
                $"WHAT: the read of {Jira} answered connection {mapping.ConnectionId}. WHY: the tab shows the mapping of the connection asked for. HOW: answer the connection's own id.");
            Assert.That(mapping.UsesItemTypes, Is.True,
                "WHAT: the Jira mapping reads usesItemTypes false. WHY: Jira narrows a query by item types, so its mapping is edited. HOW: answer true for every tracker but Linear.");
            Assert.That(mapping.Version, Is.Not.Empty,
                "WHAT: the read answered no version. WHY: every admin write sends back the version it was decided on, so an outdated one is refused. HOW: answer the version of the level rows read.");
            ThenTheMappingIs(mapping, "Team (3 units): Story, Bug, Spike | Portfolio (0 units): Epic");
        }

        [Test]
        public async Task Adding_a_type_puts_it_last_on_its_level_and_ticks_it_for_no_Team()
        {
            await GivenTheUpgradedInstallationHasStarted();
            var version = await GivenTheAdminReadTheVersion(Jira);

            var outcome = await WhenAnAdminAdds(TeamLevel, "Task", version);

            using var _ = Assert.EnterMultipleScope();
            ThenTheWriteIsDone(outcome);
            ThenTheMappingIs(await MappingOf(Jira), "Team (3 units): Story, Bug, Spike, Task | Portfolio (0 units): Epic");
            await ThenTheTeamReads(TeamA, StoryBugSpike, needsItemTypes: false);
            await ThenTheTeamReads(TeamB, JustSpike, needsItemTypes: false);
            await ThenTheTeamReads(TeamC, JustStory, needsItemTypes: false);
            ThenNoFetchWasAskedFor();
        }

        /// <summary>A type may sit on both levels; each level flags it, whatever the case it is written in.</summary>
        [TestCase("Story")]
        [TestCase("story")]
        public async Task A_type_added_to_the_Portfolio_level_that_the_Team_level_lists_is_accepted_and_flagged_on_both_levels(string spelling)
        {
            await GivenTheUpgradedInstallationHasStarted();
            var version = await GivenTheAdminReadTheVersion(Jira);

            var outcome = await WhenAnAdminAdds(PortfolioLevel, spelling, version);

            using var _ = Assert.EnterMultipleScope();
            ThenTheWriteIsDone(outcome);
            ThenTheMappingIs(await MappingOf(Jira), $"Team (3 units): Story (on both levels), Bug, Spike | Portfolio (0 units): Epic, {spelling} (on both levels)");
            ThenNoFetchWasAskedFor();
        }

        [Test]
        public async Task An_add_makes_the_level_the_admins_so_a_Portfolio_naming_a_type_it_does_not_list_is_refused()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenAnAdminAdded(PortfolioLevel, "Story");

            var outcome = await WhenAPortfolioIsCreated("Checkout", "Initiative");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.ItemTypeNotMapped>().With.Property(nameof(UnitSaveOutcome.ItemTypeNotMapped.Type)).EqualTo("Initiative"),
                $"WHAT: creating a Portfolio reading Initiative after the admin wrote the Portfolio level answered {outcome}. WHY: once an admin wrote a level, only the admin decides "
                + "what it lists, so a unit can no longer add a type to it. HOW: mark every level an admin edits as written by the admin.");
            ThenTheMappingIs(await MappingOf(Jira), "Team (3 units): Story (on both levels), Bug, Spike | Portfolio (0 units): Epic, Story (on both levels)");
        }

        [Test]
        public async Task With_level_two_removed_the_read_answers_the_Team_level_only_and_flags_no_type()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenAnAdminAdded(PortfolioLevel, "Story");
            await GivenLevelTwoIsRemoved();

            var mapping = await WhenTheMappingIsRead(Jira);

            ThenTheMappingIs(mapping, "Team (3 units): Story, Bug, Spike");
        }

        [Test]
        public async Task Removing_a_type_narrows_exactly_the_Teams_the_admin_was_shown_and_asks_for_their_data_again()
        {
            await GivenTheUpgradedInstallationHasStarted();
            var version = await GivenTheAdminReadTheVersion(Jira);
            var shown = await GivenTheAdminSawWhoReads(TeamLevel, "Spike");

            var outcome = await WhenAnAdminRemoves(TeamLevel, "Spike", version, shown);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(shown, Is.EqualTo(new[] { new UnitReading(UnitId.ForTeam(TeamNamed(TeamA)), TeamA), new UnitReading(UnitId.ForTeam(TeamNamed(TeamB)), TeamB) }),
                $"WHAT: the Teams shown as reading Spike were [{string.Join(", ", shown)}]. WHY: the admin confirms the removal for exactly the units that stop reading the type. "
                + "HOW: answer every unit of the level that ticks the type, Teams by number, with its name.");
            ThenTheWriteIsDone(outcome);
            ThenTheMappingIs(await MappingOf(Jira), "Team (3 units): Story, Bug | Portfolio (0 units): Epic");
            await ThenTheTeamReads(TeamA, StoryBug, needsItemTypes: false);
            await ThenTheTeamReads(TeamB, [], needsItemTypes: true);
            await ThenTheTeamReads(TeamC, JustStory, needsItemTypes: false);
            ThenTheFetchWasAskedFor(TeamA, TeamB);
        }

        [Test]
        public async Task After_a_removal_a_Team_saving_the_removed_type_is_refused()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenAnAdminRemoved(TeamLevel, "Spike");

            var outcome = await WhenTheTeamIsSavedReading(TeamC, "Story", "Spike");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.ItemTypeNotMapped>().With.Property(nameof(UnitSaveOutcome.ItemTypeNotMapped.Type)).EqualTo("Spike"),
                $"WHAT: saving {TeamC} reading Story and Spike after Spike left the Team level answered {outcome}. WHY: a Team reads only types its connection lists for its level. "
                + "HOW: write the level as the admin's, so it refuses a type it does not list.");
            await ThenTheTeamReads(TeamC, JustStory, needsItemTypes: false);
        }

        [Test]
        public async Task A_Team_that_ticked_the_type_before_the_admin_looked_is_narrowed_too()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenTheTeamWasSavedReading(TeamC, "Story", "Spike");
            var version = await GivenTheAdminReadTheVersion(Jira);
            var shown = await GivenTheAdminSawWhoReads(TeamLevel, "Spike");

            var outcome = await WhenAnAdminRemoves(TeamLevel, "Spike", version, shown);

            using var _ = Assert.EnterMultipleScope();
            ThenTheWriteIsDone(outcome);
            await ThenTheTeamReads(TeamC, JustStory, needsItemTypes: false);
            ThenTheFetchWasAskedFor(TeamA, TeamB, TeamC);
        }

        [Test]
        public async Task A_removal_confirmed_for_fewer_Teams_than_read_the_type_changes_nothing()
        {
            await GivenTheUpgradedInstallationHasStarted();
            var version = await GivenTheAdminReadTheVersion(Jira);
            var shown = await GivenTheAdminSawWhoReads(TeamLevel, "Spike");
            await GivenTheTeamWasSavedReading(TeamC, "Story", "Spike");

            var outcome = await WhenAnAdminRemoves(TeamLevel, "Spike", version, shown);

            using var _ = Assert.EnterMultipleScope();
            ThenTheWriteChangedMeanwhile(outcome);
            ThenTheMappingIs(await MappingOf(Jira), "Team (3 units): Story, Bug, Spike | Portfolio (0 units): Epic");
            await ThenTheTeamReads(TeamA, StoryBugSpike, needsItemTypes: false);
            await ThenTheTeamReads(TeamB, JustSpike, needsItemTypes: false);
            await ThenTheTeamReads(TeamC, ["Story", "Spike"], needsItemTypes: false);
            ThenNoFetchWasAskedFor();
        }

        [Test]
        public async Task A_removal_decided_on_an_outdated_mapping_changes_nothing()
        {
            await GivenTheUpgradedInstallationHasStarted();
            var outdated = await GivenTheAdminReadTheVersion(Jira);
            await GivenAnAdminAdded(TeamLevel, "Task");

            var outcome = await WhenAnAdminRemoves(TeamLevel, "Bug", outdated, await GivenTheAdminSawWhoReads(TeamLevel, "Bug"));

            using var _ = Assert.EnterMultipleScope();
            ThenTheWriteChangedMeanwhile(outcome);
            ThenTheMappingIs(await MappingOf(Jira), "Team (3 units): Story, Bug, Spike, Task | Portfolio (0 units): Epic");
            await ThenTheTeamReads(TeamA, StoryBugSpike, needsItemTypes: false);
            ThenNoFetchWasAskedFor();
        }

        [Test]
        public async Task A_Team_save_that_read_the_list_before_a_removal_committed_is_refused_and_the_Team_keeps_its_types()
        {
            await GivenTheUpgradedInstallationHasStarted();
            var version = await GivenTheAdminReadTheVersion(Jira);
            var shown = await GivenTheAdminSawWhoReads(TeamLevel, "Spike");
            var removal = GivenARemovalCommitsWhileTheNextSaveIsUnderWay(TeamLevel, "Spike", version, shown);

            var outcome = await WhenTheTeamIsSavedReading(TeamC, "Story", "Spike");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(removal.Outcome, Is.InstanceOf<MappingWriteOutcome.Done>(),
                $"WHAT: the removal that overtook the save answered {removal.Outcome?.ToString() ?? "nothing"}. WHY: it was confirmed for the Teams that read Spike when it took the list. HOW: decide the removal on the units found after taking the level row.");
            Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.ChangedMeanwhile>(),
                $"WHAT: the save of {TeamC} reading Spike, which a removal of Spike overtook, answered {outcome}. WHY: saved, {TeamC} would read a type its level no longer lists "
                + "and keep fetching it. HOW: have the save confirm the level row it read unchanged, so a removal committed in between fails it as a conflict.");
            await ThenTheTeamReads(TeamC, JustStory, needsItemTypes: false);
            ThenTheMappingIs(await MappingOf(Jira), "Team (3 units): Story, Bug | Portfolio (0 units): Epic");
        }

        [Test]
        public async Task Two_Teams_saved_at_the_same_moment_on_one_level_are_both_saved()
        {
            await GivenTheUpgradedInstallationHasStarted();
            var other = GivenATeamSaveCommitsWhileTheNextSaveIsUnderWay(TeamB, "Bug", "Spike");

            var outcome = await WhenTheTeamIsSavedReading(TeamA, "Story", "Spike");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(other.Outcome, Is.InstanceOf<UnitSaveOutcome.UnitSaved>(), $"WHAT: the save of {TeamB} answered {other.Outcome?.ToString() ?? "nothing"}. WHY: two Teams saving types do not refuse each other. HOW: confirm the level row without changing it.");
            Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.UnitSaved>(), $"WHAT: the save of {TeamA} answered {outcome}. WHY: two Teams saving types do not refuse each other. HOW: confirm the level row without changing it.");
            await ThenTheTeamReads(TeamA, ["Story", "Spike"], needsItemTypes: false);
            await ThenTheTeamReads(TeamB, ["Bug", "Spike"], needsItemTypes: false);
        }

        [Test]
        public async Task A_Linear_connection_has_no_types_to_map_and_refuses_an_add()
        {
            await GivenTheUpgradedInstallationHasStarted();
            var before = await MappingOf(Linear);

            var outcome = await WhenAnAdminAddsTo(Linear, TeamLevel, "Issue", before.Version);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(before.UsesItemTypes, Is.False,
                "WHAT: the Linear mapping reads usesItemTypes true. WHY: Linear does not use types, and the tab says there is nothing to map. HOW: answer false for a Linear connection.");
            Assert.That(outcome, Is.InstanceOf<MappingWriteOutcome.ConnectorUsesNoItemTypes>(),
                $"WHAT: adding Issue to a Linear connection answered {outcome}. WHY: Linear has nothing to map. HOW: refuse every write on a connector without item types.");
            Assert.That(Describe(await MappingOf(Linear)), Is.EqualTo(Describe(before)),
                "WHAT: the refused add changed the Linear mapping. WHY: a refused write writes nothing. HOW: refuse before writing.");
        }

        [Test]
        public async Task Reading_the_mapping_of_a_connection_that_does_not_exist_is_refused_as_not_found()
        {
            await GivenTheUpgradedInstallationHasStarted();

            MappingRead read;
            using (var scope = harness.NewScope())
            {
                read = await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Read(NoSuchConnection());
            }

            Assert.That(read, Is.InstanceOf<MappingRead.ConnectionNotFound>(),
                $"WHAT: reading the mapping of a connection that does not exist answered {read}. WHY: the tab reloads the connections when one is gone. HOW: answer ConnectionNotFound.");
        }

        /// <summary>Each refused write names its reason and leaves the mapping and every Team as they were.</summary>
        [TestCaseSource(nameof(RefusedWrites))]
        public async Task A_refused_write_changes_nothing(RefusedWrite write)
        {
            await GivenTheUpgradedInstallationHasStarted();
            var version = await GivenTheAdminReadTheVersion(Jira);

            var outcome = await WhenTheAdminWrites(write, version);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.EqualTo(write.Expected),
                $"WHAT: {write.Name} answered {outcome}. WHY: the admin must learn why the write was refused. HOW: answer {write.Expected}.");
            ThenTheMappingIs(await MappingOf(Jira), "Team (3 units): Story, Bug, Spike | Portfolio (0 units): Epic");
            await ThenTheTeamReads(TeamA, StoryBugSpike, needsItemTypes: false);
            ThenNoFetchWasAskedFor();
        }

        private static IEnumerable<TestCaseData> RefusedWrites()
        {
            yield return Refused("adding bug next to Bug", (admin, jira, _, version) => admin.Add(jira, TeamLevel, "bug", version), new MappingWriteOutcome.AlreadyOnLevel("Bug"));
            yield return Refused("adding a blank type", (admin, jira, _, version) => admin.Add(jira, TeamLevel, "   ", version), new MappingWriteOutcome.TypeMissing());
            yield return Refused("adding to a level the structure does not hold", (admin, jira, _, version) => admin.Add(jira, new LevelId(3), "Task", version), new MappingWriteOutcome.LevelNotFound());
            yield return Refused("adding to a connection that does not exist", (admin, _, missing, version) => admin.Add(missing, TeamLevel, "Task", version), new MappingWriteOutcome.ConnectionNotFound());
            yield return Refused("removing a type the level does not list", (admin, jira, _, version) => admin.Remove(jira, TeamLevel, "Task", version, []), new MappingWriteOutcome.NotOnLevel("Task"));
        }

        private static TestCaseData Refused(string name, Func<IConnectionMappingAdministration, int, int, string, Task<MappingWriteOutcome>> write, MappingWriteOutcome expected)
            => new TestCaseData(new RefusedWrite(name, write, expected)).SetName($"A_refused_write_changes_nothing_when_{name.Replace(' ', '_')}");

        private async Task GivenTheUpgradedInstallationHasStarted()
        {
            using (var scope = harness.NewScope())
            {
                await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var jira = AConnection(WorkTrackingSystems.Jira, Jira);
                var linear = AConnection(WorkTrackingSystems.Linear, Linear);
                dbContext.WorkTrackingSystemConnections.AddRange(jira, linear);
                await dbContext.SaveChangesAsync();

                dbContext.Teams.AddRange(ATeam(TeamA, jira.Id, StoryBugSpike), ATeam(TeamB, jira.Id, JustSpike), ATeam(TeamC, jira.Id, JustStory));
                await dbContext.SaveChangesAsync();
            }

            using (var scope = harness.NewScope())
            {
                foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }
        }

        private async Task<string> GivenTheAdminReadTheVersion(string connection) => (await MappingOf(connection)).Version;

        private async Task<IReadOnlyList<UnitReading>> GivenTheAdminSawWhoReads(LevelId level, string type)
        {
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().ReadersOf(ConnectionNamed(Jira), level, type);
            Assert.That(read, Is.InstanceOf<ReadersRead.Found>(),
                $"WHAT: asking who reads {type} on the {level} level of {Jira} answered {read}. WHY: before a removal the admin is shown the units that stop reading the type. HOW: answer the units that tick it.");
            return ((ReadersRead.Found)read).Units;
        }

        private async Task GivenAnAdminAdded(LevelId level, string type)
            => ThenTheWriteIsDone(await WhenAnAdminAdds(level, type, await GivenTheAdminReadTheVersion(Jira)));

        private async Task GivenAnAdminRemoved(LevelId level, string type)
        {
            var version = await GivenTheAdminReadTheVersion(Jira);
            ThenTheWriteIsDone(await WhenAnAdminRemoves(level, type, version, await GivenTheAdminSawWhoReads(level, type)));
        }

        private async Task GivenTheTeamWasSavedReading(string team, params string[] types)
        {
            var outcome = await WhenTheTeamIsSavedReading(team, types);
            Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.UnitSaved>(), $"Setting up the scenario: saving {team} reading [{string.Join(", ", types)}] answered {outcome}.");
        }

        private async Task GivenLevelTwoIsRemoved()
        {
            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().RemoveLevelAbove();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"Setting up the scenario: removing level 2 answered {outcome}.");
        }

        private WriteInBetween<MappingWriteOutcome> GivenARemovalCommitsWhileTheNextSaveIsUnderWay(LevelId level, string type, string version, IReadOnlyList<UnitReading> shown)
        {
            var jira = ConnectionNamed(Jira);
            return another.WillWrite(provider => provider.GetRequiredService<IConnectionMappingAdministration>()
                .Remove(jira, level, type, version, [.. shown.Select(reading => reading.Unit)]));
        }

        private WriteInBetween<UnitSaveOutcome> GivenATeamSaveCommitsWhileTheNextSaveIsUnderWay(string team, params string[] types)
        {
            var id = TeamNamed(team);
            return another.WillWrite(provider => provider.GetRequiredService<IUnitSettings>()
                .SaveTeam(id, saved => saved.WorkItemTypes = [.. types], CancellationToken.None));
        }

        private async Task<ConnectionMappingDetail> WhenTheMappingIsRead(string connection) => await MappingOf(connection);

        private Task<MappingWriteOutcome> WhenAnAdminAdds(LevelId level, string type, string version) => WhenAnAdminAddsTo(Jira, level, type, version);

        private async Task<MappingWriteOutcome> WhenAnAdminAddsTo(string connection, LevelId level, string type, string version)
        {
            var id = ConnectionNamed(connection);
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Add(id, level, type, version);
        }

        private async Task<MappingWriteOutcome> WhenAnAdminRemoves(LevelId level, string type, string version, IReadOnlyList<UnitReading> confirmed)
        {
            var id = ConnectionNamed(Jira);
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Remove(id, level, type, version, [.. confirmed.Select(reading => reading.Unit)]);
        }

        private async Task<MappingWriteOutcome> WhenTheAdminWrites(RefusedWrite write, string version)
        {
            var jira = ConnectionNamed(Jira);
            var missing = NoSuchConnection();
            using var scope = harness.NewScope();
            return await write.Write(scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>(), jira, missing, version);
        }

        private async Task<UnitSaveOutcome> WhenTheTeamIsSavedReading(string team, params string[] types)
        {
            var id = TeamNamed(team);
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IUnitSettings>().SaveTeam(id, saved => saved.WorkItemTypes = [.. types], CancellationToken.None);
        }

        private async Task<UnitSaveOutcome> WhenAPortfolioIsCreated(string name, params string[] types)
        {
            var portfolio = new Portfolio
            {
                Name = name,
                WorkTrackingSystemConnectionId = ConnectionNamed(Jira),
                DataRetrievalValue = $"project = {name.ToUpperInvariant()}",
                WorkItemTypes = [.. types],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreatePortfolio(portfolio, CancellationToken.None);
        }

        private static void ThenTheWriteIsDone(MappingWriteOutcome outcome)
            => Assert.That(outcome, Is.InstanceOf<MappingWriteOutcome.Done>(),
                $"WHAT: the mapping write answered {outcome}. WHY: a System Admin edits a connection's mapping decided on the version they read. HOW: write the level and answer Done.");

        private static void ThenTheWriteChangedMeanwhile(MappingWriteOutcome outcome)
            => Assert.That(outcome, Is.InstanceOf<MappingWriteOutcome.ChangedMeanwhile>(),
                $"WHAT: a removal decided on what has since changed answered {outcome}. WHY: the admin confirmed it for a mapping and readers that no longer hold, "
                + "and must look again before units are narrowed. HOW: take the level row only where its version is the one sent, compare the units found with the confirmed ones, and answer ChangedMeanwhile otherwise.");

        private static void ThenTheMappingIs(ConnectionMappingDetail mapping, string expected)
            => Assert.That(Describe(mapping), Is.EqualTo(expected),
                $"WHAT: the mapping reads {Describe(mapping)}, expected {expected}. WHY: the tab shows per level the types in their order and spelling, which ones sit on both levels "
                + "and how many units could read them. HOW: answer the levels the structure holds, each with its list and unit count, and flag a type both levels list.");

        private async Task ThenTheTeamReads(string team, string[] types, bool needsItemTypes)
        {
            var id = TeamNamed(team);
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IUnitSettings>().ReadTeamSettings(id, CancellationToken.None);
            var stored = ((TeamSettingsView.Found)read).Team;
            using var _ = Assert.EnterMultipleScope();
            Assert.That(stored.WorkItemTypes, Is.EqualTo(types),
                $"WHAT: {team} reads [{string.Join(", ", stored.WorkItemTypes)}], expected [{string.Join(", ", types)}]. WHY: a mapping edit narrows only the units the admin confirmed, "
                + "and an add ticks a type for no unit. HOW: narrow a unit to its level's list only when a confirmed removal drops a type it ticks.");
            Assert.That(stored.NeedsItemTypes, Is.EqualTo(needsItemTypes),
                $"WHAT: {team} needs item types is {stored.NeedsItemTypes}, expected {needsItemTypes}. WHY: a Jira Team left with no type would fetch nothing and must be marked. HOW: mark a unit the removal leaves with none.");
        }

        private void ThenTheFetchWasAskedFor(params string[] teams)
        {
            var expected = new[] { $"{ConnectionNamed(Jira)}: Teams [{string.Join(", ", teams.Select(TeamNamed).Order())}], Portfolios []" };
            Assert.That(fetchShapes.Seen, Is.EqualTo(expected),
                $"WHAT: the changes of what units fetch announced were [{string.Join("; ", fetchShapes.Seen)}], expected [{string.Join("; ", expected)}]. WHY: the narrowed units "
                + "must fetch their data again with their new types, and no other unit. HOW: after the removal commits, publish one ConnectionFetchShapeChanged naming exactly the narrowed units.");
        }

        private void ThenNoFetchWasAskedFor()
            => Assert.That(fetchShapes.Seen, Is.Empty,
                $"WHAT: the edit announced [{string.Join("; ", fetchShapes.Seen)}]. WHY: no unit's types changed, so no unit must fetch again. HOW: publish nothing when no unit was narrowed.");

        private async Task<ConnectionMappingDetail> MappingOf(string connection)
        {
            var id = ConnectionNamed(connection);
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IConnectionMappingAdministration>().Read(id);
            Assert.That(read, Is.InstanceOf<MappingRead.Found>(),
                $"WHAT: reading the mapping of {connection} answered {read}. WHY: the Connection mapping tab shows every connection's mapping. HOW: answer the stored mapping, or the create defaults when none is stored yet.");
            return ((MappingRead.Found)read).Mapping;
        }

        private static string Describe(ConnectionMappingDetail mapping)
            => string.Join(" | ", mapping.Levels.Select(level =>
                $"{level.Level} ({level.UnitCount} units): {string.Join(", ", level.Types.Select(type => type.OnBothLevels ? $"{type.Name} (on both levels)" : type.Name))}"));

        private int ConnectionNamed(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(connection => connection.Name == name).Id;
        }

        private int NoSuchConnection()
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Max(connection => connection.Id) + 100;
        }

        private int TeamNamed(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Teams.Single(team => team.Name == name).Id;
        }

        private static WorkTrackingSystemConnection AConnection(WorkTrackingSystems system, string name)
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(system);
            connection.Name = name;
            return connection;
        }

        private static Team ATeam(string name, int connectionId, string[] types) => new()
        {
            Name = name,
            WorkTrackingSystemConnectionId = connectionId,
            DataRetrievalValue = $"project = {name.Replace(' ', '_').ToUpperInvariant()}",
            WorkItemTypes = [.. types],
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
            ThroughputHistory = 30,
        };

        public sealed record RefusedWrite(string Name, Func<IConnectionMappingAdministration, int, int, string, Task<MappingWriteOutcome>> Write, MappingWriteOutcome Expected)
        {
            public override string ToString() => Name;
        }
    }

    /// <summary>What the edits announced about the units whose fetch changed, one line per announcement.</summary>
    internal sealed class FetchShapeChangesSeen : IDomainEventHandler<ConnectionFetchShapeChanged>
    {
        private readonly List<string> seen = [];

        private readonly Lock guard = new();

        public IReadOnlyList<string> Seen
        {
            get
            {
                lock (guard)
                {
                    return [.. seen];
                }
            }
        }

        public Task HandleAsync(ConnectionFetchShapeChanged domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);
            lock (guard)
            {
                seen.Add($"{domainEvent.ConnectionId}: Teams [{string.Join(", ", domainEvent.TeamIds.Order())}], Portfolios [{string.Join(", ", domainEvent.PortfolioIds.Order())}]");
            }

            return Task.CompletedTask;
        }
    }

    /// <summary>The answer of a write another person makes while a unit save is under way, once it has run.</summary>
    internal sealed class WriteInBetween<TOutcome>
    {
        public TOutcome? Outcome { get; set; }
    }

    /// <summary>One write that runs, in a scope of its own, while the next unit save is under way.</summary>
    internal sealed class AnotherWriteInBetween
    {
        private Func<IServiceProvider, Task>? next;

        public WriteInBetween<TOutcome> WillWrite<TOutcome>(Func<IServiceProvider, Task<TOutcome>> write)
        {
            var written = new WriteInBetween<TOutcome>();
            next = async provider => written.Outcome = await write(provider);
            return written;
        }

        public async Task TakeATurn(IServiceScopeFactory scopes)
        {
            var write = Interlocked.Exchange(ref next, null);
            if (write is null)
            {
                return;
            }

            using var scope = scopes.CreateScope();
            await write(scope.ServiceProvider);
        }
    }

    /// <summary>
    /// The unit save's item types as the product resolves them, after which another person's write commits before the
    /// save reaches its own commit: the save has read the level's list and must now find out whether it still holds.
    /// </summary>
    internal sealed class UnitItemTypesThatAnotherWriteOvertakes(IUnitItemTypes real, IServiceScopeFactory scopes, AnotherWriteInBetween another) : IUnitItemTypes
    {
        public async Task<UnitSaveOutcome.ItemTypeNotMapped?> NarrowToItsLevel(Unit unit, CancellationToken cancellationToken)
        {
            var refused = await real.NarrowToItsLevel(unit, cancellationToken);
            await another.TakeATurn(scopes);
            return refused;
        }

        public Task<UnitSaveOutcome.ItemTypeNotMapped?> Validate(Unit unit, CancellationToken cancellationToken)
            => real.Validate(unit, cancellationToken);
    }
}
