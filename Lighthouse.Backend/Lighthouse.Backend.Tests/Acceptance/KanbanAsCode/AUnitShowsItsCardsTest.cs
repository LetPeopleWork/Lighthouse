using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Acceptance.KanbanAsCode
{
    /// <summary>
    /// A unit on the lowest level reads one workflow file of a git repository: the file is offered with its states, and a refresh
    /// shows its cards. A refresh takes an item away only when it knows that the card is gone or in a state the unit does not
    /// list; whatever it cannot read changes nothing that is stored.
    /// </summary>
    [TestFixture]
    public class AUnitShowsItsCardsTest : CardRepositoriesAtThePortTest
    {
        private const string ExportStarted = "LH1-1 | Export a report | bug | Implementation (Doing) | started 2026-09-21 12:30 | closed - | parent EP-7 | tags reports;pdf";

        private const string SearchDone = "LH1-2 | Search by name | Card | Done (Done) | started 2026-09-08 09:00 | closed 2026-09-15 16:00 | parent - | tags -";

        private const string ImportPlanned = "LH1-3 | Import a file | Card | Next (ToDo) | started - | closed - | parent - | tags -";

        private const string ImportStarted = "LH1-3 | Import a file | Card | Implementation (Doing) | started 2026-09-28 10:00 | closed - | parent - | tags -";

        private static readonly string[] BothWorkflowFiles =
            ["features/workflow.md = features/workflow.md (LH1)", "epics/workflow.md = epics/workflow.md (EP)"];

        private static readonly string[] AllThreeCards = [ExportStarted, SearchDone, ImportPlanned];

        private static readonly string[] OnlyTheExport = [ExportStarted];

        private CardRepository repository = null!;

        /// <summary>Why a repository can no longer be read as a whole.</summary>
        public enum WhatHappens
        {
            TheHostRefuses,
            TheWorkflowFileIsGone,
            TheUnitNamesAFileThatIsNoMarkdown,
            TheWorkflowFileIsBroken,
            TheCardsFolderIsGone,
        }

        /// <summary>What is wrong with one card while the others can be read.</summary>
        public enum WhatIsWrongWithTheCard
        {
            ItsStatusIsNotItsLastMove,
            ItsHeaderCannotBeRead,
        }

        [SetUp]
        public async Task GivenARepositoryWithThreeCards()
        {
            await GivenLighthouseRuns(withTheTrackerOffered: true);
            repository = Repositories.Add("backlog")
                .Commit(FeaturesFile, CardRepository.FeaturesWorkflow)
                .Commit("epics/workflow.md", "---\nkey: EP\nstates:\n  - { id: open, name: Open, category: doing }\nsle: { days: 30, probability: 85 }\n---\n\nOne at a time.\n")
                .Commit("epics/cards/EP-7.md", CardRepository.ACard("EP-7", "Reporting", "open", ["open 2026-08-01T08:00:00Z"]))
                .Commit("docs/workflow.md", "How we work together, in prose.\n")
                .CommitCard("LH1-1", "Export a report", "implementation",
                    ["backlog 2026-09-01T08:00:00Z", "implementation 2026-09-10T08:00:00Z", "next 2026-09-14T08:00:00Z", "implementation 2026-09-21T14:30:00+02:00"],
                    "type: bug", "labels: [reports, pdf]", "parent: EP-7")
                .CommitCard("LH1-2", "Search by name", "done",
                    ["backlog 2026-09-02T08:00:00Z", "implementation 2026-09-08T09:00:00Z", "verification 2026-09-11T09:00:00Z", "done 2026-09-15T16:00:00Z"])
                .CommitCard("LH1-3", "Import a file", "next", ["backlog 2026-09-03T08:00:00Z", "next 2026-09-04T08:00:00Z"]);
        }

        [Test]
        public async Task A_workflow_file_is_offered_as_a_board_with_its_states_in_three_groups()
        {
            var connection = await GivenAConnectionTo(repository);

            var (answer, read) = await WhenAWorkflowFileIsChosen(connection);

            var offered = read?["boards"]?["boards"]?.AsArray().Select(board => $"{board!["id"]} = {board["name"]}") ?? [answer];
            using var _ = Assert.EnterMultipleScope();
            Assert.That(offered, Is.EquivalentTo(BothWorkflowFiles),
                "WHAT: the picker does not offer exactly the workflow files. WHY: a unit is set up by choosing one, and a file without key and states is only prose. HOW: offer every workflow.md whose header has both, by path and key.");
            Assert.That(read?["board"]?["board"]?.ToJsonString(), Is.EqualTo(
                """{"dataRetrievalValue":"features/workflow.md","workItemTypes":[],"toDoStates":["Backlog","Next","Parked"],"doingStates":["Implementation","Verification"],"doneStates":["Done"]}"""),
                "WHAT: the chosen file does not fill in the unit as it should. WHY: the states and their groups are written in the file, in board order, and a retired one still names old moves. HOW: read them from the file, and give no item types because all cards count.");
        }

        [Test]
        public async Task A_refresh_shows_every_card_of_the_named_branch_with_the_dates_its_moves_give_and_leaves_out_a_state_the_unit_does_not_list()
        {
            repository.SwitchTo("kanban");
            repository.CommitCard("LH1-4", "Old idea", "parked", ["backlog 2026-09-01T08:00:00Z", "parked 2026-09-02T08:00:00Z"]);
            repository.SwitchTo("main");
            repository.Remove("features/cards/LH1-2.md");
            var unit = await GivenAUnitReading(await GivenAConnectionTo(repository, branch: "kanban"));

            var refresh = await WhenTheUnitIsRefreshed(unit);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(refresh.Succeeded, Is.True, $"WHAT: the refresh failed: {refresh.Failure}. WHY: the repository can be read. HOW: read the cards of the workflow file the unit names.");
            Assert.That(ItemsOf(unit), Is.EqualTo(AllThreeCards),
                "WHAT: the unit does not hold its cards as the files say. WHY: every metric and forecast is worked out from these items. HOW: read the branch the connection names, take started from the last move into a doing state and closed from the last move into a done state, in UTC, and leave out other states and other workflow files.");
        }

        [Test]
        public async Task A_card_that_is_gone_or_moved_to_a_state_the_unit_does_not_list_leaves_the_unit()
        {
            var unit = await GivenAUnitReading(await GivenAConnectionTo(repository));
            await GivenTheUnitWasRefreshed(unit);
            repository.Remove("features/cards/LH1-2.md")
                .CommitCard("LH1-3", "Import a file", "parked", ["backlog 2026-09-03T08:00:00Z", "next 2026-09-04T08:00:00Z", "parked 2026-09-28T10:00:00Z"]);

            await WhenTheUnitIsRefreshed(unit);

            Assert.That(ItemsOf(unit), Is.EqualTo(OnlyTheExport),
                "WHAT: the unit holds other items than the one card left for it. WHY: work that no longer exists would age for ever and spoil the forecasts. HOW: after a complete read, remove what is gone and what is in a state the unit does not list, and nothing else.");
        }

        [TestCase(WhatHappens.TheHostRefuses, "The repository was not found, or the token has no access to it.")]
        [TestCase(WhatHappens.TheWorkflowFileIsGone, "There is no file features/workflow.md on the default branch of this repository.")]
        [TestCase(WhatHappens.TheUnitNamesAFileThatIsNoMarkdown, "src/app.cs is not a workflow file. A workflow file is called workflow.md, and its header has `key` and `states`.")]
        [TestCase(WhatHappens.TheWorkflowFileIsBroken, "features/workflow.md cannot be used: state 'next' has no category.")]
        [TestCase(WhatHappens.TheCardsFolderIsGone, "No cards were found in 'features/cards', the folder named in features/workflow.md.")]
        public async Task A_refresh_that_cannot_read_the_repository_as_a_whole_fails_and_changes_no_item(WhatHappens happens, string reason)
        {
            var unit = await GivenAUnitReading(await GivenAConnectionTo(repository));
            await GivenTheUnitWasRefreshed(unit);
            await GivenThisHappens(happens, unit);

            var refresh = await WhenTheUnitIsRefreshed(unit);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(refresh.Succeeded, Is.False, "WHAT: the refresh history shows a success. WHY: the user would trust data that is not up to date. HOW: let the refresh fail when the repository was not read as a whole.");
            Assert.That(ItemsOf(unit), Is.EqualTo(AllThreeCards),
                "WHAT: a failed read changed the stored items. WHY: a removed item loses its history and its place in a Delivery, and nothing says that the cards are gone. HOW: store and remove nothing unless the whole read succeeded.");
            Assert.That(EverythingLogged, Has.Some.Contains(reason), "WHAT: the reason is not told in the confirmed words. WHY: the operator has to know what to repair. HOW: fail the read with this sentence.");
        }

        [TestCase(WhatIsWrongWithTheCard.ItsStatusIsNotItsLastMove, new[] { ExportStarted, ImportStarted }, TestName = "A card with a wrong status keeps its item, and a card that is gone still leaves the unit")]
        [TestCase(WhatIsWrongWithTheCard.ItsHeaderCannotBeRead, new[] { ExportStarted, SearchDone, ImportStarted }, TestName = "While nobody can say which card a file holds, no item leaves the unit")]
        public async Task A_card_that_cannot_be_read_keeps_its_item_and_the_other_cards_still_change(WhatIsWrongWithTheCard wrong, string[] expected)
        {
            var unit = await GivenAUnitReading(await GivenAConnectionTo(repository));
            await GivenTheUnitWasRefreshed(unit);
            repository.Commit("features/cards/LH1-1.md", wrong == WhatIsWrongWithTheCard.ItsHeaderCannotBeRead
                    ? "---\nid: [LH1-1\ntitle: Export a report\n---\n"
                    : CardRepository.ACard("LH1-1", "Export a report", "done", ["backlog 2026-09-01T08:00:00Z"]))
                .Remove("features/cards/LH1-2.md")
                .CommitCard("LH1-3", "Import a file", "implementation", ["backlog 2026-09-03T08:00:00Z", "next 2026-09-04T08:00:00Z", "implementation 2026-09-28T10:00:00Z"]);

            await WhenTheUnitIsRefreshed(unit);

            Assert.That(ItemsOf(unit), Is.EqualTo(expected),
                "WHAT: one card with a mistake changed the wrong items. WHY: a typing error must not delete an item with its history, nor stop the other cards. HOW: keep the item of a card that cannot be read, and remove nothing while the ID of any card is not known.");
        }

        private async Task GivenThisHappens(WhatHappens happens, int unit)
        {
            switch (happens)
            {
                case WhatHappens.TheHostRefuses:
                    Repositories.RefusesEverything = true;
                    break;
                case WhatHappens.TheWorkflowFileIsGone:
                    repository.Remove(FeaturesFile);
                    break;
                case WhatHappens.TheUnitNamesAFileThatIsNoMarkdown:
                    await Seed(context => context.Set<Team>().Single(one => one.Id == unit).DataRetrievalValue = "src/app.cs");
                    break;
                case WhatHappens.TheWorkflowFileIsBroken:
                    repository.Commit(FeaturesFile, CardRepository.FeaturesWorkflow.Replace("name: Next, category: todo", "name: Next", StringComparison.Ordinal));
                    break;
                default:
                    repository.Remove("features/cards");
                    break;
            }
        }
    }
}
