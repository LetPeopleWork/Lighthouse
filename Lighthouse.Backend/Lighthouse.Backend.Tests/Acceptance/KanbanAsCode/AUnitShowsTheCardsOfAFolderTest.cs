using System.Security.Claims;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Acceptance.KanbanAsCode
{
    /// <summary>
    /// A System Admin allows a folder of the machine Lighthouse runs on, connects a folder inside it, and a unit shows the cards
    /// as the files are now. The folder is a real one without git. Whatever cannot be read is named and changes nothing that is
    /// stored.
    /// </summary>
    [TestFixture]
    public class AUnitShowsTheCardsOfAFolderTest : CardRepositoriesAtThePortTest
    {
        private const string AllowedFoldersQuestion = "query AllowedCardFolders { allowedCardFolders }";

        private const string AddFolder = "mutation AddAllowedCardFolder($folder: String!) { addAllowedCardFolder(folder: $folder) { folders refusal { message } } }";

        private const string RemoveFolder = "mutation RemoveAllowedCardFolder($folder: String!) { removeAllowedCardFolder(folder: $folder) { folders refusal { message } } }";

        private const string NotAFullPath = "Enter the full path of the folder, for example /storage/repos.";

        private const string ExportStarted = "LH1-1 | Export a report | bug | Implementation (Doing) | started 2026-09-10 08:00 | closed - | parent EP-7 | tags reports;pdf";

        private const string ExportDone = "LH1-1 | Export a report | bug | Done (Done) | started 2026-09-10 08:00 | closed 2026-09-21 12:30 | parent EP-7 | tags reports;pdf";

        private const string ImportPlanned = "LH1-3 | Import a file | Card | Next (ToDo) | started - | closed - | parent - | tags -";

        private const string SearchPlanned = "LH1-4 | Search by name | Card | Backlog (ToDo) | started - | closed - | parent - | tags -";

        private static readonly string[] BothCards = [ExportStarted, ImportPlanned];

        private static readonly string[] TheOnlyWorkflow = ["features/workflow.md = features/workflow.md (LH1)"];

        private FolderOnDisk disk = null!;

        public enum WhatIsAsked
        {
            TheList,
            OneMore,
            OneLess,
        }

        private string Repos => disk.At("repos");

        private string Backlog => disk.At("repos/backlog");

        [SetUp]
        public async Task GivenAFolderWithTwoCardsInsideAFolderOfRepositories()
        {
            disk = new FolderOnDisk()
                .Write("repos/backlog/features/workflow.md", CardRepository.FeaturesWorkflow)
                .Write("repos/backlog/features/cards/LH1-1.md", TheExport("implementation", "backlog 2026-09-01T08:00:00Z", "implementation 2026-09-10T08:00:00Z"))
                .Write("repos/backlog/features/cards/LH1-3.md", CardRepository.ACard("LH1-3", "Import a file", "next", ["next 2026-09-04T08:00:00Z"]))
                .Write("outside/backlog/features/workflow.md", CardRepository.FeaturesWorkflow)
                .Write("outside/backlog/features/cards/LH1-9.md", CardRepository.ACard("LH1-9", "Not for everyone", "next", ["next 2026-09-04T08:00:00Z"]));
            await GivenLighthouseRuns(withTheTrackerOffered: true);
        }

        [TearDown]
        public void RemoveTheFolder() => disk.Dispose();

        // --- From the allowed folder to the items ---

        [Test]
        public async Task A_folder_inside_an_allowed_one_is_connected_and_its_unit_shows_the_cards()
        {
            await GivenAnAllowedFolder(Repos);
            var connection = await GivenAConnectionToTheFolder(Backlog);
            var (answer, read) = await WhenAWorkflowFileIsChosen(connection);
            var unit = await GivenAUnitReading(connection);

            var refresh = await WhenTheUnitIsRefreshed(unit);

            var offered = read?["boards"]?["boards"]?.AsArray().Select(board => $"{board!["id"]} = {board["name"]}") ?? [answer];
            using var _ = Assert.EnterMultipleScope();
            Assert.That(offered, Is.EqualTo(TheOnlyWorkflow), "WHAT: the picker does not offer the workflow file of the folder. WHY: a unit is set up by choosing one. HOW: read the folder the way a repository is read, with paths that start at the connected folder.");
            Assert.That(refresh.Succeeded, Is.True, $"WHAT: the refresh failed: {refresh.Failure}. WHY: the folder can be read, and it needs no git for that. HOW: read the files as they are.");
            Assert.That(ItemsOf(unit), Is.EqualTo(BothCards), "WHAT: the unit does not hold its cards as the files say. WHY: every metric and forecast is worked out from these items. HOW: hand the files of the folder to the card handling that https uses.");
        }

        private static IEnumerable<TestCaseData> ChangesNobodyCommitted()
        {
            yield return new TestCaseData(
                    (Action<FolderOnDisk>)(folder => folder.Write("repos/backlog/features/cards/LH1-1.md", TheExport("done", "backlog 2026-09-01T08:00:00Z", "implementation 2026-09-10T08:00:00Z", "done 2026-09-21T14:30:00+02:00"))),
                    (string[])[ExportDone, ImportPlanned])
                .SetArgDisplayNames("a card is edited");
            yield return new TestCaseData(
                    (Action<FolderOnDisk>)(folder => folder.Write("repos/backlog/features/cards/LH1-4.md", CardRepository.ACard("LH1-4", "Search by name", "backlog", ["backlog 2026-09-22T08:00:00Z"]))),
                    (string[])[ExportStarted, ImportPlanned, SearchPlanned])
                .SetArgDisplayNames("a card is new");
            yield return new TestCaseData(
                    (Action<FolderOnDisk>)(folder => folder.Delete("repos/backlog/features/cards/LH1-3.md")),
                    (string[])[ExportStarted])
                .SetArgDisplayNames("a card is deleted");
        }

        [TestCaseSource(nameof(ChangesNobodyCommitted))]
        public async Task A_change_shows_at_the_next_refresh_without_a_commit(Action<FolderOnDisk> change, string[] expected)
        {
            var unit = await GivenAUnitThatShowsTheFolder();
            change(disk);

            await WhenTheUnitIsRefreshed(unit);

            Assert.That(ItemsOf(unit), Is.EqualTo(expected), "WHAT: the unit does not show the files as they are now. WHY: cards are edited in this folder, and people expect to see that without a commit. HOW: read the files at every refresh, and keep nothing of the read before.");
        }

        [Test]
        public async Task The_same_files_give_the_same_items_from_a_folder_as_over_https()
        {
            var files = new Dictionary<string, string>
            {
                ["workflow.md"] = CardRepository.FeaturesWorkflow.Replace("sle:", "sources:\n  - { branch: kanban }\n  - { paths: [ideas] }\nsle:", StringComparison.Ordinal),
                ["cards/LH1-2.md"] = "---\nid: LH1-2\ntitle: Share a report\nstatus: done\ntransitions:\n  - { to: backlog, at: 2026-09-01T08:00:00Z }\n---\n",
                ["cards/.hidden.md"] = CardRepository.ACard("LH1-4", "Search by name", "backlog", ["backlog 2026-09-22T08:00:00Z"]),
                ["cards/LH1-5.md"] = CardRepository.ACard("LH1-5", "Sort a list", "next", ["next 2026-09-04T08:00:00Z"]),
                ["cards/LH1-5-again.md"] = CardRepository.ACard("LH1-5", "Filter a list", "next", ["next 2026-09-04T08:00:00Z"]),
                ["ideas/LH1-6.md"] = CardRepository.ACard("LH1-6", "Print a chart", "next", ["next 2026-09-05T08:00:00Z"]),
            };
            var repository = Repositories.Add("backlog");
            repository.Commit("README.md", "Only code here.");
            repository.SwitchTo("kanban");
            repository.CommitABoardOfFeatures();
            foreach (var (path, text) in files)
            {
                repository.Commit($"features/{path}", text);
                disk.Write($"repos/same/features/{path}", text);
            }

            disk.Write("repos/same/features/cards/LH1-1.md", CardRepository.ACard("LH1-1", "Export a report", "backlog", ["backlog 2026-09-01T08:00:00Z"]));
            await GivenAnAllowedFolder(Repos);
            var overHttps = await GivenAUnitReading(await GivenAConnectionTo(repository, branch: "kanban"));
            var fromTheFolder = await GivenAUnitReading(await GivenAConnectionToTheFolder(disk.At("repos/same")), number: 42);
            await GivenTheUnitWasRefreshed(overHttps);

            await WhenTheUnitIsRefreshed(fromTheFolder);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(ItemsOf(fromTheFolder), Is.EqualTo(ItemsOf(overHttps)).And.Length.EqualTo(3), "WHAT: the folder gives other items than the repository with the same files. WHY: a team that moves from one to the other must keep its numbers. HOW: read hidden files too, and let both ways meet before the cards are judged. A folder has no branch, so a branch named in the workflow file says nothing there.");
            Assert.That(WhatCouldNotBeReadIn(fromTheFolder), Is.EqualTo(WhatCouldNotBeReadIn(overHttps)).And.Some.Contains("LH1-2").And.Some.Contains("LH1-5"), "WHAT: the refresh history names other cards than for the repository. WHY: the same mistake needs the same hint. HOW: judge the cards in one place.");
        }

        // --- What cannot be used, said when it is entered ---

        private static IEnumerable<TestCaseData> FoldersThatCannotBeConnected()
        {
            yield return NotConnected("no full path", _ => "repos/backlog", _ => [NotAFullPath]);
            yield return NotConnected("not there", folder => folder.At("repos/nowhere"), folder => [NoSuchFolder(folder.At("repos/nowhere"))]);
            yield return NotConnected("no right to read", folder => folder.TakeTheRightAway("repos/backlog"), folder => [NoRight(folder.At("repos/backlog"))]);
            yield return NotConnected("beside the allowed one, with the same beginning", folder => folder.Write("repos-old/features/workflow.md", CardRepository.FeaturesWorkflow).At("repos-old"), folder => [NotAllowed(folder.At("repos-old"))]);
            yield return NotConnected("out of the allowed one again", ThroughTheAllowedFolder, folder => [NotAllowed(folder.At("outside/backlog")), NotAllowed(ThroughTheAllowedFolder(folder))]);
            yield return NotConnected("behind a link", folder => Path.Combine(folder.AddLink("repos/shortcut", "outside"), "backlog"), folder => [ALink(folder.At("repos/shortcut"))]);
            yield return NotConnected("without a workflow file", folder => folder.Write("repos/notes/README.md", "Welcome.").At("repos/notes"), _ => ["No workflow file found in this folder."]);
        }

        [TestCaseSource(nameof(FoldersThatCannotBeConnected))]
        public async Task A_folder_that_cannot_be_used_is_refused_with_the_reason_when_the_connection_is_checked(Func<FolderOnDisk, string> entered, Func<FolderOnDisk, string[]> oneOfTheseReasons)
        {
            await GivenAnAllowedFolder(Repos);

            var verdict = await WhenANewConnectionIsChecked(await TheWayInThroughAFolder(), entered(disk));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(verdict.Code, Is.Not.EqualTo("valid"), "WHAT: the check accepted a folder no card may or can be read from. WHY: the admin would find out only when a unit stays empty, or a file would be read that nobody allowed. HOW: refuse it.");
            Assert.That(oneOfTheseReasons(disk), Does.Contain(verdict.Message), "WHAT: the refusal does not say the confirmed sentence. WHY: the admin has to know what to change. HOW: answer the sentence for this reason, never a general or technical one.");
        }

        private static IEnumerable<TestCaseData> FoldersThatCannotBeAllowed()
        {
            yield return NotConnected("no full path", _ => "repos", _ => [NotAFullPath]);
            yield return NotConnected("not there", folder => folder.At("nowhere"), folder => [NoSuchFolder(folder.At("nowhere"))]);
            yield return NotConnected("no right to read", folder => folder.TakeTheRightAway("outside"), folder => [NoRight(folder.At("outside"))]);
        }

        [TestCaseSource(nameof(FoldersThatCannotBeAllowed))]
        public async Task A_folder_that_cannot_be_read_is_not_allowed_and_the_list_stays(Func<FolderOnDisk, string> entered, Func<FolderOnDisk, string[]> reason)
        {
            await GivenAnAllowedFolder(Repos);

            var answer = await WhenAFolderIsAllowed(entered(disk));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(answer.Refusal, Is.EqualTo(reason(disk).Single()), $"WHAT: adding the folder does not answer the confirmed sentence but {answer.Whole}. WHY: a typing error must show at once, not at the first refresh. HOW: look at the folder before it is stored, and answer why it cannot be read.");
            Assert.That(await TheListOf(Alex), Is.EqualTo(new[] { Repos }), "WHAT: the list is another one after a refused entry. WHY: refused means nothing is stored. HOW: store only what can be read.");
        }

        [Test]
        public async Task An_allowed_folder_may_itself_be_a_link()
        {
            var link = disk.AddLink("shortcut", "repos");
            await GivenAnAllowedFolder(link);

            var verdict = await WhenANewConnectionIsChecked(await TheWayInThroughAFolder(), Path.Combine(link, "backlog"));

            Assert.That(verdict.Code, Is.EqualTo("valid"), $"WHAT: a folder inside an allowed link was refused: {verdict.Message}. WHY: the admin allowed exactly this link, for example to a mounted drive. HOW: look for links only below the allowed folder.");
        }

        // --- Who allows folders, and how the list changes ---

        [TestCase(WhatIsAsked.TheList)]
        [TestCase(WhatIsAsked.OneMore)]
        [TestCase(WhatIsAsked.OneLess)]
        public async Task Only_a_System_Admin_reads_or_changes_the_allowed_folders(WhatIsAsked what)
        {
            await GivenAnAllowedFolder(Repos);

            var answer = what switch
            {
                WhatIsAsked.TheList => await WhenAsked(Ines, AllowedFoldersQuestion),
                WhatIsAsked.OneMore => await WhenAsked(Ines, AddFolder, TheFolder(disk.At("outside"))),
                _ => await WhenAsked(Ines, RemoveFolder, TheFolder(Repos)),
            };

            using var _ = Assert.EnterMultipleScope();
            Assert.That(RefusalIn(answer), Is.EqualTo("not-allowed"), "WHAT: somebody who is no System Admin was not refused. WHY: the list decides which files of the machine Lighthouse reads, and its paths tell how the machine is set up. HOW: ask for the right of a System Admin on the question and on both changes.");
            Assert.That(answer, Does.Not.Contain("repos"), "WHAT: the refusal names a folder. WHY: the paths are for System Admins. HOW: answer nothing but the refusal.");
            Assert.That(await TheListOf(Alex), Is.EqualTo(new[] { Repos }), "WHAT: the list was changed. WHY: the person was refused. HOW: judge the right before anything is stored.");
        }

        [Test]
        public async Task A_folder_whose_drive_is_gone_does_not_stop_another_one_from_being_allowed()
        {
            await GivenAnAllowedFolder(disk.At("outside"));
            disk.Delete("outside");

            var answer = await WhenAFolderIsAllowed(Repos);

            Assert.That(answer.Folders, Is.EqualTo(new[] { disk.At("outside"), Repos }), $"WHAT: the second folder was not added behind the first: {answer.Whole}. WHY: a drive that is offline must not block other changes, and its entry has to stay for when it is back. HOW: look only at the new folder.");
        }

        // --- What cannot be read at a refresh changes nothing ---

        private static IEnumerable<TestCaseData> WhatCanHappenToTheFolder()
        {
            yield return Happens("the folder is gone", folder => folder.Delete("repos/backlog"), folder => NoSuchFolder(folder.At("repos/backlog")));
            yield return Happens("the right to read is gone", folder => folder.TakeTheRightAway("repos/backlog"), folder => NoRight(folder.At("repos/backlog")));
            yield return Happens("a link is in its place", folder => folder.Delete("repos/backlog").AddLink("repos/backlog", "outside/backlog"), folder => ALink(folder.At("repos/backlog")));
            yield return Happens("the workflow file is gone", folder => folder.Delete("repos/backlog/features/workflow.md"), _ => "There is no file features/workflow.md in this folder.");
        }

        [TestCaseSource(nameof(WhatCanHappenToTheFolder))]
        public async Task A_refresh_that_cannot_read_the_folder_fails_with_the_reason_and_changes_no_item(Action<FolderOnDisk> happens, Func<FolderOnDisk, string> reason)
        {
            var unit = await GivenAUnitThatShowsTheFolder();
            happens(disk);

            var refresh = await WhenTheUnitIsRefreshed(unit);

            ThenTheRefreshFailedAndTheItemsStayed(refresh, unit, reason(disk));
        }

        [Test]
        public async Task Removing_an_allowed_folder_asks_nothing_and_the_next_refresh_of_its_unit_says_that_it_is_not_allowed()
        {
            var unit = await GivenAUnitThatShowsTheFolder();
            var removed = AnswerIn(await WhenAsked(Alex, RemoveFolder, TheFolder(Repos)), "removeAllowedCardFolder");

            var refresh = await WhenTheUnitIsRefreshed(unit);

            Assert.That((removed.Folders?.Length, removed.Refusal), Is.EqualTo((0, (string?)null)), $"WHAT: removing the folder did not answer the empty list: {removed.Whole}. WHY: removing is possible without a question, also while a connection uses the folder. HOW: take the entry out and answer the list.");
            ThenTheRefreshFailedAndTheItemsStayed(refresh, unit, NotAllowed(Backlog));
        }

        private static IEnumerable<TestCaseData> CardsThatCannotBeOpened()
        {
            yield return new TestCaseData((Action<FolderOnDisk>)(folder => folder.MakeUnopenable("repos/backlog/features/cards/LH1-3.md"))).SetArgDisplayNames("the file cannot be opened");
            yield return new TestCaseData((Action<FolderOnDisk>)(folder => folder.Delete("repos/backlog/features/cards/LH1-3.md").AddLink("repos/backlog/features/cards/LH1-3.md", "outside/backlog/features/cards/LH1-9.md"))).SetArgDisplayNames("the file is a link to a card outside");
        }

        [TestCaseSource(nameof(CardsThatCannotBeOpened))]
        public async Task A_card_that_cannot_be_opened_keeps_its_item_and_the_other_cards_still_change(Action<FolderOnDisk> happens)
        {
            var unit = await GivenAUnitThatShowsTheFolder();
            happens(disk);
            disk.Write("repos/backlog/features/cards/LH1-1.md", TheExport("done", "backlog 2026-09-01T08:00:00Z", "implementation 2026-09-10T08:00:00Z", "done 2026-09-21T14:30:00+02:00"));

            await WhenTheUnitIsRefreshed(unit);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(ItemsOf(unit), Is.EqualTo(new[] { ExportDone, ImportPlanned }), "WHAT: a file that could not be opened changed the wrong items. WHY: a program that holds a file for a moment must not delete an item with its history, and a link must not bring in a card from outside. HOW: report the file as a card that cannot be read.");
            Assert.That(WhatCouldNotBeReadIn(unit), Has.Some.Contains("LH1-3"), "WHAT: the refresh history does not name the file. WHY: its item is out of date, and nobody would know. HOW: report it like a card with a broken header.");
        }

        // --- Nothing in the folder changes ---

        [Test]
        public async Task A_check_the_picker_and_a_refresh_leave_every_file_as_it_was()
        {
            await GivenAnAllowedFolder(Repos);
            var before = disk.Everything();

            var connection = await GivenAConnectionToTheFolder(Backlog);
            await WhenANewConnectionIsChecked(await TheWayInThroughAFolder(), Backlog);
            await WhenAWorkflowFileIsChosen(connection);
            await GivenTheUnitWasRefreshed(await GivenAUnitReading(connection));

            Assert.That(disk.Everything(), Is.EqualTo(before), "WHAT: a file or folder is new, gone or changed. WHY: the folder belongs to the people who work in it, often with work that is not committed. HOW: open files for reading only, and never write, lock or move anything.");
        }

        // --- Given ---

        private async Task GivenAnAllowedFolder(string folder)
        {
            var answer = await WhenAFolderIsAllowed(folder);
            Assert.That(answer.Folders ?? [], Does.Contain(folder), $"WHAT: a System Admin could not allow a folder that can be read: {answer.Whole}. WHY: Lighthouse reads no folder that nobody allowed, so nothing else works without this. HOW: store the folder and answer the list.");
        }

        private async Task<int> GivenAUnitThatShowsTheFolder()
        {
            await GivenAnAllowedFolder(Repos);
            var unit = await GivenAUnitReading(await GivenAConnectionToTheFolder(Backlog));
            await GivenTheUnitWasRefreshed(unit);
            Assert.That(ItemsOf(unit), Is.EqualTo(BothCards), "The first refresh of the unit, which sets the scene, did not store its two cards.");
            return unit;
        }

        private async Task<int> GivenAConnectionToTheFolder(string folder) => await GivenAConnectionThrough(await TheWayInThroughAFolder(), folder);

        private static string TheExport(string status, params string[] moves)
            => CardRepository.ACard("LH1-1", "Export a report", status, moves, "type: bug", "labels: [reports, pdf]", "parent: EP-7");

        private static string ThroughTheAllowedFolder(FolderOnDisk folder) => Path.Combine(folder.At("repos"), "..", "outside", "backlog");

        private static TestCaseData NotConnected(string name, Func<FolderOnDisk, string> entered, Func<FolderOnDisk, string[]> reasons) => new TestCaseData(entered, reasons).SetArgDisplayNames(name);

        private static TestCaseData Happens(string name, Action<FolderOnDisk> happens, Func<FolderOnDisk, string> reason) => new TestCaseData(happens, reason).SetArgDisplayNames(name);

        // --- When ---

        private async Task<FoldersAnswer> WhenAFolderIsAllowed(string folder) => AnswerIn(await WhenAsked(Alex, AddFolder, TheFolder(folder)), "addAllowedCardFolder");

        // --- Then ---

        private void ThenTheRefreshFailedAndTheItemsStayed(Refresh refresh, int unit, string reason)
        {
            using var _ = Assert.EnterMultipleScope();
            Assert.That(refresh.Succeeded, Is.False, "WHAT: the refresh history shows a success. WHY: the user would trust data that is not up to date. HOW: let the refresh fail when the folder was not read as a whole.");
            Assert.That(ItemsOf(unit), Is.EqualTo(BothCards), "WHAT: a failed read changed the stored items. WHY: a removed item loses its history, and nothing says that the cards are gone. HOW: store and remove nothing unless the whole read succeeded.");
            Assert.That(EverythingLogged, Has.Some.Contains(reason), $"WHAT: the reason '{reason}' is not told. WHY: the operator has to know what to repair. HOW: judge the folder again at every read, and fail with this sentence.");
        }

        // --- Reading ---

        private async Task<string[]> TheListOf(ClaimsPrincipal who)
        {
            var answer = await WhenAsked(who, AllowedFoldersQuestion);
            return JsonNode.Parse(answer)?["data"]?["allowedCardFolders"] is JsonArray folders ? TextsOf(folders) : [answer];
        }

        /// <summary>Every card the newest refresh of a unit could not read, with its reason, as the refresh history tells it.</summary>
        private string[] WhatCouldNotBeReadIn(int unit)
            => Read(context => context.RefreshLogs.Where(row => row.EntityId == unit).OrderBy(row => row.Id).AsEnumerable()
                .Last().Findings?.SelectMany(finding => finding.Seen).ToArray() ?? []);

        private static FoldersAnswer AnswerIn(string answer, string change)
        {
            var changed = JsonNode.Parse(answer)?["data"]?[change];
            return new FoldersAnswer(changed?["folders"] is JsonArray folders ? TextsOf(folders) : null, changed?["refusal"]?["message"]?.GetValue<string>(), answer);
        }

        private static string[] TextsOf(JsonArray texts) => [.. texts.Select(text => text!.GetValue<string>())];

        private static Dictionary<string, object?> TheFolder(string folder) => new() { ["folder"] = folder };

        private static string NoSuchFolder(string folder) => $"There is no folder '{folder}'. If Lighthouse runs in Docker, enter the path inside the container.";

        private static string NoRight(string folder) => $"Lighthouse has no right to read the folder '{folder}'.";

        private static string NotAllowed(string folder) => $"Lighthouse may not read the folder '{folder}'. A System Admin can allow it under Settings › System › Connections.";

        private static string ALink(string folder) => $"The folder '{folder}' is a link. Allow the folder it leads to instead.";

        /// <summary>What adding or removing a folder answers: the list afterwards, and the reason when it was refused.</summary>
        private sealed record FoldersAnswer(string[]? Folders, string? Refusal, string Whole);
    }
}
