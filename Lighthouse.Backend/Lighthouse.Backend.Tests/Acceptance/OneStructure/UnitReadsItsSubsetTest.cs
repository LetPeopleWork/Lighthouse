using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Csv;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Application.Policies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.Platform.DemoData;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.Tests.Architecture;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// After the upgrade a unit reads its own share of the item types its connection lists for its level: the same
    /// types it read before, ignoring case, now in the spelling of the connection's list. A save or a create that names
    /// a type the connection does not list for the unit's level is refused and saves nothing. A Jira, Azure DevOps or
    /// CSV unit that reads no types is marked as needing item types, is not refreshed and keeps its data. The
    /// scenarios ask Organisation set-up directly on an installation shaped like real upgrades, with no web host; the
    /// trackers answer from the records the upgrade fixture holds.
    /// </summary>
    [TestFixture]
    public class UnitReadsItsSubsetTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private const string AddedJira = "letpeoplework-2.atlassian.net";

        private const string AddedLinear = "linear.app/letpeoplework-2";

        private const string TeamLevelWord = "Squad";

        private const int Payments = 1;

        private const int Platform = 2;

        private const int Search = 6;

        private const int Growth = 7;

        private static readonly DateOnly Today = new(2026, 11, 28);

        private static readonly string[] ItemsGrowthHolds = ["GRO-1", "GRO-2"];

        private ServicePortHarness harness = null!;

        private QueueThatRunsAtOnce queue = null!;

        private UnitEventsSeen seen = null!;

        private List<int> teamRefreshesAskedFor = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            queue = new QueueThatRunsAtOnce();
            seen = new UnitEventsSeen();
            teamRefreshesAskedFor = [];
            harness = new ServicePortHarness(RegisterUnitSettingsAndTheRefreshAsTheProductBuildsThem);
            queue.RunIn(harness.NewScope);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task Every_unit_reads_the_types_it_read_before_in_the_spelling_of_its_connections_list()
        {
            await GivenAnUpgradedInstallationWithARespelledJiraTeamAndAJiraTeamWithNoTypes();

            var units = WhenEveryUnitsTypesAreRead();

            ThenTheUnitsReadExactly(units,
                Reads.Team(Payments, ["User Story", "Bug", "Epic"]),
                Reads.Team(Platform, ["User Story", "bug"]),
                Reads.Team(3, []),
                Reads.Team(4, ["Incident", "Problem"]),
                Reads.Team(5, ["User Story", "Bug"]),
                Reads.Team(Search, ["User Story", "Bug"]),
                Reads.MarkedTeam(Growth),
                Reads.Portfolio(1, ["Epic", "Change"]),
                Reads.Portfolio(2, ["Epic"]));
        }

        [Test]
        public async Task Only_the_Team_whose_spelling_changed_fetches_differently_after_the_upgrade()
        {
            var before = await GivenEveryUnitsFetchBeforeTheUpgradeOfTheInstallationWithARespelledJiraTeam();

            var after = await WhenTheInstallationIsUpgradedAndEveryUnitsFetchIsReadAgain();

            ThenOnlyTheseUnitsFetchDifferently(before, after, $"Team {Search}");
        }

        [Test]
        public async Task Saving_a_Team_with_a_type_its_connection_does_not_list_is_refused_and_saves_nothing()
        {
            await GivenAnUpgradedInstallationWithARespelledJiraTeamAndAJiraTeamWithNoTypes();
            var before = WhenEveryUnitsTypesAreRead();

            var outcome = await WhenTeamPaymentsIsSavedRenamedAndReading("Payments and Billing", "User Story", "Spike");

            ThenTheWriteWasRefusedBecauseTheTypeIsNotListed(outcome, "Spike", TeamLevelWord, Jira);
            ThenTheTeamIsStillNamed(Payments, "Payments");
            ThenTheUnitsReadExactly(WhenEveryUnitsTypesAreRead(), [.. before]);
        }

        [Test]
        public async Task Saving_a_Team_with_a_type_in_another_case_stores_it_as_its_connection_spells_it()
        {
            await GivenAnUpgradedInstallationWithARespelledJiraTeamAndAJiraTeamWithNoTypes();

            var outcome = await WhenTeamPaymentsIsSavedRenamedAndReading("Payments", "bug", "User Story");

            ThenTheUnitWasSaved(outcome, UnitId.ForTeam(Payments));
            ThenTheUnitsReadExactly(WhenEveryUnitsTypesAreRead().Where(unit => unit.Unit == $"Team {Payments}").ToList(),
                Reads.Team(Payments, ["User Story", "Bug"]));
        }

        [Test]
        public async Task Creating_a_Team_with_a_type_its_connection_does_not_list_is_refused_announces_nothing_and_adds_no_Team()
        {
            await GivenAnUpgradedInstallationWithARespelledJiraTeamAndAJiraTeamWithNoTypes();

            var outcome = await WhenATeamIsCreatedReading("Checkout Squad", Jira, "User Story", "Spike");

            ThenTheWriteWasRefusedBecauseTheTypeIsNotListed(outcome, "Spike", TeamLevelWord, Jira);
            ThenNothingWasAnnounced();
            ThenTheTeamsAreNumbered(1, 2, 3, 4, 5, Search, Growth);
        }

        [Test]
        public async Task Asking_to_refresh_a_Jira_Team_with_no_types_is_refused_and_its_items_stay()
        {
            await GivenAnUpgradedInstallationWithARespelledJiraTeamAndAJiraTeamWithNoTypes();

            var answer = await WhenARefreshIsRequestedFor(UnitId.ForTeam(Growth));

            ThenTheRefreshAnswerIs(answer, new RefreshRequest.UnitNeedsItemTypes(UnitId.ForTeam(Growth)));
            ThenNoTeamRefreshWasStarted();
            ThenTeamGrowthStillHoldsItsItems();
        }

        [Test]
        public async Task Asking_to_refresh_Team_Payments_starts_its_refresh()
        {
            await GivenAnUpgradedInstallationWithARespelledJiraTeamAndAJiraTeamWithNoTypes();

            var answer = await WhenARefreshIsRequestedFor(UnitId.ForTeam(Payments));

            ThenTheRefreshAnswerIs(answer, new RefreshRequest.RefreshQueued(UnitId.ForTeam(Payments)));
            ThenOnlyTheseTeamsWereRefreshed(Payments);
        }

        [Test]
        public async Task A_scheduled_refresh_reaching_a_Jira_Team_with_no_types_leaves_its_items()
        {
            await GivenAnUpgradedInstallationWithARespelledJiraTeamAndAJiraTeamWithNoTypes();

            await WhenTheScheduledRefreshReachesTeam(Growth);

            ThenTeamGrowthStillHoldsItsItems();
        }

        [Test]
        public async Task A_Jira_connection_added_after_the_upgrade_gets_todays_defaults_and_takes_a_Team_reading_User_Story()
        {
            await GivenAnUpgradedInstallationWithARespelledJiraTeamAndAJiraTeamWithNoTypes();
            GivenAConnectionIsAddedAfterTheUpgrade(WorkTrackingSystems.Jira, AddedJira);

            var outcome = await WhenATeamIsCreatedReading("Onboarding", AddedJira, "User Story");

            ThenTheUnitWasSaved(outcome, UnitId.ForTeam(8));
            await ThenTheConnectionLists(AddedJira, team: ["User Story", "Bug"], portfolio: ["Epic"]);
        }

        [Test]
        public async Task A_Team_reading_Story_on_a_Jira_connection_added_after_the_upgrade_is_refused()
        {
            await GivenAnUpgradedInstallationWithARespelledJiraTeamAndAJiraTeamWithNoTypes();
            GivenAConnectionIsAddedAfterTheUpgrade(WorkTrackingSystems.Jira, AddedJira);

            var outcome = await WhenATeamIsCreatedReading("Onboarding", AddedJira, "Story");

            ThenTheWriteWasRefusedBecauseTheTypeIsNotListed(outcome, "Story", TeamLevelWord, AddedJira);
            ThenTheTeamsAreNumbered(1, 2, 3, 4, 5, Search, Growth);
            await ThenTheConnectionLists(AddedJira, team: ["User Story", "Bug"], portfolio: ["Epic"]);
        }

        [Test]
        public async Task A_Linear_connection_added_after_the_upgrade_takes_a_Team_with_no_types_that_is_not_marked()
        {
            await GivenAnUpgradedInstallationWithARespelledJiraTeamAndAJiraTeamWithNoTypes();
            GivenAConnectionIsAddedAfterTheUpgrade(WorkTrackingSystems.Linear, AddedLinear);

            var outcome = await WhenATeamIsCreatedReading("Design", AddedLinear);

            ThenTheUnitWasSaved(outcome, UnitId.ForTeam(8));
            ThenTheUnitsReadExactly(WhenEveryUnitsTypesAreRead().Where(unit => unit.Unit == "Team 8").ToList(), Reads.Team(8, []));
            await ThenTheConnectionLists(AddedLinear, team: [], portfolio: []);
        }

        [Test]
        public async Task Demo_data_loaded_after_the_upgrade_keeps_every_units_types()
        {
            await GivenAFreshInstallationThatHasStarted();

            var (asLoaded, read) = await WhenTheDemoDataIsLoaded();

            ThenEveryDemoUnitReadsTheTypesItWasLoadedWith(asLoaded, read);
        }

        [Test]
        public async Task A_Team_the_previous_release_edited_is_read_again_within_its_connections_list_on_the_next_start()
        {
            await GivenAnUpgradedInstallationWithARespelledJiraTeamAndAJiraTeamWithNoTypes();
            var mappingsBefore = await TheMappings();
            GivenThePreviousReleaseSetTheTypesOfTeamPlatformTo("bug", "Task");

            await WhenTheApplicationStartsAgain();

            ThenTheUnitsReadExactly(WhenEveryUnitsTypesAreRead().Where(unit => unit.Unit is "Team 1" or "Team 2").ToList(),
                Reads.Team(Payments, ["User Story", "Bug", "Epic"]),
                Reads.Team(Platform, ["bug"]));
            ThenTheMappingsAreUnchanged(mappingsBefore, await TheMappings());
        }

        /// <summary>
        /// L3: a unit's effective types are what it asks for, kept in the order and spelling of its connection's list
        /// for its level, ignoring case; a type that level does not list, even one listed on the other level, refuses
        /// the whole request and names that type.
        /// </summary>
        [Test]
        public void A_requested_list_resolves_to_its_share_of_the_level_list_or_names_the_first_type_the_level_does_not_list()
        {
            var seed = TestContext.CurrentContext.Random.Next();
            var random = new Random(seed);
            var cases = TheResolveCasesEveryRunIncludes().Concat(Enumerable.Range(0, 300).Select(_ => AnyResolveCase(random)));

            foreach (var resolveCase in cases)
            {
                var answered = resolveCase.Mapping().Resolve(resolveCase.Level, resolveCase.Requested);
                var expected = resolveCase.ExpectedByReference();

                Assert.That(Describe(answered), Is.EqualTo(Describe(expected)),
                    $"With seed {seed}, {resolveCase} resolved to {Describe(answered)}, expected {Describe(expected)}. A unit reads only types its connection lists for its own level, in the list's spelling and order, ignoring case; a type that level does not list, even one on the other level, refuses the request and is named. Run again with this seed to see the same case.");
            }
        }

        // --- Given ---

        private async Task GivenAnUpgradedInstallationWithARespelledJiraTeamAndAJiraTeamWithNoTypes()
        {
            WriteTheInstallationWithARespelledJiraTeamAndAJiraTeamWithNoTypes();
            await WhenTheApplicationStartsAgain();
            seen.Forget();
        }

        private async Task<IReadOnlyDictionary<string, string>> GivenEveryUnitsFetchBeforeTheUpgradeOfTheInstallationWithARespelledJiraTeam()
        {
            WriteTheInstallationWithARespelledJiraTeamAndAJiraTeamWithNoTypes();
            return await Task.FromResult<IReadOnlyDictionary<string, string>>(EveryUnitsFetch());
        }

        private async Task GivenAFreshInstallationThatHasStarted()
        {
            using (var scope = harness.NewScope())
            {
                await scope.ServiceProvider.GetRequiredService<Lighthouse.Backend.Services.Implementation.Seeding.TerminologySeeder>().Seed();
            }

            await WhenTheApplicationStartsAgain();
        }

        private void WriteTheInstallationWithARespelledJiraTeamAndAJiraTeamWithNoTypes()
        {
            using var scope = harness.NewScope();
            UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);

            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var jira = dbContext.WorkTrackingSystemConnections.Single(connection => connection.Name == Jira);
            var search = AJiraTeam("Search", jira.Id, ["user story", "bug"]);
            var growth = AJiraTeam("Growth", jira.Id, []);
            dbContext.Teams.AddRange(search, growth);
            dbContext.SaveChanges();

            dbContext.WorkItems.AddRange(
                new WorkItem(AnItemGrowthHolds("GRO-1", "In Progress"), growth),
                new WorkItem(AnItemGrowthHolds("GRO-2", "Done"), growth));
            dbContext.SaveChanges();
        }

        private void GivenAConnectionIsAddedAfterTheUpgrade(WorkTrackingSystems tracker, string name)
        {
            using var scope = harness.NewScope();
            var connection = new WorkTrackingSystemFactory(Microsoft.Extensions.Logging.Abstractions.NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(tracker);
            connection.Name = name;
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            dbContext.WorkTrackingSystemConnections.Add(connection);
            dbContext.SaveChanges();
        }

        private void GivenThePreviousReleaseSetTheTypesOfTeamPlatformTo(params string[] types)
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            dbContext.Teams.Single(team => team.Id == Platform).WorkItemTypes = [.. types];
            dbContext.SaveChanges();
        }

        // --- When ---

        private async Task WhenTheApplicationStartsAgain()
        {
            using var scope = harness.NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private async Task<IReadOnlyDictionary<string, string>> WhenTheInstallationIsUpgradedAndEveryUnitsFetchIsReadAgain()
        {
            await WhenTheApplicationStartsAgain();
            return EveryUnitsFetch();
        }

        private List<UnitReads> WhenEveryUnitsTypesAreRead()
        {
            using var scope = harness.NewScope();
            var teams = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetAll().OrderBy(team => team.Id).Select(team => Reads.Of($"Team {team.Id}", team)).ToList();
            var portfolios = scope.ServiceProvider.GetRequiredService<IPortfolioRepository>().GetAll().OrderBy(portfolio => portfolio.Id).Select(portfolio => Reads.Of($"Portfolio {portfolio.Id}", portfolio)).ToList();
            return [.. teams, .. portfolios];
        }

        private async Task<UnitSaveOutcome> WhenTeamPaymentsIsSavedRenamedAndReading(string name, params string[] types)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IUnitSettings>().SaveTeam(Payments, team =>
            {
                team.Name = name;
                team.WorkItemTypes = [.. types];
            }, CancellationToken.None);
        }

        private async Task<UnitSaveOutcome> WhenATeamIsCreatedReading(string name, string connection, params string[] types)
        {
            using var scope = harness.NewScope();
            var connectionId = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(each => each.Name == connection).Id;
            var team = AJiraTeam(name, connectionId, [.. types]);
            return await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreateTeam(team, CancellationToken.None);
        }

        private async Task<RefreshRequest> WhenARefreshIsRequestedFor(UnitId unit)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IUnitSettings>().RequestRefresh(unit, CancellationToken.None);
        }

        private async Task WhenTheScheduledRefreshReachesTeam(int teamId)
        {
            using var scope = harness.NewScope();
            var team = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(teamId)!;
            await scope.ServiceProvider.GetRequiredService<ITeamDataService>().UpdateTeamData(team);
        }

        private async Task<(IReadOnlyList<UnitReads> AsLoaded, IReadOnlyList<UnitReads> Read)> WhenTheDemoDataIsLoaded()
        {
            using (var scope = harness.NewScope())
            {
                var demoData = scope.ServiceProvider.GetRequiredService<IDemoDataService>();
                await demoData.LoadScenarios([.. demoData.GetAllScenarios()]);
            }

            var read = WhenEveryUnitsTypesAreRead();
            var asLoaded = read.Select(unit => unit with { Subset = unit.Effective, AsWritten = unit.Effective, NeedsItemTypes = false }).ToList();
            return (asLoaded, read);
        }

        // --- Then ---

        private static void ThenTheUnitsReadExactly(IReadOnlyList<UnitReads> read, params UnitReads[] expected)
            => Assert.That(read.Select(unit => unit.ToString()), Is.EqualTo(expected.Select(unit => unit.ToString())),
                $"The units read{Environment.NewLine}  {string.Join($"{Environment.NewLine}  ", read)}{Environment.NewLine}expected{Environment.NewLine}  {string.Join($"{Environment.NewLine}  ", expected)}{Environment.NewLine}A unit reads the types it read before the upgrade, ignoring case, in the spelling of its connection's list for its level; the list the previous release reads holds the same types, and a Jira, Azure DevOps or CSV unit with no types is marked as needing them.");

        private static void ThenOnlyTheseUnitsFetchDifferently(IReadOnlyDictionary<string, string> before, IReadOnlyDictionary<string, string> after, params string[] changed)
        {
            var differing = before.Keys.Where(unit => !after.TryGetValue(unit, out var fetch) || fetch != before[unit]).Order(StringComparer.Ordinal).ToList();
            Assert.That(differing, Is.EqualTo(changed),
                $"After the upgrade the units [{string.Join(", ", differing)}] fetch differently, expected only [{string.Join(", ", changed)}]. A unit whose types keep their spelling fetches exactly as before; a unit whose types are now spelled as its connection lists them fetches once again.");
        }

        private static void ThenTheWriteWasRefusedBecauseTheTypeIsNotListed(UnitSaveOutcome outcome, string type, string level, string connection)
            => Assert.That(outcome, Is.EqualTo(new UnitSaveOutcome.ItemTypeNotMapped(type, level, connection)),
                $"The write answered {outcome}, expected a refusal naming {type}, the {level} level and {connection}. A unit may only read types its connection lists for its level, for everyone, and the refusal says which type, which level and which connection.");

        private static void ThenTheUnitWasSaved(UnitSaveOutcome outcome, UnitId unit)
            => Assert.That(outcome, Is.EqualTo(new UnitSaveOutcome.UnitSaved(unit)),
                $"The write answered {outcome}, expected {unit} saved. A unit reading only types its connection lists for its level is saved, as today.");

        private void ThenTheTeamIsStillNamed(int teamId, string name)
        {
            using var scope = harness.NewScope();
            var stored = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(teamId)!.Name;
            Assert.That(stored, Is.EqualTo(name),
                $"After a refused save Team {teamId} is named {stored}, expected {name}. A refused save saves nothing of what it asked for.");
        }

        private void ThenNothingWasAnnounced()
            => Assert.That(seen.Announcements, Is.Empty,
                $"A refused create announced [{string.Join("; ", seen.Announcements)}]. Nothing was created, so nothing may react to it.");

        private void ThenTheTeamsAreNumbered(params int[] numbers)
        {
            using var scope = harness.NewScope();
            var stored = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetAll().Select(team => team.Id).Order().ToList();
            Assert.That(stored, Is.EqualTo(numbers),
                $"The Teams are [{string.Join(", ", stored)}], expected [{string.Join(", ", numbers)}]. A refused create adds no Team.");
        }

        private static void ThenTheRefreshAnswerIs(RefreshRequest answer, RefreshRequest expected)
            => Assert.That(answer, Is.EqualTo(expected),
                $"Asking for a refresh answered {answer}, expected {expected}. A unit marked as needing item types is not refreshed until one is ticked; any other unit's refresh starts.");

        private void ThenNoTeamRefreshWasStarted()
            => Assert.That(teamRefreshesAskedFor, Is.Empty,
                $"The Teams [{string.Join(", ", teamRefreshesAskedFor)}] were refreshed. A refused refresh starts none.");

        private void ThenOnlyTheseTeamsWereRefreshed(params int[] teams)
            => Assert.That(teamRefreshesAskedFor, Is.EqualTo(teams),
                $"The Teams [{string.Join(", ", teamRefreshesAskedFor)}] were refreshed, expected [{string.Join(", ", teams)}]. Asking to refresh a unit that reads types starts its refresh once, as today.");

        private void ThenTeamGrowthStillHoldsItsItems()
        {
            using var scope = harness.NewScope();
            var held = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkItems.AsNoTracking()
                .Where(item => item.TeamId == Growth).Select(item => item.ReferenceId).OrderBy(id => id).ToList();
            Assert.That(held, Is.EqualTo(ItemsGrowthHolds),
                $"Team {Growth}, a Jira Team with no types, holds [{string.Join(", ", held)}], expected GRO-1 and GRO-2. A unit marked as needing item types is not refreshed and keeps the data it had.");
        }

        private async Task ThenTheConnectionLists(string connection, string[] team, string[] portfolio)
        {
            int connectionId;
            using (var scope = harness.NewScope())
            {
                connectionId = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(each => each.Name == connection).Id;
            }

            var mapping = (await TheMappings()).SingleOrDefault(each => each.ConnectionId == connectionId);
            var listed = mapping is null
                ? "no list"
                : $"Team [{string.Join(", ", mapping.TypesByLevel.GetValueOrDefault(LevelId.Team.Key, []))}], Portfolio [{string.Join(", ", mapping.TypesByLevel.GetValueOrDefault(LevelId.Portfolio.Key, []))}]";
            var expected = $"Team [{string.Join(", ", team)}], Portfolio [{string.Join(", ", portfolio)}]";
            Assert.That(listed, Is.EqualTo(expected),
                $"{connection}, added after the upgrade, lists {listed}, expected {expected}. A connection without a list gets today's defaults for a new unit the first time a unit needs one, never the types of the unit being saved.");
        }

        private static void ThenTheMappingsAreUnchanged(IReadOnlyList<ConnectionMappingView> before, IReadOnlyList<ConnectionMappingView> after)
            => Assert.That(DescribeMappings(after), Is.EqualTo(DescribeMappings(before)),
                "A start that reads a unit's types again never adds a type to its connection's list: a type the previous release added that the list does not hold is dropped from the unit.");

        private static void ThenEveryDemoUnitReadsTheTypesItWasLoadedWith(IReadOnlyList<UnitReads> asLoaded, IReadOnlyList<UnitReads> read)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.Count(unit => unit.Effective.Count > 0), Is.GreaterThan(0), "The demo data loaded no unit that reads types, so nothing shows that its units keep their types.");
                ThenTheUnitsReadExactly(read, [.. asLoaded]);
            }
        }

        // --- Reading ---

        private Dictionary<string, string> EveryUnitsFetch()
        {
            using var scope = harness.NewScope();
            var teams = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetAll().Select(team => ($"Team {team.Id}", FetchFingerprint.For(team)));
            var portfolios = scope.ServiceProvider.GetRequiredService<IPortfolioRepository>().GetAll().Select(portfolio => ($"Portfolio {portfolio.Id}", FetchFingerprint.For(portfolio)));
            return teams.Concat(portfolios).ToDictionary(unit => unit.Item1, unit => unit.Item2);
        }

        private async Task<IReadOnlyList<ConnectionMappingView>> TheMappings()
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Mappings(CancellationToken.None);
        }

        private static string DescribeMappings(IReadOnlyList<ConnectionMappingView> mappings)
            => string.Join("; ", mappings.OrderBy(mapping => mapping.ConnectionId).Select(mapping =>
                $"{mapping.ConnectionId}: {string.Join(" | ", mapping.TypesByLevel.OrderBy(level => level.Key, StringComparer.Ordinal).Select(level => $"{level.Key} [{string.Join(", ", level.Value)}]"))}"));

        private static Team AJiraTeam(string name, int connectionId, List<string> types) => new()
        {
            Name = name,
            WorkTrackingSystemConnectionId = connectionId,
            DataRetrievalValue = TrackerRecords.PaymentsQuery,
            WorkItemTypes = types,
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
            ThroughputHistory = 30,
        };

        private static WorkItemBase AnItemGrowthHolds(string id, string state) => new()
        {
            ReferenceId = id,
            Name = $"Item {id}",
            Type = "Task",
            State = state,
            StateCategory = state == "Done" ? StateCategories.Done : StateCategories.Doing,
            StartedDate = Today.AddDays(-5).ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc),
            ClosedDate = state == "Done" ? Today.AddDays(-1).ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc) : null,
            CreatedDate = Today.AddDays(-20).ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc),
            Url = string.Empty,
            Order = id,
        };

        // --- Resolving a requested list ---

        private static readonly string[] TypePool = ["User Story", "Bug", "Epic", "Task", "Change", "Spike"];

        private static IEnumerable<ResolveCase> TheResolveCasesEveryRunIncludes() =>
        [
            new ResolveCase(["User Story", "Bug"], ["Epic"], LevelId.Team, ["BUG"]),
            new ResolveCase(["User Story", "Bug"], ["Epic"], LevelId.Team, ["User Story", "Epic"]),
            new ResolveCase(["User Story", "Bug"], ["Epic"], LevelId.Portfolio, []),
            new ResolveCase([], [], LevelId.Team, []),
        ];

        private static ResolveCase AnyResolveCase(Random random)
        {
            var team = AnyList(random, 6);
            var portfolio = AnyList(random, 6);
            var level = random.Next(2) == 0 ? LevelId.Team : LevelId.Portfolio;
            return new ResolveCase(team, portfolio, level, AnyList(random, 6));
        }

        private static string[] AnyList(Random random, int most)
            => [.. Enumerable.Range(0, random.Next(most + 1)).Select(_ => AnyCase(random, TypePool[random.Next(TypePool.Length)])).Distinct(StringComparer.OrdinalIgnoreCase)];

        private static string AnyCase(Random random, string type) => random.Next(3) switch
        {
            0 => type.ToLowerInvariant(),
            1 => type.ToUpperInvariant(),
            _ => type,
        };

        private static string Describe(ResolveOutcome outcome) => outcome switch
        {
            ResolveOutcome.MappedSubset subset => $"reads [{string.Join(", ", subset.Types)}]",
            ResolveOutcome.TypeNotMapped refused => $"refused naming {refused.Type} on {refused.Level.Key} of connection {refused.ConnectionId}",
            _ => $"{outcome}",
        };

        private sealed record ResolveCase(string[] Team, string[] Portfolio, LevelId Level, string[] Requested)
        {
            private const int ConnectionId = 4;

            public ConnectionMapping Mapping() => ConnectionMapping.From(ConnectionId, new Dictionary<LevelId, IReadOnlyList<string>>
            {
                [LevelId.Team] = Team,
                [LevelId.Portfolio] = Portfolio,
            });

            public ResolveOutcome ExpectedByReference()
            {
                var listed = Level == LevelId.Team ? Team : Portfolio;
                var notListed = Requested.FirstOrDefault(type => !listed.Contains(type, StringComparer.OrdinalIgnoreCase));
                return notListed is not null
                    ? new ResolveOutcome.TypeNotMapped(notListed, Level, ConnectionId)
                    : new ResolveOutcome.MappedSubset([.. listed.Where(type => Requested.Contains(type, StringComparer.OrdinalIgnoreCase))]);
            }

            public override string ToString()
                => $"[{string.Join(", ", Requested)}] on the {Level.Key} level of a connection listing Team [{string.Join(", ", Team)}] and Portfolio [{string.Join(", ", Portfolio)}]";
        }

        /// <summary>What one unit reads: the types it reads now, the list the previous release reads, and whether it needs item types.</summary>
        private sealed record UnitReads(string Unit, IReadOnlyList<string> Subset, IReadOnlyList<string> Effective, IReadOnlyList<string> AsWritten, bool NeedsItemTypes)
        {
            public override string ToString()
                => $"{Unit}: reads [{string.Join(", ", Subset)}], previous release reads [{string.Join(", ", Effective)}], written [{string.Join(", ", AsWritten)}]{(NeedsItemTypes ? ", needs item types" : string.Empty)}";
        }

        private static class Reads
        {
            public static UnitReads Team(int number, string[] types) => new($"Team {number}", types, types, types, false);

            public static UnitReads MarkedTeam(int number) => new($"Team {number}", [], [], [], true);

            public static UnitReads Portfolio(int number, string[] types) => new($"Portfolio {number}", types, types, types, false);

            public static UnitReads Of(string unit, WorkTrackingSystemOptionsOwner owner)
                => new(unit, [.. owner.ItemTypeSubset], [.. owner.WorkItemTypes], [.. owner.WorkItemTypesAsWritten], owner.NeedsItemTypes);
        }

        // --- Composition ---

        private void RegisterUnitSettingsAndTheRefreshAsTheProductBuildsThem(IServiceCollection services)
        {
            UnitServicesAsTheProductBuildsThem.Register(services, [], queue, seen, new ForecastsAskedFor());

            var refreshSettings = new Mock<IAppSettingService>();
            refreshSettings.Setup(service => service.GetTeamDataRefreshSettings()).Returns(new RefreshSettings { Interval = 60, RefreshAfter = 180, StartDelay = 10 });
            refreshSettings.Setup(service => service.GetFeatureRefreshSettings()).Returns(new RefreshSettings { Interval = 60, RefreshAfter = 180, StartDelay = 15 });
            services.AddScoped(_ => refreshSettings.Object);

            var teamUpdater = new Mock<ITeamUpdater>();
            teamUpdater.Setup(updater => updater.TriggerUpdate(It.IsAny<int>())).Callback<int>(teamRefreshesAskedFor.Add);
            services.AddSingleton(teamUpdater.Object);

            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(new DateTimeOffset(Today.ToDateTime(new TimeOnly(9, 0)), TimeSpan.Zero)));
            services.AddScoped(_ => PortDoubles.PremiumLicence());
            services.AddSingleton<Cache<string, object>>();
            services.AddSingleton<UpdateCancellationContext>();

            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IWorkItemRepository, WorkItemRepository>();
            services.AddScoped<IWorkItemStateTransitionRepository, WorkItemStateTransitionRepository>();
            services.AddScoped<IFeatureStateTransitionRepository, FeatureStateTransitionRepository>();
            services.AddScoped<IWorkItemBlockedTransitionRepository, WorkItemBlockedTransitionRepository>();
            services.AddScoped<IFeatureBlockedTransitionRepository, FeatureBlockedTransitionRepository>();
            services.AddScoped<IRepository<OptionalFeature>, OptionalFeatureRepository>();
            services.AddScoped<IRepository<BlackoutPeriod>, BlackoutPeriodRepository>();
            services.AddScoped<IRepository<RecurringBlackoutRule>, RecurringBlackoutRuleRepository>();
            services.AddScoped<IDeliveryRepository, DeliveryRepository>();
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped<ISizingLogRepository, SizingLogRepository>();

            services.AddScoped<IWorkTrackingSystemFactory, WorkTrackingSystemFactory>();
            services.AddScoped<IDemoDataFactory, DemoDataFactory>();
            services.AddScoped<IDemoDataService, DemoDataService>();

            services.AddSingleton(_ => UpgradeFixture.Trackers(Today));
            services.AddScoped<CsvWorkTrackingConnector>();
            services.AddScoped<IWorkTrackingConnectorFactory, TrackersAsTheFixtureHoldsThem>();

            services.AddScoped<IRuleEvaluator<WorkItem>, RuleEvaluator<WorkItem>>();
            services.AddScoped<IRuleFieldProvider<WorkItem>, WorkItemFieldProvider>();
            services.AddScoped<IBlockedItemService, BlockedItemService>();
            services.AddScoped<IDependencyReconciler, DependencyReconciler>();
            services.AddScoped<IDependencyHonourPolicy, DependencyHonourPolicy>();
            services.AddScoped<IDependencyDecision, DependencyDecision>();
            services.AddScoped<IDependencyRefreshReporter, DependencyRefreshReporter>();
            services.AddScoped<IWhatTheForecastWaitsFor, WhatTheForecastWaitsFor>();

            services.AddScoped<ForecastFilterRuleService>();
            services.AddScoped<IForecastFilterRuleService>(provider => provider.GetRequiredService<ForecastFilterRuleService>());
            services.AddScoped<IThroughputFilter>(provider => provider.GetRequiredService<ForecastFilterRuleService>());
            services.AddScoped<ForecastingAnswersToFlowMetrics>();
            services.AddScoped<IForecastDataSufficiency>(provider => provider.GetRequiredService<ForecastingAnswersToFlowMetrics>());
            services.AddScoped<IHowManyForecaster>(provider => provider.GetRequiredService<ForecastingAnswersToFlowMetrics>());
            services.AddScoped<ITeamMetricsService, TeamMetricsService>();
            services.AddScoped<IPortfolioMetricsService, PortfolioMetricsService>();

            services.AddScoped<IWorkItemService, WorkItemService>();
            services.AddScoped<ITeamDataService, TeamDataService>();

            services.AddSingleton<IRandomNumberService>(new SeededRandomNumberService(20_240_917));
            services.AddSingleton<ForecastSimulation>();
            services.AddScoped<IForecastService, ForecastService>();
        }
    }
}
