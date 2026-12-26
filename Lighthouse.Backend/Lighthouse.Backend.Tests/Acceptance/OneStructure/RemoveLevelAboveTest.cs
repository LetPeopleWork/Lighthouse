using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// An organisation that works with Teams only removes the level above its Teams once that level holds no unit, and
    /// can add it back. While the level is gone nobody can create a unit on it, the type lines of the upgrade notes
    /// leave, and the Teams keep every number they show. Adding it back brings the seeded words, whatever the level
    /// was called before, and the type lines nobody dismissed. A removal another write overtook changes nothing, and a
    /// Portfolio create that another write overtook is tried again, at most twice.
    ///
    /// The installation is the upgrade fixture's (Teams called Squads, Portfolios called Initiatives, five Squads and
    /// the two Initiatives Checkout and Roadmap) unless a scenario says it starts on an empty install.
    /// </summary>
    [TestFixture]
    public class RemoveLevelAboveTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private static readonly LevelId TeamLevel = LevelId.Team;

        private static readonly LevelId PortfolioLevel = LevelId.Portfolio;

        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly string[] TheEightKeys = ["team", "teams", "workItem", "workItems", "portfolio", "portfolios", "feature", "features"];

        private static readonly string[] TheFourLevelTwoKeys = ["portfolio", "portfolios", "feature", "features"];

        private static readonly string[] SeededLevelTwoWords = ["Portfolio", "Portfolios", "Feature", "Features"];

        private static readonly int[] TheFourPercentiles = [50, 70, 85, 95];

        private static readonly string[] SquadWords = ["Squad", "Squads"];

        private static readonly LevelId[] BothLevels = [TeamLevel, PortfolioLevel];

        private ServicePortHarness harness = null!;

        private LevelsRemovedSeen removed = null!;

        private UnitEventsSeen unitEvents = null!;

        private SomeoneElseWritesInBetween someoneElse = null!;

        [SetUp]
        public void SetUp()
        {
            removed = new LevelsRemovedSeen();
            unitEvents = new UnitEventsSeen();
            someoneElse = new SomeoneElseWritesInBetween();
            var queue = new QueueThatRunsAtOnce();
            var seenRemovals = removed;
            var inBetween = someoneElse;
            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, unitEvents, new ForecastsAskedFor());
                services.AddLeafCapacity();
                services.AddDefaultSizeGuess();
                services.AddForecastFingerprint();
                UpgradeFixture.RegisterTheForecastingInstallation(services, Today);
                services.AddSingleton<IDomainEventHandler<LevelRemoved>>(seenRemovals);
                services.AddScoped<IOrganisationStructureStore>(provider => new StoreWhereSomeoneElseWritesInBetween(
                    new OrganisationStructureStore(provider.GetRequiredService<LighthouseAppContext>()),
                    provider.GetRequiredService<IServiceScopeFactory>(),
                    inBetween));
            });
            queue.RunIn(harness.NewScope);
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        /// <summary>The refusal names how many Initiatives are left, in the organisation's word, and the levels read counts the units of each level.</summary>
        [TestCase(2)]
        [TestCase(1)]
        public async Task Level_two_cannot_be_removed_while_it_holds_Portfolios_and_nothing_changes(int portfoliosLeft)
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenPortfoliosAreDeletedUntilThereAreLeft(portfoliosLeft);

            var outcome = await WhenLevelTwoIsRemoved();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.EqualTo(new LevelWriteOutcome.StillHoldsUnits(portfoliosLeft, "Initiatives")),
                $"WHAT: removing level 2 while it holds {portfoliosLeft} Initiatives answered {outcome}. WHY: a level that holds units cannot go, and the admin "
                + "must learn how many to delete first, in their own word. HOW: count the units on the level and refuse with that count and the level's unit plural.");
            ThenTheLevelsAre(await LevelsRead(),
                Squads(unitCount: 5),
                new LevelView(PortfolioLevel, 2, "Initiative", "Initiatives", "Feature", "Features") { UnitCount = portfoliosLeft });
            ThenTheLevelsAnnouncedAsRemovedAre([]);
        }

        [Test]
        public async Task An_admin_removes_the_empty_level_two_and_Lighthouse_holds_Teams_only()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenPortfoliosAreDeletedUntilThereAreLeft(0);

            var outcome = await WhenLevelTwoIsRemoved();

            using var _ = Assert.EnterMultipleScope();
            ThenTheWriteIsDone(outcome);
            ThenTheLevelsAre(await LevelsRead(), Squads(unitCount: 5));
            ThenTheLevelsAnnouncedAsRemovedAre([PortfolioLevel]);
            var shown = TerminologyShown();
            Assert.That(TheEightKeys.Where(key => !shown.ContainsKey(key)), Is.Empty,
                "WHAT: with level 2 removed Terminology no longer answers every structure word. WHY: every screen reads its words from Terminology, "
                + "and one level is now a valid structure. HOW: answer the words of a removed level from their rows.");
            Assert.That(TheEightKeys[..2].Select(key => shown.GetValueOrDefault(key)), Is.EqualTo(SquadWords),
                "WHAT: with level 2 removed Terminology answers the Team words wrong. WHY: level 1 is unchanged by the removal. HOW: keep answering level 1's words from level 1.");
        }

        [Test]
        public async Task Removing_level_two_again_once_it_is_gone_is_refused_as_not_found()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenPortfoliosAreDeletedUntilThereAreLeft(0);
            await GivenLevelTwoIsRemoved();

            var outcome = await WhenLevelTwoIsRemoved();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.NotFound>(),
                $"WHAT: removing level 2 when it is already gone answered {outcome}. WHY: there is no level above the Teams to remove. HOW: answer NotFound.");
            ThenTheLevelsAre(await LevelsRead(), Squads(unitCount: 5));
            ThenTheLevelsAnnouncedAsRemovedAre([PortfolioLevel]);
        }

        [Test]
        public async Task Creating_a_Portfolio_while_level_two_is_removed_is_refused_and_stores_nothing()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenPortfoliosAreDeletedUntilThereAreLeft(0);
            await GivenLevelTwoIsRemoved();
            unitEvents.Forget();

            var outcome = await WhenAPortfolioIsCreated("Checkout Revamp");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.LevelRemoved>(),
                $"WHAT: creating a Portfolio with level 2 removed answered {outcome}. WHY: no Portfolio may exist without its level. HOW: answer LevelRemoved when the structure holds no level above the Teams.");
            ThenThePortfoliosStoredAre(0);
            ThenNoUnitWasAnnouncedAsCreated();
            ThenTheLevelsAre(await LevelsRead(), Squads(unitCount: 5));
        }

        /// <summary>Removing level 2 and adding it back touch no Team number.</summary>
        [TestCase(false, TestName = "A_Teams_throughput_flow_metrics_and_forecast_stay_the_same_when_level_two_is_removed")]
        [TestCase(true, TestName = "A_Teams_throughput_flow_metrics_and_forecast_stay_the_same_when_level_two_is_removed_and_added_back")]
        public async Task A_Teams_numbers_stay_the_same_through_removal_and_add_back(bool thenAddedBack)
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenPortfoliosAreDeletedUntilThereAreLeft(0);
            await GivenTheTeamIsRefreshed("Payments");
            var before = NumbersOf("Payments");

            var outcome = await WhenLevelTwoIsRemoved(thenAddedBack);

            using var _ = Assert.EnterMultipleScope();
            ThenTheWriteIsDone(outcome);
            var after = NumbersOf("Payments");
            Assert.That(after, Is.EqualTo(before),
                $"WHAT: Payments shows [{string.Join("; ", after)}] after the {(thenAddedBack ? "removal and add-back" : "removal")} of level 2, before "
                + $"[{string.Join("; ", before)}]. WHY: a Team's throughput, flow metrics and forecasts read Team data only, so changing the level above "
                + "must not move a number. HOW: touch no Team data when a level is removed or added back.");
        }

        /// <summary>Add-back gives the seeded words of level 2 and keeps the leaf as it is, whatever level 2 was called before.</summary>
        [TestCaseSource(nameof(LevelsBeforeTheRound))]
        public async Task Adding_level_two_back_brings_the_seeded_words_whatever_it_was_called_before(AddBackCase example)
        {
            await GivenAnEmptyInstallHasStarted();
            await GivenTheLevelsAreRenamed(example.Renames);
            await GivenLevelTwoIsRemoved();

            var outcome = await WhenLevelTwoIsAddedBack();

            using var _ = Assert.EnterMultipleScope();
            ThenTheWriteIsDone(outcome);
            ThenTheLevelsAre(await LevelsRead(),
                new LevelView(TeamLevel, 1, example.Leaf[0], example.Leaf[1], example.Leaf[2], example.Leaf[3]),
                new LevelView(PortfolioLevel, 2, "Portfolio", "Portfolios", "Feature", "Features"));
            var shown = TerminologyShown();
            Assert.That(TheFourLevelTwoKeys.Select(key => shown[key]), Is.EqualTo(SeededLevelTwoWords),
                $"WHAT: for {example} Terminology shows level 2 as [{string.Join(", ", TheFourLevelTwoKeys.Select(key => shown[key]))}]. WHY: every screen "
                + "reads its words from Terminology, and a level added back has the seeded words. HOW: answer level 2's keys from the level added back.");
            var stored = TerminologyStored();
            Assert.That(TheFourLevelTwoKeys.Select(key => stored[key]), Is.All.Empty,
                $"WHAT: for {example} the rows of level 2 hold [{string.Join(", ", TheFourLevelTwoKeys.Select(key => stored[key]))}]. WHY: a previous release "
                + "rolled back to reads the words from these rows, and must show the seeded words too. HOW: reset the four rows to the default word on add-back.");
            ThenTheLevelsAnnouncedAsRemovedAre([PortfolioLevel]);
        }

        [Test]
        public async Task Level_two_added_back_can_be_removed_again()
        {
            await GivenAnEmptyInstallHasStarted();
            await GivenLevelTwoIsRemoved();
            await GivenLevelTwoIsAddedBack();

            var outcome = await WhenLevelTwoIsRemoved();

            using var _ = Assert.EnterMultipleScope();
            ThenTheWriteIsDone(outcome);
            ThenTheLevelsAre(await LevelsRead(), new LevelView(TeamLevel, 1, "Team", "Teams", "Work Item", "Work Items"));
            ThenTheLevelsAnnouncedAsRemovedAre([PortfolioLevel, PortfolioLevel]);
        }

        [Test]
        public async Task Adding_level_two_while_it_is_there_is_refused_and_nothing_changes()
        {
            await GivenTheUpgradedInstallationHasStarted();
            var before = await LevelsRead();

            var outcome = await WhenLevelTwoIsAddedBack();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.AlreadyThere>(),
                $"WHAT: adding a level above the Teams while level 2 exists answered {outcome}. WHY: Lighthouse holds two levels at most for now. HOW: answer AlreadyThere.");
            Assert.That(await LevelsRead(), Is.EqualTo(before),
                "WHAT: a refused add changed the levels. WHY: a refusal saves nothing; Initiatives must keep their name. HOW: decide before writing.");
        }

        [Test]
        public async Task A_removal_another_admin_overtook_is_refused_and_level_two_stays()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenPortfoliosAreDeletedUntilThereAreLeft(0);
            someoneElse.WillRenameLevelOne(times: 1);

            var outcome = await WhenLevelTwoIsRemoved();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.ChangedMeanwhile>(),
                $"WHAT: a removal saved after another admin renamed level 1 since it was read answered {outcome}. WHY: the admin decided on a structure "
                + "that is no longer there and must see the new one first. HOW: save the removal by compare-and-set and answer ChangedMeanwhile when it was lost.");
            Assert.That((await LevelsRead()).Select(level => level.Level), Is.EqualTo(BothLevels),
                "WHAT: level 2 is gone after a refused removal. WHY: a refusal saves nothing. HOW: write the removal only when the compare-and-set holds.");
            ThenTheLevelsAnnouncedAsRemovedAre([]);
        }

        [Test]
        public async Task A_removal_overtaken_by_a_Portfolio_create_is_refused_and_the_new_Portfolio_keeps_its_level()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenPortfoliosAreDeletedUntilThereAreLeft(0);
            someoneElse.WillCreateAPortfolio("Checkout Revamp", ConnectionNamed(Jira));

            var outcome = await WhenLevelTwoIsRemoved();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.ChangedMeanwhile>().Or.EqualTo(new LevelWriteOutcome.StillHoldsUnits(1, "Initiatives")),
                $"WHAT: a removal overtaken by a Portfolio create answered {outcome}. WHY: the level now holds a Portfolio, which may never be without its level. "
                + "HOW: refuse, either because the count is no longer 0 or because the compare-and-set was lost.");
            ThenThePortfoliosStoredAre(1);
            Assert.That((await LevelsRead()).Select(level => level.Level), Is.EqualTo(BothLevels),
                "WHAT: level 2 is gone while a Portfolio exists. WHY: no Portfolio may exist without its level. HOW: commit the removal by compare-and-set on the structure the create also writes.");
            ThenTheLevelsAnnouncedAsRemovedAre([]);
        }

        /// <summary>A Portfolio create that loses to an unrelated write tries again, at most twice, and stores the Portfolio once.</summary>
        [TestCase(1)]
        [TestCase(2)]
        public async Task A_Portfolio_create_overtaken_by_a_rename_is_tried_again_and_stored_once(int overtaken)
        {
            await GivenTheUpgradedInstallationHasStarted();
            someoneElse.WillRenameLevelOne(times: overtaken);

            var outcome = await WhenAPortfolioIsCreated("Checkout Revamp");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.UnitSaved>(),
                $"WHAT: a Portfolio create overtaken {overtaken} times by a rename answered {outcome}. WHY: the person creating it decided nothing about the "
                + "structure, so a lost compare-and-set is tried again, up to two more times. HOW: retry the create on a lost compare-and-set, at most twice.");
            ThenThePortfoliosStoredAre(3);
        }

        [Test]
        public async Task A_Portfolio_create_overtaken_three_times_is_refused_and_stores_nothing()
        {
            await GivenTheUpgradedInstallationHasStarted();
            someoneElse.WillRenameLevelOne(times: 3);

            var outcome = await WhenAPortfolioIsCreated("Checkout Revamp");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.ChangedMeanwhile>(),
                $"WHAT: a Portfolio create overtaken on all three attempts answered {outcome}. WHY: after two retries the request gives up rather than "
                + "wait for a quiet moment. HOW: answer ChangedMeanwhile once the third attempt lost its compare-and-set.");
            ThenThePortfoliosStoredAre(2);
        }

        [Test]
        public async Task A_Portfolio_create_overtaken_by_the_removal_of_level_two_is_refused_and_stores_nothing()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenPortfoliosAreDeletedUntilThereAreLeft(0);
            someoneElse.WillRemoveLevelTwo();

            var outcome = await WhenAPortfolioIsCreated("Checkout Revamp");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.LevelRemoved>(),
                $"WHAT: a Portfolio create overtaken by the removal of level 2 answered {outcome}. WHY: on its next attempt there is no level to put it on. "
                + "HOW: read the structure again on a lost compare-and-set and answer LevelRemoved when level 2 is gone.");
            ThenThePortfoliosStoredAre(0);
            ThenTheLevelsAre(await LevelsRead(), Squads(unitCount: 5));
        }

        [Test]
        public async Task Type_lines_leave_the_upgrade_notes_while_level_two_is_removed()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenJiraListsEpicAndInitiativeOnBothLevelsWithInitiativeDismissed();
            await GivenPortfoliosAreDeletedUntilThereAreLeft(0);

            var outcome = await WhenLevelTwoIsRemoved();

            ThenTheWriteIsDone(outcome);
            ThenTheTypeLinesAre(await TypeLinesRead(), []);
        }

        [Test]
        public async Task The_undismissed_type_lines_come_back_when_level_two_is_added_back()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenJiraListsEpicAndInitiativeOnBothLevelsWithInitiativeDismissed();
            await GivenPortfoliosAreDeletedUntilThereAreLeft(0);
            await GivenLevelTwoIsRemoved();

            var outcome = await WhenLevelTwoIsAddedBack();

            ThenTheWriteIsDone(outcome);
            ThenTheTypeLinesAre(await TypeLinesRead(), [$"Epic on {Jira}"]);
        }

        [Test]
        public async Task A_start_that_finds_Portfolios_without_level_two_adds_it_back_with_the_seeded_words()
        {
            await GivenTheUpgradedInstallationHasStarted();
            await GivenPortfoliosAreDeletedUntilThereAreLeft(0);
            await GivenLevelTwoIsRemoved();
            GivenAPreviousReleaseStoredAPortfolio("Checkout Revamp");

            await WhenTheApplicationStartsAgain();

            ThenTheLevelsAre(await LevelsRead(),
                Squads(unitCount: 5),
                new LevelView(PortfolioLevel, 2, "Portfolio", "Portfolios", "Feature", "Features") { UnitCount = 1 });
        }

        private static IEnumerable<TestCaseData> LevelsBeforeTheRound()
        {
            AddBackCase[] cases =
            [
                new("level 2 with its default words", [], ["Team", "Teams", "Work Item", "Work Items"]),
                new("level 2 renamed Program", [(PortfolioLevel, new LevelNames("Program", "Programs", "Initiative", "Initiatives"))],
                    ["Team", "Teams", "Work Item", "Work Items"]),
                new("level 1 renamed Squad", [(TeamLevel, new LevelNames("Squad", "Squads", "Task", "Tasks"))], ["Squad", "Squads", "Task", "Tasks"]),
            ];
            return cases.Select(example => new TestCaseData(example).SetArgDisplayNames(example.ToString()));
        }

        // --- Given ---

        private async Task GivenTheUpgradedInstallationHasStarted()
        {
            using (var scope = harness.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);
            }

            await GivenAnEmptyInstallHasStarted();
        }

        private async Task GivenAnEmptyInstallHasStarted()
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private async Task GivenPortfoliosAreDeletedUntilThereAreLeft(int left)
        {
            List<int> toDelete;
            using (var scope = harness.NewScope())
            {
                var portfolios = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Select(portfolio => portfolio.Id).OrderBy(id => id).ToList();
                toDelete = [.. portfolios.Skip(left)];
            }

            foreach (var id in toDelete)
            {
                using var scope = harness.NewScope();
                await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().Delete(UnitId.ForPortfolio(id), CancellationToken.None);
            }
        }

        private async Task GivenLevelTwoIsRemoved()
        {
            var outcome = await WhenLevelTwoIsRemoved();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"level 2 must be removed before the scenario's step; the removal answered {outcome}");
        }

        private async Task GivenLevelTwoIsAddedBack()
        {
            var outcome = await WhenLevelTwoIsAddedBack();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"level 2 must be added back before the scenario's step; the add answered {outcome}");
        }

        private async Task GivenTheLevelsAreRenamed(IReadOnlyList<(LevelId Level, LevelNames Names)> renames)
        {
            foreach (var (level, names) in renames)
            {
                using var scope = harness.NewScope();
                var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().Rename(level, names);
                Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"level {level} must take its words before the scenario's step; the rename answered {outcome}");
            }
        }

        private async Task GivenTheTeamIsRefreshed(string name)
        {
            using var scope = harness.NewScope();
            var team = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetAll().Single(candidate => candidate.Name == name);
            await scope.ServiceProvider.GetRequiredService<ITeamDataService>().UpdateTeamData(team.OnItsConnection());
        }

        private async Task GivenJiraListsEpicAndInitiativeOnBothLevelsWithInitiativeDismissed()
        {
            var jira = ConnectionNamed(Jira);
            using (var scope = harness.NewScope())
            {
                await scope.ServiceProvider.GetRequiredService<IConnectionMappingStore>().Save(ConnectionMapping.From(jira, new Dictionary<LevelId, IReadOnlyList<string>>
                {
                    [LevelId.Team] = ["User Story", "Bug", "Epic", "Initiative"],
                    [LevelId.Portfolio] = ["Epic", "Initiative"],
                }), CancellationToken.None);
            }

            using var dismissing = harness.NewScope();
            var outcome = await dismissing.ServiceProvider.GetRequiredService<IUpgradeNoteDismissal>().DismissTypeOnBothLevels(jira, "Initiative");
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"the Initiative line must be dismissed before the scenario's step; the dismissal answered {outcome}");
        }

        private void GivenAPreviousReleaseStoredAPortfolio(string name)
        {
            using var scope = harness.NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            dbContext.Portfolios.Add(new Portfolio
            {
                Name = name, WorkTrackingSystemConnectionId = ConnectionNamed(Jira), DataRetrievalValue = "project = PAY", WorkItemTypes = ["Epic"],
                ToDoStates = ["To Do"], DoingStates = ["In Progress"], DoneStates = ["Done"],
            });
            dbContext.SaveChanges();
        }

        // --- When ---

        private async Task<LevelWriteOutcome> WhenLevelTwoIsRemoved(bool thenAddedBack = false)
        {
            LevelWriteOutcome outcome;
            using (var scope = harness.NewScope())
            {
                outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().RemoveLevelAbove();
            }

            if (!thenAddedBack || outcome is not LevelWriteOutcome.Done)
            {
                return outcome;
            }

            return await WhenLevelTwoIsAddedBack();
        }

        private async Task<LevelWriteOutcome> WhenLevelTwoIsAddedBack()
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelAbove();
        }

        private async Task<UnitSaveOutcome> WhenAPortfolioIsCreated(string name)
        {
            var connection = ConnectionNamed(Jira);
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreatePortfolio(APortfolio(name, connection), CancellationToken.None);
        }

        private Task WhenTheApplicationStartsAgain() => GivenAnEmptyInstallHasStarted();

        // --- Then ---

        private static void ThenTheWriteIsDone(LevelWriteOutcome outcome)
            => Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(),
                $"WHAT: the level write answered {outcome}. WHY: the level was in the state the write needs and nobody overtook it. HOW: save it and answer Done.");

        private static void ThenTheLevelsAre(IReadOnlyList<LevelView> levels, params LevelView[] expected)
            => Assert.That(levels, Is.EqualTo(expected),
                $"WHAT: the levels read [{string.Join("; ", levels)}], expected [{string.Join("; ", expected)}]. WHY: the Levels box shows what this read answers, "
                + "and offers Remove only for a level whose unit count is 0. HOW: answer the levels the structure holds, with the units counted on each.");

        private void ThenTheLevelsAnnouncedAsRemovedAre(LevelId[] levels)
            => Assert.That(removed.Levels, Is.EqualTo(levels),
                $"WHAT: the levels announced as removed are [{string.Join(", ", removed.Levels)}], expected [{string.Join(", ", levels)}]. WHY: whoever reacts to a "
                + "removal counts one per removal and none for a refused one or an add-back. HOW: publish LevelRemoved once, after the removal is saved.");

        private void ThenThePortfoliosStoredAre(int count)
        {
            using var scope = harness.NewScope();
            var names = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Select(portfolio => portfolio.Name).ToList();
            Assert.That(names, Has.Count.EqualTo(count),
                $"WHAT: the Portfolios stored are [{string.Join(", ", names)}], expected {count} of them. WHY: a refused create stores nothing and a retried one "
                + "stores its Portfolio once. HOW: insert the Portfolio and commit the structure in one transaction that a lost compare-and-set rolls back.");
        }

        private void ThenNoUnitWasAnnouncedAsCreated()
            => Assert.That(unitEvents.Announcements.Where(announcement => announcement.StartsWith("created", StringComparison.Ordinal)), Is.Empty,
                $"WHAT: a refused create announced [{string.Join("; ", unitEvents.Announcements)}]. WHY: nothing was created. HOW: announce a unit only after it is stored.");

        private static void ThenTheTypeLinesAre(IReadOnlyList<string> lines, string[] expected)
            => Assert.That(lines, Is.EqualTo(expected),
                $"WHAT: the upgrade notes list the type lines [{string.Join("; ", lines)}], expected [{string.Join("; ", expected)}]. WHY: a type line talks about "
                + "two levels, so it shows only while level 2 exists, and a dismissed line stays dismissed. HOW: list type lines only while the structure holds "
                + "level 2, and keep the mappings and dismissals through a removal.");

        // --- Reading ---

        private static LevelView Squads(int unitCount) => new(TeamLevel, 1, "Squad", "Squads", "Work Item", "Work Items") { UnitCount = unitCount };

        private async Task<IReadOnlyList<LevelView>> LevelsRead()
        {
            using var scope = harness.NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Structure(CancellationToken.None);
            return read is StructureRead.Migrated migrated
                ? migrated.Structure.Levels
                : throw new InvalidOperationException($"The levels read answers {read} after the start-up step.");
        }

        private async Task<IReadOnlyList<string>> TypeLinesRead()
        {
            using var scope = harness.NewScope();
            var notes = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().UpgradeNotes(CancellationToken.None);
            return [.. notes.TypesOnBothLevels.Select(line => $"{line.Type} on {line.ConnectionName}")];
        }

        /// <summary>Each word as a screen shows it: the answered value, or the default word where the value is empty.</summary>
        private Dictionary<string, string> TerminologyShown()
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<ITerminologyService>().GetAll()
                .ToDictionary(entry => entry.Key, entry => string.IsNullOrEmpty(entry.Value) ? entry.DefaultValue : entry.Value);
        }

        private Dictionary<string, string> TerminologyStored()
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<ITerminologyStore>().AllById().ToDictionary(entry => entry.Key, entry => entry.Value);
        }

        /// <summary>What Payments shows: its daily throughput, Work Item Age, cycle times and a When forecast for ten items.</summary>
        private List<string> NumbersOf(string name)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var team = services.GetRequiredService<IRepository<Team>>().GetAll().Single(candidate => candidate.Name == name);
            var metrics = services.GetRequiredService<IUnitMetrics>();
            var throughputs = services.GetRequiredService<IUnitThroughput>();
            var end = Today.ToDateTime(TimeOnly.MinValue);
            var start = end.AddDays(-29);
            var throughput = throughputs.Of(team, start, end);
            var forecast = services.GetRequiredService<IForecastService>().When(team, 10).GetAwaiter().GetResult();
            return
            [
                $"throughput per day {string.Join(",", throughput.CountPerDay)}",
                $"total Work Item Age {metrics.TotalWorkItemAge(team, end)}",
                $"Work Item Age percentiles {string.Join(",", metrics.WorkItemAgePercentiles(team, end).Select(value => $"{value.Percentile}:{value.Value}"))}",
                $"cycle time percentiles {string.Join(",", metrics.CycleTimePercentiles(team, start, end).Select(value => $"{value.Percentile}:{value.Value}"))}",
                $"When forecast for 10 items {string.Join(",", TheFourPercentiles.Select(forecast.GetProbability))}",
            ];
        }

        private int ConnectionNamed(string name)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(connection => connection.Name == name).Id;
        }

        private static Portfolio APortfolio(string name, int connection) => new()
        {
            Name = name,
            WorkTrackingSystemConnectionId = connection,
            DataRetrievalValue = $"project = {name.Replace(' ', '_').ToUpperInvariant()}",
            WorkItemTypes = ["Epic"],
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
        };

        public sealed record AddBackCase(string Name, IReadOnlyList<(LevelId Level, LevelNames Names)> Renames, string[] Leaf)
        {
            public override string ToString() => Name;
        }
    }

    /// <summary>Every level announced as removed, in the order it was announced.</summary>
    internal sealed class LevelsRemovedSeen : IDomainEventHandler<LevelRemoved>
    {
        private readonly List<LevelId> levels = [];

        private readonly Lock guard = new();

        public IReadOnlyList<LevelId> Levels
        {
            get
            {
                lock (guard)
                {
                    return [.. levels];
                }
            }
        }

        public Task HandleAsync(LevelRemoved domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);
            lock (guard)
            {
                levels.Add(domainEvent.Level);
            }

            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Another person's writes, each run right after a write has read the structure for change: one per read, in the
    /// order they were queued, through the same ports the product offers. Their own reads take no turn.
    /// </summary>
    internal sealed class SomeoneElseWritesInBetween
    {
        private static readonly string[] Crews = ["Crew", "Pod", "Tribe"];

        private readonly Queue<Func<IServiceProvider, Task>> writes = new();

        private readonly Lock guard = new();

        private readonly AsyncLocal<bool> writing = new();

        /// <summary>Drops every write still queued, so a scenario starts with nobody else writing.</summary>
        public void Forget()
        {
            lock (guard)
            {
                writes.Clear();
            }
        }

        public void WillRenameLevelOne(int times)
        {
            for (var turn = 0; turn < times; turn++)
            {
                var crew = Crews[turn % Crews.Length];
                Queue(async services =>
                {
                    var outcome = await services.GetRequiredService<ILevelAdministration>().Rename(LevelId.Team, new LevelNames(crew, $"{crew}s", "Job", "Jobs"));
                    Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"the other admin's rename to {crew} must be saved; it answered {outcome}");
                });
            }
        }

        public void WillCreateAPortfolio(string name, int connection)
            => Queue(async services =>
            {
                var outcome = await services.GetRequiredService<IUnitLifecycle>().CreatePortfolio(new Portfolio
                {
                    Name = name, WorkTrackingSystemConnectionId = connection, DataRetrievalValue = "project = PAY", WorkItemTypes = ["Epic"],
                    ToDoStates = ["To Do"], DoingStates = ["In Progress"], DoneStates = ["Done"],
                }, CancellationToken.None);
                Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.UnitSaved>(), $"the other person's Portfolio must be created; it answered {outcome}");
            });

        public void WillRemoveLevelTwo()
            => Queue(async services =>
            {
                var outcome = await services.GetRequiredService<ILevelAdministration>().RemoveLevelAbove();
                Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"the other admin's removal of level 2 must be saved; it answered {outcome}");
            });

        public void WillAddALevelOnTop(LevelNames names)
            => Queue(async services =>
            {
                var outcome = await services.GetRequiredService<ILevelAdministration>().AddLevelOnTop(names);
                Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"the other admin's level on top must be saved; it answered {outcome}");
            });

        public async Task TakeATurn(IServiceScopeFactory scopes)
        {
            if (writing.Value)
            {
                return;
            }

            Func<IServiceProvider, Task>? write;
            lock (guard)
            {
                writes.TryDequeue(out write);
            }

            if (write is null)
            {
                return;
            }

            writing.Value = true;
            try
            {
                using var scope = scopes.CreateScope();
                await write(scope.ServiceProvider);
            }
            finally
            {
                writing.Value = false;
            }
        }

        private void Queue(Func<IServiceProvider, Task> write)
        {
            lock (guard)
            {
                writes.Enqueue(write);
            }
        }
    }

    /// <summary>The real structure store, where someone else's queued write runs right after a read for change.</summary>
    internal sealed class StoreWhereSomeoneElseWritesInBetween(IOrganisationStructureStore real, IServiceScopeFactory scopes, SomeoneElseWritesInBetween someoneElse)
        : IOrganisationStructureStore
    {
        public Task<OrganisationStructure?> Load(CancellationToken cancellationToken) => real.Load(cancellationToken);

        public Task Save(OrganisationStructure structure, CancellationToken cancellationToken) => real.Save(structure, cancellationToken);

        public async Task<StructureForChange?> LoadForChange(CancellationToken cancellationToken)
        {
            var read = await real.LoadForChange(cancellationToken);
            await someoneElse.TakeATurn(scopes);
            return read;
        }

        public Task<bool> SaveIfUnchanged(StructureForChange change, CancellationToken cancellationToken) => real.SaveIfUnchanged(change, cancellationToken);
    }
}
