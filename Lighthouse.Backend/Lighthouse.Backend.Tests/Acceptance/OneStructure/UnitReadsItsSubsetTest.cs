using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Application.Policies;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.Refinement.Adapters.Persistence;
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
using Lighthouse.Backend.Platform.DomainEvents;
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
    /// types it read before, ignoring case, now in the spelling of the connection's list. While a level of a connection
    /// still holds only its create defaults, a save or a create adds the types it names to that level; a level the
    /// upgrade filled from units, or one an admin wrote, refuses a type it does not list and nothing is saved. A Jira, Azure DevOps or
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

        private const string AddedCsv = "Monthly upload";

        private const string WeeklyUpload = "Weekly upload";

        private const string TeamLevelWord = "Squad";

        private const string PortfolioLevelWord = "Initiative";

        private const int Payments = 1;

        private const int Platform = 2;

        private const int Search = 8;

        private const int Growth = 9;

        private const int Release = 10;

        private const int Imports = 11;

        private const int Checkout = 6;

        private const int Partners = 12;

        private const int TheNextTeam = 13;

        private const int TheNextPortfolio = 13;

        private const string ForecastInputsReadBeforeTheRefresh = "confirmed against the data before the refresh";

        private static readonly DateOnly Today = new(2026, 11, 28);

        private static readonly Dictionary<int, string[]> ItemsEachTeamWithNoTypesHolds = new()
        {
            [Growth] = ["GRO-1", "GRO-2"],
            [Release] = ["REL-1"],
            [Imports] = ["IMP-1"],
        };

        private ServicePortHarness harness = null!;

        private QueueThatRunsAtOnce queue = null!;

        private UnitEventsSeen seen = null!;

        private List<int> teamRefreshesAskedFor = null!;

        private ForecastsAskedFor forecastsAskedFor = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            queue = new QueueThatRunsAtOnce();
            seen = new UnitEventsSeen();
            teamRefreshesAskedFor = [];
            forecastsAskedFor = new ForecastsAskedFor();
            harness = new ServicePortHarness(RegisterUnitSettingsAndTheRefreshAsTheProductBuildsThem);
            queue.RunIn(harness.NewScope);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task Every_unit_reads_the_types_it_read_before_in_the_spelling_of_its_connections_list()
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();

            var units = WhenEveryUnitsTypesAreRead();

            ThenTheUnitsReadExactly(units,
                Reads.Team(Payments, ["User Story", "Bug", "Epic"]),
                Reads.Team(Platform, ["User Story", "bug"]),
                Reads.Team(3, []),
                Reads.Team(4, ["Incident", "Problem"]),
                Reads.Team(5, ["User Story", "Bug"]),
                Reads.Team(Search, ["User Story", "Bug"]),
                Reads.MarkedTeam(Growth),
                Reads.MarkedTeam(Release),
                Reads.MarkedTeam(Imports),
                Reads.Portfolio(Checkout, ["Epic", "Change"]),
                Reads.Portfolio(7, ["Epic"]),
                Reads.MarkedPortfolio(Partners));
        }

        [Test]
        public async Task Only_the_Team_whose_spelling_changed_fetches_differently_after_the_upgrade()
        {
            var before = await GivenEveryUnitsFetchBeforeTheUpgradeOfTheInstallationWithARespelledJiraTeam();

            var after = await WhenTheInstallationIsUpgradedAndEveryUnitsFetchIsReadAgain();

            ThenOnlyTheseUnitsFetchDifferently(before, after, $"Team {Search}");
        }

        [TestCaseSource(nameof(UnitsOnTheJiraConnection))]
        public async Task Saving_a_unit_with_a_type_its_connection_does_not_list_for_its_level_is_refused_and_saves_nothing(UnitOnTheJiraConnection unit)
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();
            var typesBefore = WhenEveryUnitsTypesAreRead();
            var storedBefore = TheStored(unit);
            var mappingsBefore = await TheMappings();

            var outcome = await WhenTheUnitIsSavedRenamedAndReading(unit, $"{unit.Name} renamed", unit.Listed, "Spike");

            ThenTheWriteWasRefusedBecauseTheTypeIsNotListed(outcome, "Spike", unit.LevelWord, Jira);
            ThenTheStoredUnitsAreUnchanged(unit, storedBefore);
            ThenTheUnitsReadExactly(WhenEveryUnitsTypesAreRead(), [.. typesBefore]);
            ThenTheListsAreUnchangedByTheRefusal(mappingsBefore, await TheMappings());
        }

        [Test]
        public async Task Saving_a_Team_with_a_type_in_another_case_stores_it_as_its_connection_spells_it()
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();

            var outcome = await WhenTeamPaymentsIsSavedRenamedAndReading("Payments", "bug", "User Story");

            ThenTheUnitWasSaved(outcome, UnitId.ForTeam(Payments));
            ThenTheUnitsReadExactly(WhenEveryUnitsTypesAreRead().Where(unit => unit.Unit == $"Team {Payments}").ToList(),
                Reads.Team(Payments, ["User Story", "Bug"]));
        }

        [TestCaseSource(nameof(UnitsOnTheJiraConnection))]
        public async Task Creating_a_unit_with_a_type_its_connection_does_not_list_for_its_level_is_refused_announces_nothing_and_adds_no_unit(UnitOnTheJiraConnection unit)
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();
            var storedBefore = TheStored(unit);

            var outcome = await WhenAUnitIsCreatedOnTheJiraConnectionReading(unit, "Checkout Squad", unit.Listed, "Spike");

            ThenTheWriteWasRefusedBecauseTheTypeIsNotListed(outcome, "Spike", unit.LevelWord, Jira);
            ThenNothingWasAnnounced();
            ThenTheStoredUnitsAreUnchanged(unit, storedBefore);
        }

        [TestCaseSource(nameof(TeamsWithNoTypes))]
        public async Task Asking_to_refresh_a_Team_with_no_types_is_refused_and_its_items_and_its_Portfolios_forecast_inputs_stay(int team)
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();
            var forecastInputsBefore = await ThePortfolioForecastInputs(Checkout);

            var answer = await WhenARefreshIsRequestedFor(UnitId.ForTeam(team));

            ThenTheRefreshAnswerIs(answer, new RefreshRequest.UnitNeedsItemTypes(UnitId.ForTeam(team)));
            ThenNoTeamRefreshWasStarted();
            ThenTheTeamStillHoldsItsItems(team);
            await ThenThePortfolioForecastInputsAreUntouched(Checkout, forecastInputsBefore);
        }

        [Test]
        public async Task Asking_to_refresh_Team_Payments_starts_its_refresh_and_forgets_its_Portfolios_forecast_inputs()
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();
            var forecastInputsBefore = await ThePortfolioForecastInputs(Checkout);

            var answer = await WhenARefreshIsRequestedFor(UnitId.ForTeam(Payments));

            ThenTheRefreshAnswerIs(answer, new RefreshRequest.RefreshQueued(UnitId.ForTeam(Payments)));
            ThenOnlyTheseTeamsWereRefreshed(Payments);
            await ThenThePortfolioForecastInputsWereForgotten(Checkout, forecastInputsBefore);
        }

        [Test]
        public async Task Asking_to_refresh_a_Jira_Portfolio_with_no_types_is_refused_asks_for_no_forecast_and_keeps_its_forecast_inputs()
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();
            var forecastInputsBefore = await ThePortfolioForecastInputs(Partners);

            var answer = await WhenARefreshIsRequestedFor(UnitId.ForPortfolio(Partners));

            ThenTheRefreshAnswerIs(answer, new RefreshRequest.UnitNeedsItemTypes(UnitId.ForPortfolio(Partners)));
            ThenTheseForecastsWereAskedFor();
            await ThenThePortfolioForecastInputsAreUntouched(Partners, forecastInputsBefore);
        }

        [Test]
        public async Task Asking_to_refresh_Portfolio_Checkout_asks_for_its_forecast_and_forgets_its_forecast_inputs()
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();
            var forecastInputsBefore = await ThePortfolioForecastInputs(Checkout);

            var answer = await WhenARefreshIsRequestedFor(UnitId.ForPortfolio(Checkout));

            ThenTheRefreshAnswerIs(answer, new RefreshRequest.RefreshQueued(UnitId.ForPortfolio(Checkout)));
            ThenTheseForecastsWereAskedFor(Checkout);
            await ThenThePortfolioForecastInputsWereForgotten(Checkout, forecastInputsBefore);
        }

        [TestCaseSource(nameof(TeamsWithNoTypes))]
        public async Task A_scheduled_refresh_reaching_a_Team_with_no_types_leaves_its_items(int team)
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();

            await WhenTheScheduledRefreshReachesTeam(team);

            ThenTheTeamStillHoldsItsItems(team);
        }

        [Test]
        public async Task A_Jira_connection_added_after_the_upgrade_gets_todays_defaults_and_takes_a_Team_reading_User_Story()
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();
            GivenAConnectionIsAddedAfterTheUpgrade(WorkTrackingSystems.Jira, AddedJira);

            var outcome = await WhenATeamIsCreatedReading("Onboarding", AddedJira, "User Story");

            ThenTheUnitWasSaved(outcome, UnitId.ForTeam(TheNextTeam));
            await ThenTheConnectionLists(AddedJira, team: ["User Story", "Bug"], portfolio: ["Epic"]);
        }

        [Test]
        public async Task A_Jira_connection_added_after_the_upgrade_takes_a_Team_reading_Story_and_adds_Story_to_its_Team_level()
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();
            GivenAConnectionIsAddedAfterTheUpgrade(WorkTrackingSystems.Jira, AddedJira);

            var outcome = await WhenATeamIsCreatedReading("Onboarding", AddedJira, "Story");

            ThenTheUnitWasSaved(outcome, UnitId.ForTeam(TheNextTeam));
            await ThenTheConnectionLists(AddedJira, team: ["User Story", "Bug", "Story"], portfolio: ["Epic"]);
            await ThenBothLevelsOfTheConnectionAreStill(AddedJira, team: MappingOrigin.CreateDefaults, portfolio: MappingOrigin.CreateDefaults);
            ThenTheUnitsReadExactly(TheTypesOfTeams(TheNextTeam), Reads.Team(TheNextTeam, ["Story"]));
        }

        [Test]
        public async Task A_second_Team_reading_Story_and_Task_on_that_connection_adds_Task_and_the_first_Team_still_reads_Story()
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();
            GivenAConnectionIsAddedAfterTheUpgrade(WorkTrackingSystems.Jira, AddedJira);
            await GivenATeamWasCreatedReading("Onboarding", AddedJira, "Story");

            var outcome = await WhenATeamIsCreatedReading("Activation", AddedJira, "Story", "Task");

            ThenTheUnitWasSaved(outcome, UnitId.ForTeam(TheNextTeam + 1));
            await ThenTheConnectionLists(AddedJira, team: ["User Story", "Bug", "Story", "Task"], portfolio: ["Epic"]);
            await ThenBothLevelsOfTheConnectionAreStill(AddedJira, team: MappingOrigin.CreateDefaults, portfolio: MappingOrigin.CreateDefaults);
            ThenTheUnitsReadExactly(TheTypesOfTeams(TheNextTeam, TheNextTeam + 1),
                Reads.Team(TheNextTeam, ["Story"]),
                Reads.Team(TheNextTeam + 1, ["Story", "Task"]));
        }

        [Test]
        public async Task A_Portfolio_reading_Feature_on_a_Jira_connection_added_after_the_upgrade_adds_Feature_to_its_Portfolio_level()
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();
            GivenAConnectionIsAddedAfterTheUpgrade(WorkTrackingSystems.Jira, AddedJira);

            var outcome = await WhenAPortfolioIsCreatedReading("Launch", AddedJira, "Feature");

            ThenTheUnitWasSaved(outcome, UnitId.ForPortfolio(TheNextPortfolio));
            await ThenTheConnectionLists(AddedJira, team: ["User Story", "Bug"], portfolio: ["Epic", "Feature"]);
            await ThenBothLevelsOfTheConnectionAreStill(AddedJira, team: MappingOrigin.CreateDefaults, portfolio: MappingOrigin.CreateDefaults);
        }

        [Test]
        public async Task Checking_a_Team_reading_Task_on_a_CSV_connection_added_after_the_upgrade_accepts_it_and_writes_nothing()
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();
            GivenAConnectionIsAddedAfterTheUpgrade(WorkTrackingSystems.Csv, AddedCsv);
            var team = ATeamOn(AddedCsv, "Imports Two", "User Story", "Bug", "Task");

            var outcome = await WhenTheTeamsTypesAreChecked(team);

            ThenTheCheckAccepted(outcome);
            ThenTheUnitsReadExactly([Reads.Of("The Team checked", team)], new UnitReads("The Team checked", ["User Story", "Bug", "Task"], ["User Story", "Bug", "Task"], ["User Story", "Bug", "Task"], false));
            await ThenTheConnectionHasNoList(AddedCsv);
            ThenTheTeamsAreNumbered(1, 2, 3, 4, 5, Search, Growth, Release, Imports);
        }

        [Test]
        public async Task A_Portfolio_reading_Initiative_on_an_upgraded_connection_that_had_only_Teams_is_created_and_adds_Initiative_to_its_Portfolio_level()
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();

            var outcome = await WhenAPortfolioIsCreatedReading("Data Roadmap", WeeklyUpload, "Initiative");

            ThenTheUnitWasSaved(outcome, UnitId.ForPortfolio(TheNextPortfolio));
            await ThenTheConnectionLists(WeeklyUpload, team: ["User Story", "Bug"], portfolio: ["Epic", "Initiative"]);
            await ThenBothLevelsOfTheConnectionAreStill(WeeklyUpload, team: MappingOrigin.FilledFromUnits, portfolio: MappingOrigin.CreateDefaults);
        }

        [Test]
        public async Task A_Team_reading_Story_on_a_connection_whose_Team_level_an_admin_wrote_is_refused_announces_nothing_and_adds_no_Team()
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();
            GivenAConnectionIsAddedAfterTheUpgrade(WorkTrackingSystems.Jira, AddedJira);
            await GivenAnAdminWroteTheTeamLevelOf(AddedJira, "User Story", "Bug");

            var outcome = await WhenATeamIsCreatedReading("Onboarding", AddedJira, "Story");

            ThenTheWriteWasRefusedBecauseTheTypeIsNotListed(outcome, "Story", TeamLevelWord, AddedJira);
            ThenNothingWasAnnounced();
            ThenTheTeamsAreNumbered(1, 2, 3, 4, 5, Search, Growth, Release, Imports);
            await ThenTheConnectionLists(AddedJira, team: ["User Story", "Bug"], portfolio: ["Epic"]);
            await ThenBothLevelsOfTheConnectionAreStill(AddedJira, team: MappingOrigin.WrittenByAdmin, portfolio: MappingOrigin.CreateDefaults);
        }

        /// <summary>L7: a type an admin removed from a level and re-added there is ticked again for no unit at the next start.</summary>
        [Test]
        public async Task Bug_removed_from_the_Team_level_by_an_admin_and_added_back_is_ticked_again_for_no_Team_on_the_next_start()
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();
            await GivenTeamSearchReadsOnly("Bug");
            await GivenAnAdminRemovedFromTheJiraTeamLevelAndNarrowedItsTeams("Bug");
            await GivenAnAdminAddedBackToTheJiraTeamLevel("Bug");

            await WhenTheApplicationStartsAgain();

            ThenTheUnitsReadExactly(TheTypesOfTeams(Payments, Search, Growth),
                Reads.Team(Payments, ["User Story", "Epic"]),
                Reads.MarkedTeamThatLastRead(Search, ["Bug"]),
                Reads.MarkedTeam(Growth));
        }

        [Test]
        public async Task A_Linear_connection_added_after_the_upgrade_takes_a_Team_with_no_types_that_is_not_marked()
        {
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();
            GivenAConnectionIsAddedAfterTheUpgrade(WorkTrackingSystems.Linear, AddedLinear);

            var outcome = await WhenATeamIsCreatedReading("Design", AddedLinear);

            ThenTheUnitWasSaved(outcome, UnitId.ForTeam(TheNextTeam));
            ThenTheUnitsReadExactly(WhenEveryUnitsTypesAreRead().Where(unit => unit.Unit == $"Team {TheNextTeam}").ToList(), Reads.Team(TheNextTeam, []));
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
            await GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes();
            var mappingsBefore = await TheMappings();
            GivenThePreviousReleaseSetTheTypesOfTeamPlatformTo("bug", "Task");

            await WhenTheApplicationStartsAgain();

            ThenTheUnitsReadExactly(WhenEveryUnitsTypesAreRead().Where(unit => unit.Unit is "Team 1" or "Team 2").ToList(),
                Reads.Team(Payments, ["User Story", "Bug", "Epic"]),
                Reads.Team(Platform, ["bug"]));
            ThenTheMappingsAreUnchanged(mappingsBefore, await TheMappings());
        }

        /// <summary>
        /// L3, L6: a unit's effective types are what it asks for, kept in the order and spelling of its connection's
        /// list for its level, ignoring case. On a level still holding only its create defaults a type the level does
        /// not list is added after the listed ones, in the spelling asked for, and the level stays on its defaults; on a
        /// level the upgrade filled from units or an admin wrote, such a type, even one listed on the other level,
        /// refuses the whole request and is named.
        /// </summary>
        [Test]
        public void A_requested_list_resolves_to_its_share_of_the_level_list_widening_a_level_on_its_create_defaults_or_names_the_first_type_the_level_does_not_list()
        {
            var seed = TestContext.CurrentContext.Random.Next();
            var random = new Random(seed);
            var cases = TheResolveCasesEveryRunIncludes().Concat(Enumerable.Range(0, 300).Select(_ => AnyResolveCase(random)));

            foreach (var resolveCase in cases)
            {
                var answered = Describe(resolveCase.Mapping().Resolve(resolveCase.Level, resolveCase.Requested), resolveCase.Level);
                var expected = resolveCase.ExpectedByReference();

                Assert.That(answered, Is.EqualTo(expected),
                    $"With seed {seed}, {resolveCase} resolved to {answered}, expected {expected}. A unit reads only types its connection lists for its own level, in the list's spelling and order, ignoring case; a level still on its create defaults takes a type it does not list after the listed ones and stays on its defaults; any other level refuses such a type, even one on the other level, and names it. Run again with this seed to see the same case.");
            }
        }

        // --- Given ---

        private async Task GivenAnUpgradedInstallationWithARespelledTeamAndUnitsWithNoTypes()
        {
            WriteTheInstallationWithARespelledTeamAndUnitsWithNoTypes();
            await WhenTheApplicationStartsAgain();
            seen.Forget();
        }

        private async Task<IReadOnlyDictionary<string, string>> GivenEveryUnitsFetchBeforeTheUpgradeOfTheInstallationWithARespelledJiraTeam()
        {
            WriteTheInstallationWithARespelledTeamAndUnitsWithNoTypes();
            return await Task.FromResult<IReadOnlyDictionary<string, string>>(EveryUnitsFetch());
        }

        private async Task GivenAFreshInstallationThatHasStarted()
        {
            using (var scope = harness.NewScope())
            {
                await scope.ServiceProvider.GetRequiredService<Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup.TerminologySeeder>().Seed();
            }

            await WhenTheApplicationStartsAgain();
        }

        private void WriteTheInstallationWithARespelledTeamAndUnitsWithNoTypes()
        {
            using var scope = harness.NewScope();
            UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);

            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var jira = dbContext.WorkTrackingSystemConnections.Single(connection => connection.Name == Jira);
            var azureDevOps = dbContext.WorkTrackingSystemConnections.Single(connection => connection.WorkTrackingSystem == WorkTrackingSystems.AzureDevOps);
            var csv = dbContext.WorkTrackingSystemConnections.Single(connection => connection.WorkTrackingSystem == WorkTrackingSystems.Csv);
            var search = ATeam("Search", jira.Id, TrackerRecords.PaymentsQuery, ["user story", "bug"]);
            var growth = ATeam("Growth", jira.Id, TrackerRecords.PaymentsQuery, []);
            var release = ATeam("Release", azureDevOps.Id, TrackerRecords.PlatformQuery, []);
            var imports = ATeam("Imports", csv.Id, TrackerRecords.DataUpload(Today), []);
            dbContext.Teams.AddRange(search, growth, release, imports);
            var partners = APortfolio("Partners", jira.Id, []);
            dbContext.Portfolios.Add(partners);
            dbContext.SaveChanges();

            dbContext.WorkItems.AddRange(
                new WorkItem(AnItemTheTeamHolds("GRO-1", "In Progress"), growth),
                new WorkItem(AnItemTheTeamHolds("GRO-2", "Done"), growth),
                new WorkItem(AnItemTheTeamHolds("REL-1", "In Progress"), release),
                new WorkItem(AnItemTheTeamHolds("IMP-1", "Done"), imports));

            var checkout = dbContext.Portfolios.Single(portfolio => portfolio.Id == Checkout);
            var payByInvoice = AFeatureTheTeamsWorkOn("CHK-1", [(dbContext.Teams.Single(team => team.Id == Payments), 3, 5), (growth, 2, 2), (release, 1, 1), (imports, 1, 1)]);
            payByInvoice.UpperUnits.Add(checkout);
            dbContext.Features.Add(payByInvoice);
            dbContext.SaveChanges();
            foreach (var portfolio in new[] { checkout, partners })
            {
                dbContext.Database.ExecuteSql($"INSERT INTO \"ForecastFingerprints\" (\"PortfolioId\", \"Fingerprint\") VALUES ({portfolio.Id}, {ForecastInputsReadBeforeTheRefresh})");
            }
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

        private async Task<UnitSaveOutcome> WhenAPortfolioIsCreatedReading(string name, string connection, params string[] types)
        {
            using var scope = harness.NewScope();
            var portfolio = APortfolio(name, ConnectionIdOf(scope.ServiceProvider, connection), [.. types]);
            return await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreatePortfolio(portfolio, CancellationToken.None);
        }

        private async Task<UnitSaveOutcome?> WhenTheTeamsTypesAreChecked(Team team)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IUnitItemTypes>().Validate(team, CancellationToken.None);
        }

        private async Task WhenTheApplicationStartsAgain()
        {
            using var scope = harness.NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private async Task GivenATeamWasCreatedReading(string name, string connection, params string[] types)
            => await WhenATeamIsCreatedReading(name, connection, types);

        private async Task GivenTeamSearchReadsOnly(params string[] types)
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<IUnitSettings>().SaveTeam(Search, team => team.WorkItemTypes = [.. types], CancellationToken.None);
        }

        // No screen edits a level before the admin edit of a later feature, so the admin's edit is written to the
        // connection's list directly, and the Teams on the level are narrowed to it as that edit will narrow them.
        private async Task GivenAnAdminWroteTheTeamLevelOf(string connection, params string[] types)
        {
            using var scope = harness.NewScope();
            var connectionId = ConnectionIdOf(scope.ServiceProvider, connection);
            await scope.ServiceProvider.GetRequiredService<IConnectionMappingStore>().Save(ConnectionMapping.From(connectionId,
                new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = types, [LevelId.Portfolio] = ["Epic"] },
                new Dictionary<LevelId, MappingOrigin> { [LevelId.Team] = MappingOrigin.WrittenByAdmin, [LevelId.Portfolio] = MappingOrigin.CreateDefaults }),
                CancellationToken.None);
        }

        private async Task GivenAnAdminRemovedFromTheJiraTeamLevelAndNarrowedItsTeams(string type)
        {
            using var scope = harness.NewScope();
            var teamLevel = await TheJiraListsAsAnAdminWritesThem(scope.ServiceProvider, listed => [.. listed.Where(each => !each.Equals(type, StringComparison.OrdinalIgnoreCase))]);

            var teams = scope.ServiceProvider.GetRequiredService<IRepository<Team>>();
            var jiraId = ConnectionIdOf(scope.ServiceProvider, Jira);
            foreach (var team in teams.GetAll().Where(each => each.WorkTrackingSystemConnectionId == jiraId).ToList())
            {
                var kept = team.ItemTypeSubset.Where(each => teamLevel.Contains(each, StringComparer.OrdinalIgnoreCase)).ToList();
                if (kept.Count == 0)
                {
                    team.ItemTypeSubset = [];
                    team.NeedsItemTypes = true;
                }
                else
                {
                    team.ReadOnly(kept, false);
                }

                teams.Update(team);
            }

            await teams.Save();
        }

        private async Task GivenAnAdminAddedBackToTheJiraTeamLevel(string type)
        {
            using var scope = harness.NewScope();
            await TheJiraListsAsAnAdminWritesThem(scope.ServiceProvider, listed => [.. listed, type]);
        }

        private static async Task<IReadOnlyList<string>> TheJiraListsAsAnAdminWritesThem(IServiceProvider services, Func<IReadOnlyList<string>, IReadOnlyList<string>> changeTheTeamLevel)
        {
            var store = services.GetRequiredService<IConnectionMappingStore>();
            var jiraId = ConnectionIdOf(services, Jira);
            var stored = (await store.All(CancellationToken.None)).Single(mapping => mapping.ConnectionId == jiraId);
            var teamLevel = changeTheTeamLevel(stored.TypesOn(LevelId.Team));
            await store.Save(ConnectionMapping.From(jiraId,
                new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = teamLevel, [LevelId.Portfolio] = stored.TypesOn(LevelId.Portfolio) },
                new Dictionary<LevelId, MappingOrigin> { [LevelId.Team] = MappingOrigin.WrittenByAdmin, [LevelId.Portfolio] = MappingOrigin.FilledFromUnits }),
                CancellationToken.None);
            return teamLevel;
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
            var portfolios = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>().GetAll().OrderBy(portfolio => portfolio.Id).Select(portfolio => Reads.Of($"Portfolio {portfolio.Id}", portfolio)).ToList();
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
            var team = ATeam(name, connectionId, TrackerRecords.PaymentsQuery, [.. types]);
            return await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreateTeam(team, CancellationToken.None);
        }

        private async Task<UnitSaveOutcome> WhenTheUnitIsSavedRenamedAndReading(UnitOnTheJiraConnection unit, string name, params string[] types)
        {
            using var scope = harness.NewScope();
            return await unit.SaveRenamedReading(scope.ServiceProvider.GetRequiredService<IUnitSettings>(), name, types);
        }

        private async Task<UnitSaveOutcome> WhenAUnitIsCreatedOnTheJiraConnectionReading(UnitOnTheJiraConnection unit, string name, params string[] types)
        {
            using var scope = harness.NewScope();
            var connectionId = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(each => each.Name == Jira).Id;
            return await unit.CreateReading(scope.ServiceProvider.GetRequiredService<IUnitLifecycle>(), connectionId, name, types);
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
            await scope.ServiceProvider.GetRequiredService<ITeamDataService>().UpdateTeamData(team.OnItsConnection());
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

        private static void ThenTheCheckAccepted(UnitSaveOutcome? outcome)
            => Assert.That(outcome, Is.Null,
                $"Checking the Team's types answered {outcome}, expected them accepted. A connection still on its create defaults takes the types a unit names, and the check before a save answers as the save will.");

        private async Task ThenBothLevelsOfTheConnectionAreStill(string connection, MappingOrigin team, MappingOrigin portfolio)
        {
            using var scope = harness.NewScope();
            var connectionId = ConnectionIdOf(scope.ServiceProvider, connection);
            var mapping = (await scope.ServiceProvider.GetRequiredService<IConnectionMappingStore>().All(CancellationToken.None)).SingleOrDefault(each => each.ConnectionId == connectionId);
            var written = mapping is null ? "no list" : $"Team level {mapping.OriginOf(LevelId.Team)}, Portfolio level {mapping.OriginOf(LevelId.Portfolio)}";
            var expected = $"Team level {team}, Portfolio level {portfolio}";
            Assert.That(written, Is.EqualTo(expected),
                $"{connection}'s levels are written as {written}, expected {expected}. A level still on its create defaults stays so when a unit adds a type to it; a level the upgrade filled from units or an admin wrote keeps how it was written.");
        }

        private async Task ThenTheConnectionHasNoList(string connection)
        {
            using var scope = harness.NewScope();
            var connectionId = ConnectionIdOf(scope.ServiceProvider, connection);
            var mapping = (await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Mappings(CancellationToken.None)).SingleOrDefault(each => each.ConnectionId == connectionId);
            Assert.That(mapping, Is.Null,
                $"{connection} lists {(mapping is null ? "nothing" : DescribeMappings([mapping]))} after a check. Checking a unit's types writes nothing; the list is written with the first unit saved on the connection.");
        }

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

        private static void ThenTheStoredUnitsAreUnchanged(UnitOnTheJiraConnection unit, IReadOnlyList<string> before, IReadOnlyList<string> after)
            => Assert.That(after, Is.EqualTo(before),
                $"After a refused write the {unit.Kind}s are [{string.Join(", ", after)}], expected [{string.Join(", ", before)}]. A refused save or create stores nothing of what it asked for, for a Team and for a Portfolio alike.");

        private void ThenTheStoredUnitsAreUnchanged(UnitOnTheJiraConnection unit, IReadOnlyList<string> before)
            => ThenTheStoredUnitsAreUnchanged(unit, before, TheStored(unit));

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

        private void ThenTheTeamStillHoldsItsItems(int teamId)
        {
            using var scope = harness.NewScope();
            var held = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkItems.AsNoTracking()
                .Where(item => item.TeamId == teamId).Select(item => item.ReferenceId).OrderBy(id => id).ToList();
            var expected = ItemsEachTeamWithNoTypesHolds[teamId];
            Assert.That(held, Is.EqualTo(expected),
                $"Team {teamId}, a Team with no types on a tracker that uses them, holds [{string.Join(", ", held)}], expected [{string.Join(", ", expected)}]. A unit marked as needing item types is not refreshed and keeps the data it had.");
        }

        private async Task ThenThePortfolioForecastInputsAreUntouched(int portfolioId, string? before)
        {
            var after = await ThePortfolioForecastInputs(portfolioId);
            Assert.That(after, Is.EqualTo(before),
                $"Portfolio {portfolioId}'s forecast inputs read {after ?? "nothing"} after the refused refresh, expected {before ?? "nothing"} as before. A refresh that is refused starts nothing, so the forecasts it would have made stale are kept.");
        }

        private async Task ThenThePortfolioForecastInputsWereForgotten(int portfolioId, string? before)
        {
            var after = await ThePortfolioForecastInputs(portfolioId);
            Assert.That(after, Is.Not.EqualTo(before),
                $"Portfolio {portfolioId}'s forecast inputs still read {before ?? "nothing"} after the refresh. A refresh that starts makes the Portfolio's forecasts stale, so their inputs are forgotten, as today.");
        }

        private void ThenTheseForecastsWereAskedFor(params int[] portfolios)
            => Assert.That(forecastsAskedFor.Portfolios, Is.EqualTo(portfolios),
                $"The Portfolios [{string.Join(", ", forecastsAskedFor.Portfolios)}] were asked to forecast again, expected [{string.Join(", ", portfolios)}]. A Portfolio marked as needing item types is not refreshed; any other Portfolio's refresh asks for its forecast once, as today.");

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
                : $"Team [{string.Join(", ", mapping.TypesByLevel.GetValueOrDefault(LevelId.Team.ToString(), []))}], Portfolio [{string.Join(", ", mapping.TypesByLevel.GetValueOrDefault(LevelId.Portfolio.ToString(), []))}]";
            var expected = $"Team [{string.Join(", ", team)}], Portfolio [{string.Join(", ", portfolio)}]";
            Assert.That(listed, Is.EqualTo(expected),
                $"{connection}, added after the upgrade, lists {listed}, expected {expected}. A connection without a list gets today's defaults the first time a unit needs one; while a level holds only its defaults a new unit adds the types it names after the listed ones, and a level the upgrade filled or an admin wrote keeps its list.");
        }

        private static void ThenTheMappingsAreUnchanged(IReadOnlyList<ConnectionMappingView> before, IReadOnlyList<ConnectionMappingView> after)
            => Assert.That(DescribeMappings(after), Is.EqualTo(DescribeMappings(before)),
                "A start that reads a unit's types again never adds a type to its connection's list: a type the previous release added that the list does not hold is dropped from the unit.");

        private static void ThenTheListsAreUnchangedByTheRefusal(IReadOnlyList<ConnectionMappingView> before, IReadOnlyList<ConnectionMappingView> after)
            => Assert.That(DescribeMappings(after), Is.EqualTo(DescribeMappings(before)),
                "A refused write adds no type to any connection's list: a level the upgrade filled from units keeps exactly the types it listed.");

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
            var teams = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetAll().Select(team => ($"Team {team.Id}", FetchFingerprint.For(team.OnItsConnection())));
            var portfolios = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>().GetAll().Select(portfolio => ($"Portfolio {portfolio.Id}", FetchFingerprint.For(portfolio.OnItsConnection())));
            return teams.Concat(portfolios).ToDictionary(unit => unit.Item1, unit => unit.Item2);
        }

        private List<UnitReads> TheTypesOfTeams(params int[] teams)
            => [.. WhenEveryUnitsTypesAreRead().Where(unit => teams.Any(team => unit.Unit == $"Team {team}"))];

        private Team ATeamOn(string connection, string name, params string[] types)
        {
            using var scope = harness.NewScope();
            return ATeam(name, ConnectionIdOf(scope.ServiceProvider, connection), TrackerRecords.PaymentsQuery, [.. types]);
        }

        private static int ConnectionIdOf(IServiceProvider services, string connection)
            => services.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(each => each.Name == connection).Id;

        private async Task<string?> ThePortfolioForecastInputs(int portfolioId)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IForecastInputFingerprintStore>().Read(UnitId.ForPortfolio(portfolioId), CancellationToken.None);
        }

        private IReadOnlyList<string> TheStored(UnitOnTheJiraConnection unit)
        {
            using var scope = harness.NewScope();
            return unit.Stored(scope.ServiceProvider);
        }

        private async Task<IReadOnlyList<ConnectionMappingView>> TheMappings()
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Mappings(CancellationToken.None);
        }

        private static string DescribeMappings(IReadOnlyList<ConnectionMappingView> mappings)
            => string.Join("; ", mappings.OrderBy(mapping => mapping.ConnectionId).Select(mapping =>
                $"{mapping.ConnectionId}: {string.Join(" | ", mapping.TypesByLevel.OrderBy(level => level.Key, StringComparer.Ordinal).Select(level => $"{level} [{string.Join(", ", level.Value)}]"))}"));

        private static Team ATeam(string name, int connectionId, string query, List<string> types) => new()
        {
            Name = name,
            WorkTrackingSystemConnectionId = connectionId,
            DataRetrievalValue = query,
            WorkItemTypes = types,
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
            ThroughputHistory = 30,
        };

        private static Portfolio APortfolio(string name, int connectionId, List<string> types) => new()
        {
            Name = name,
            WorkTrackingSystemConnectionId = connectionId,
            DataRetrievalValue = TrackerRecords.CheckoutQuery,
            WorkItemTypes = types,
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
        };

        private static WorkItemBase AnItemTheTeamHolds(string id, string state) => new()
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

        private static Feature AFeatureTheTeamsWorkOn(string id, IEnumerable<(Team Team, int RemainingItems, int TotalItems)> work) => new(work)
        {
            ReferenceId = id,
            Name = $"Feature {id}",
            Type = "Epic",
            State = "In Progress",
            StateCategory = StateCategories.Doing,
            StartedDate = Today.AddDays(-10).ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc),
            CreatedDate = Today.AddDays(-30).ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc),
            Url = string.Empty,
            Order = id,
        };

        // --- The units a write names ---

        private static IEnumerable<TestCaseData> UnitsOnTheJiraConnection()
        {
            yield return new TestCaseData(new UnitOnTheJiraConnection("Team", "Payments", TeamLevelWord, "User Story",
                (settings, name, types) => settings.SaveTeam(Payments, team =>
                {
                    team.Name = name;
                    team.WorkItemTypes = [.. types];
                }, CancellationToken.None),
                (lifecycle, connectionId, name, types) => lifecycle.CreateTeam(ATeam(name, connectionId, TrackerRecords.PaymentsQuery, [.. types]), CancellationToken.None),
                provider => [.. provider.GetRequiredService<IRepository<Team>>().GetAll().OrderBy(team => team.Id).Select(team => $"Team {team.Id} {team.Name}")]))
                .SetArgDisplayNames("Team Payments");

            yield return new TestCaseData(new UnitOnTheJiraConnection("Portfolio", "Checkout", PortfolioLevelWord, "Epic",
                (settings, name, types) => settings.SavePortfolio(Checkout, portfolio =>
                {
                    portfolio.Name = name;
                    portfolio.WorkItemTypes = [.. types];
                }, CancellationToken.None),
                (lifecycle, connectionId, name, types) => lifecycle.CreatePortfolio(APortfolio(name, connectionId, [.. types]), CancellationToken.None),
                provider => [.. provider.GetRequiredService<IRepository<Portfolio>>().GetAll().OrderBy(portfolio => portfolio.Id).Select(portfolio => $"Portfolio {portfolio.Id} {portfolio.Name}")]))
                .SetArgDisplayNames("Portfolio Checkout");
        }

        private static IEnumerable<TestCaseData> TeamsWithNoTypes()
        {
            yield return new TestCaseData(Growth).SetArgDisplayNames("Jira Team Growth");
            yield return new TestCaseData(Release).SetArgDisplayNames("Azure DevOps Team Release");
            yield return new TestCaseData(Imports).SetArgDisplayNames("CSV Team Imports");
        }

        /// <summary>
        /// A Team or a Portfolio on the Jira connection as a write names it: how its settings are saved, how one is
        /// created, and what is stored of its kind.
        /// </summary>
        public sealed record UnitOnTheJiraConnection(
            string Kind,
            string Name,
            string LevelWord,
            string Listed,
            Func<IUnitSettings, string, string[], Task<UnitSaveOutcome>> SaveRenamedReading,
            Func<IUnitLifecycle, int, string, string[], Task<UnitSaveOutcome>> CreateReading,
            Func<IServiceProvider, IReadOnlyList<string>> Stored)
        {
            public override string ToString() => $"{Kind} {Name}";
        }

        // --- Resolving a requested list ---

        private static readonly string[] TypePool = ["User Story", "Bug", "Epic", "Task", "Change", "Spike"];

        private static IEnumerable<ResolveCase> TheResolveCasesEveryRunIncludes() =>
        [
            new ResolveCase(["User Story", "Bug"], ["Epic"], LevelId.Team, ["BUG"], MappingOrigin.FilledFromUnits, MappingOrigin.FilledFromUnits),
            new ResolveCase(["User Story", "Bug"], ["Epic"], LevelId.Team, ["User Story", "Epic"], MappingOrigin.FilledFromUnits, MappingOrigin.CreateDefaults),
            new ResolveCase(["User Story", "Bug"], ["Epic"], LevelId.Team, ["Spike"], MappingOrigin.WrittenByAdmin, MappingOrigin.CreateDefaults),
            new ResolveCase(["User Story", "Bug"], ["Epic"], LevelId.Portfolio, [], MappingOrigin.FilledFromUnits, MappingOrigin.FilledFromUnits),
            new ResolveCase([], [], LevelId.Team, [], MappingOrigin.FilledFromUnits, MappingOrigin.FilledFromUnits),
            new ResolveCase(["User Story", "Bug"], ["Epic"], LevelId.Team, ["story", "BUG"], MappingOrigin.CreateDefaults, MappingOrigin.CreateDefaults),
            new ResolveCase(["User Story", "Bug"], ["Epic"], LevelId.Portfolio, ["Feature"], MappingOrigin.CreateDefaults, MappingOrigin.CreateDefaults),
        ];

        private static ResolveCase AnyResolveCase(Random random)
        {
            var team = AnyList(random, 6);
            var portfolio = AnyList(random, 6);
            var level = random.Next(2) == 0 ? LevelId.Team : LevelId.Portfolio;
            return new ResolveCase(team, portfolio, level, AnyList(random, 6), AnyOrigin(random), AnyOrigin(random));
        }

        private static string[] AnyList(Random random, int most)
            => [.. Enumerable.Range(0, random.Next(most + 1)).Select(_ => AnyCase(random, TypePool[random.Next(TypePool.Length)])).Distinct(StringComparer.OrdinalIgnoreCase)];

        private static MappingOrigin AnyOrigin(Random random) => Enum.GetValues<MappingOrigin>()[random.Next(Enum.GetValues<MappingOrigin>().Length)];

        private static string AnyCase(Random random, string type) => random.Next(3) switch
        {
            0 => type.ToLowerInvariant(),
            1 => type.ToUpperInvariant(),
            _ => type,
        };

        private static string Describe(ResolveOutcome outcome, LevelId level) => outcome switch
        {
            ResolveOutcome.MappedSubset subset => DescribeRead(subset.Types, level,
                subset.Mapping.TypesOn(LevelId.Team), subset.Mapping.OriginOf(LevelId.Team), subset.Mapping.TypesOn(LevelId.Portfolio), subset.Mapping.OriginOf(LevelId.Portfolio)),
            ResolveOutcome.TypeNotMapped refused => DescribeRefusal(refused.Type, refused.Level, refused.ConnectionId),
            _ => $"{outcome}",
        };

        private static string DescribeRead(IEnumerable<string> types, LevelId level, IEnumerable<string> team, MappingOrigin teamOrigin, IEnumerable<string> portfolio, MappingOrigin portfolioOrigin)
            => $"{level} reads [{string.Join(", ", types)}]; Team level lists [{string.Join(", ", team)}] as {teamOrigin}; Portfolio level lists [{string.Join(", ", portfolio)}] as {portfolioOrigin}";

        private static string DescribeRefusal(string type, LevelId level, int connectionId) => $"refused naming {type} on {level} of connection {connectionId}";

        private sealed record ResolveCase(string[] Team, string[] Portfolio, LevelId Level, string[] Requested, MappingOrigin TeamOrigin, MappingOrigin PortfolioOrigin)
        {
            private const int ConnectionId = 4;

            public ConnectionMapping Mapping() => ConnectionMapping.From(ConnectionId,
                new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = Team, [LevelId.Portfolio] = Portfolio },
                new Dictionary<LevelId, MappingOrigin> { [LevelId.Team] = TeamOrigin, [LevelId.Portfolio] = PortfolioOrigin });

            public string ExpectedByReference()
            {
                var listed = Level == LevelId.Team ? Team : Portfolio;
                var origin = Level == LevelId.Team ? TeamOrigin : PortfolioOrigin;
                var notListed = Requested.Where(type => !listed.Contains(type, StringComparer.OrdinalIgnoreCase)).ToArray();
                if (notListed.Length > 0 && origin != MappingOrigin.CreateDefaults)
                {
                    return DescribeRefusal(notListed[0], Level, ConnectionId);
                }

                string[] widened = [.. listed, .. notListed];
                var reads = widened.Where(type => Requested.Contains(type, StringComparer.OrdinalIgnoreCase));
                return Level == LevelId.Team
                    ? DescribeRead(reads, Level, widened, TeamOrigin, Portfolio, PortfolioOrigin)
                    : DescribeRead(reads, Level, Team, TeamOrigin, widened, PortfolioOrigin);
            }

            public override string ToString()
                => $"[{string.Join(", ", Requested)}] on the {Level} level of a connection listing Team [{string.Join(", ", Team)}] as {TeamOrigin} and Portfolio [{string.Join(", ", Portfolio)}] as {PortfolioOrigin}";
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

            public static UnitReads MarkedTeamThatLastRead(int number, string[] types) => new($"Team {number}", [], types, types, true);

            public static UnitReads Portfolio(int number, string[] types) => new($"Portfolio {number}", types, types, types, false);

            public static UnitReads MarkedPortfolio(int number) => new($"Portfolio {number}", [], [], [], true);

            public static UnitReads Of(string unit, Unit owner)
                => new(unit, [.. owner.ItemTypeSubset], [.. owner.WorkItemTypes], [.. owner.WorkItemTypesAsWritten], owner.NeedsItemTypes);
        }

        // --- Composition ---

        private void RegisterUnitSettingsAndTheRefreshAsTheProductBuildsThem(IServiceCollection services)
        {
            UnitServicesAsTheProductBuildsThem.Register(services, [], queue, seen, forecastsAskedFor);
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();
            services.AddScoped<IDomainEventHandler<UnitRefreshRequested>, UnitRefreshRequestedForecastInputsInvalidationHandler>();

            var refreshSettings = new Mock<IAppSettingService>();
            refreshSettings.Setup(service => service.GetTeamDataRefreshSettings()).Returns(new RefreshSettings { Interval = 60, RefreshAfter = 180, StartDelay = 10 });
            refreshSettings.Setup(service => service.GetFeatureRefreshSettings()).Returns(new RefreshSettings { Interval = 60, RefreshAfter = 180, StartDelay = 15 });
            services.AddScoped(_ => refreshSettings.Object);

            var unitRefresh = new Mock<IUnitRefresh>();
            unitRefresh.Setup(refresh => refresh.TriggerUpdate(It.IsAny<UnitId>())).Callback<UnitId>(unit =>
            {
                if (unit.IsTeam)
                {
                    teamRefreshesAskedFor.Add(unit.Number);
                }
                else
                {
                    forecastsAskedFor.TriggerUpdate(unit);
                }
            });
            services.AddSingleton(unitRefresh.Object);

            services.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(new DateTimeOffset(Today.ToDateTime(new TimeOnly(9, 0)), TimeSpan.Zero)));
            services.AddScoped(_ => PortDoubles.PremiumLicence());
            services.AddSingleton<Cache<string, object>>();
            services.AddSingleton<UpdateCancellationContext>();

            services.AddScoped<IFeatureRepository, FeatureRepository>();

            services.AddScoped<IFeatureListReader>(provider => provider.GetRequiredService<IFeatureRepository>());
            services.AddScoped<IWorkItemRepository, WorkItemRepository>();
            services.AddScoped<IWorkItemStateTransitionRepository, WorkItemStateTransitionRepository>();
            services.AddScoped<IFeatureStateTransitionRepository, FeatureStateTransitionRepository>();
            services.AddScoped<IWorkItemBlockedTransitionRepository, WorkItemBlockedTransitionRepository>();
            services.AddScoped<IFeatureBlockedTransitionRepository, FeatureBlockedTransitionRepository>();
            services.AddScoped<IOptionalFeatureReader, OptionalFeatureReader>();
            services.AddScoped<IOptionalFeatureStore, OptionalFeatureStore>();
            services.AddScoped<IBlackoutPeriodStore, BlackoutPeriodStore>();
            services.AddScoped<IRecurringBlackoutRuleStore, RecurringBlackoutRuleStore>();
            services.AddScoped<IDeliveryRepository, DeliveryRepository>();
            services.AddScoped<IDeliveryMetricSnapshotRepository, DeliveryMetricSnapshotRepository>();
            services.AddScoped<ISizingLogRepository, SizingLogRepository>();

            services.AddScoped<IWorkTrackingSystemFactory, WorkTrackingSystemFactory>();
            services.AddScoped<IDemoDataFactory, DemoDataFactory>();
            services.AddScoped<IDemoDataService, DemoDataService>();
            services.AddScoped<IDemoLevels, Lighthouse.Backend.Tests.TestDoubles.DemoKeepsTheLevels>();
            Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddScoped<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery, Lighthouse.Backend.Tests.TestDoubles.StructureNotBuilt>(services);
            services.AddScoped<IUnitReader, UnitReader>();
            services.AddScoped<IUnitStore, UnitStore>();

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
            services.AddScoped<ITeamForecastWindow>(provider => provider.GetRequiredService<ForecastingAnswersToFlowMetrics>());
            services.AddScoped<ILeafCapacityStore, Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.LeafCapacityStore>();
            services.AddScoped<IForecastThroughput, ForecastThroughput>();
            services.AddScoped<IHowManyForecaster>(provider => provider.GetRequiredService<ForecastingAnswersToFlowMetrics>());
            services.AddScoped<ITeamMetricsService, TeamMetricsService>();
            services.AddScoped<IUpperUnitMetricsService, UpperUnitMetricsService>();
            services.AddScoped<ItemSizes>();

            services.AddWorkItemRefresh();
            services.AddScoped<ITeamDataService, TeamDataService>();

            services.AddSingleton<ForecastSimulation>();
            services.AddScoped<IForecastService, ForecastService>();
            services.AddScoped<Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ItemForecastStore>();
            services.AddScoped<Lighthouse.Backend.Modules.Forecasting.Application.IItemForecastStore>(provider => provider.GetRequiredService<Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ItemForecastStore>());
            services.AddScoped<Lighthouse.Backend.Modules.Forecasting.Contracts.IItemForecastReader>(provider => provider.GetRequiredService<Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ItemForecastStore>());
        }
    }
}
