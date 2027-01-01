namespace Lighthouse.Backend.Tests.Acceptance.KanbanAsCode
{
    /// <summary>
    /// Cards often share a repository with code and pictures. Lighthouse downloads only the cards, and downloads them again only
    /// when there is a newer commit. Each scenario looks at what the git server sent and at the items the unit then shows.
    /// </summary>
    [TestFixture]
    public class OnlyTheCardsAreDownloadedTest : CardRepositoriesAtThePortTest
    {
        private const int PictureInBytes = 300_000;

        private const string ExportPlanned = "LH1-1 | Export a report | Card | Backlog (ToDo) | started - | closed - | parent - | tags -";

        private const string SearchStarted = "LH1-2 | Search by name | Card | Implementation (Doing) | started 2026-09-08 09:00 | closed - | parent - | tags -";

        private const string SearchDone = "LH1-2 | Search by name | Card | Done (Done) | started 2026-09-08 09:00 | closed 2026-09-15 16:00 | parent - | tags -";

        private static readonly string[] BothCards = [ExportPlanned, SearchStarted];

        private static readonly string[] BothCardsAfterThePush = [ExportPlanned, SearchDone];

        private static readonly bool[] OneQuestionAndNoDownload = [false];

        private CardRepository repository = null!;

        [SetUp]
        public async Task GivenCardsBesideALargePicture()
        {
            await GivenLighthouseRuns(withTheTrackerOffered: true);
            repository = ARepositoryWithALargePictureOn(Repositories);
        }

        [Test]
        public async Task A_unit_is_set_up_and_refreshed_without_downloading_the_picture()
        {
            var connection = await GivenAConnectionTo(repository);

            var (answer, read) = await WhenAWorkflowFileIsChosen(connection);
            var chosen = read?["board"]?["board"]?["dataRetrievalValue"]?.GetValue<string>() ?? answer;
            var unit = await GivenAUnitReading(connection, chosen);
            await WhenTheUnitIsRefreshed(unit);

            using var _ = Assert.EnterMultipleScope();
            ThenTheUnitShows(unit, BothCards);
            Assert.That(BytesSentBy(Repositories), Is.LessThan(PictureInBytes / 10),
                "WHAT: the git server sent far more than the cards. WHY: a repository that also holds code and pictures would take long to read, for files nobody needs. HOW: ask for the folders without the files, and then only for the Markdown files.");
        }

        [Test]
        public async Task A_second_unit_of_the_same_repository_asks_only_whether_there_is_a_newer_commit()
        {
            var connection = await GivenAConnectionTo(repository);
            await GivenTheUnitWasRefreshed(await GivenAUnitReading(connection));
            var second = await GivenAUnitReading(connection, number: 42);
            Repositories.ForgetTheAnswers();

            await WhenTheUnitIsRefreshed(second);

            using var _ = Assert.EnterMultipleScope();
            ThenTheUnitShows(second, BothCards);
            ThenOnlyTheNewestCommitWasAsked();
        }

        [Test]
        public async Task A_changed_card_is_shown_after_the_push_with_one_new_download()
        {
            var unit = await GivenAUnitReading(await GivenAConnectionTo(repository));
            await GivenTheUnitWasRefreshed(unit);
            var firstDownload = DownloadsFrom(Repositories);
            repository.CommitCard("LH1-2", "Search by name", "done", ["implementation 2026-09-08T09:00:00Z", "done 2026-09-15T16:00:00Z"]);
            Repositories.ForgetTheAnswers();

            await WhenTheUnitIsRefreshed(unit);

            using var _ = Assert.EnterMultipleScope();
            ThenTheUnitShows(unit, BothCardsAfterThePush);
            Assert.That(DownloadsFrom(Repositories), Is.EqualTo(firstDownload),
                "WHAT: reading the new commit did not take the same requests as the one download before it. WHY: a pushed card must be seen at the next refresh, and a commit is downloaded once, however often it is read. HOW: download when the server names a commit that was not read yet, and only then.");
        }

        [Test]
        public async Task Cards_that_are_still_kept_are_not_used_once_the_server_refuses_access()
        {
            var unit = await GivenAUnitReading(await GivenAConnectionTo(repository));
            await GivenTheUnitWasRefreshed(unit);
            await GivenItsCardsAreStillKept(unit);
            Repositories.RefusesEverything = true;

            var refresh = await WhenTheUnitIsRefreshed(unit);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(refresh.Succeeded, Is.False, "WHAT: the refresh succeeded although the server refused access. WHY: whoever may no longer read a repository would go on getting its cards. HOW: use what is kept only after the server named its commit to this connection in this very read.");
            Assert.That(EverythingLogged, Has.Some.Contains("The repository was not found, or the token has no access to it."), "WHAT: the reason is not told in the confirmed words. WHY: the operator has to know what to repair. HOW: fail the read with this sentence.");
            ThenTheUnitShows(unit, BothCards);
        }

        [Test]
        public async Task A_server_that_cannot_leave_files_out_is_asked_for_everything_and_the_same_cards_appear()
        {
            await GivenTheUnitWasRefreshed(await GivenAUnitReading(await GivenAConnectionTo(repository)));
            using var olderServer = GitHost.Start(canLeaveFilesOut: false);
            var sameCommitThere = ARepositoryWithALargePictureOn(olderServer);
            Assert.That(sameCommitThere.NewestCommit, Is.EqualTo(repository.NewestCommit), "Both servers must hold the same commit, or nothing that is kept could be mixed up.");
            var unit = await GivenAUnitReading(await GivenAConnectionTo(sameCommitThere), number: 42);

            await WhenTheUnitIsRefreshed(unit);

            using var _ = Assert.EnterMultipleScope();
            ThenTheUnitShows(unit, BothCards);
            Assert.That(BytesSentBy(olderServer), Is.GreaterThan(PictureInBytes),
                "WHAT: this server was not asked for its files. WHY: it can only send everything, and cards read from another server say nothing about what this one lets us see. HOW: find what is kept by the address and the commit, and ask a server that cannot leave files out for the whole commit.");
        }

        private static CardRepository ARepositoryWithALargePictureOn(GitHost server)
        {
            // Noise does not get smaller when it is packed, as a picture does not.
            var picture = new byte[PictureInBytes];
            new Random(1).NextBytes(picture);
            return server.Add("backlog")
                .Commit("design/start-page.png", picture)
                .CommitABoardOfFeatures()
                .CommitCard("LH1-2", "Search by name", "implementation", ["implementation 2026-09-08T09:00:00Z"]);
        }

        private async Task GivenItsCardsAreStillKept(int unit)
        {
            Repositories.ForgetTheAnswers();
            await GivenTheUnitWasRefreshed(unit);
            ThenOnlyTheNewestCommitWasAsked();
        }

        private void ThenOnlyTheNewestCommitWasAsked()
            => Assert.That(Repositories.Answers.Select(answer => answer.IsDownload).ToArray(), Is.EqualTo(OneQuestionAndNoDownload),
                "WHAT: reading a commit that was just read took another number of questions than one, or a download (true). WHY: several units often read the same repository, and each would wait for the same files again. HOW: ask for the newest commit, and use what is kept of it.");

        private void ThenTheUnitShows(int unit, string[] cards)
            => Assert.That(ItemsOf(unit), Is.EqualTo(cards),
                "WHAT: the unit does not show its cards as they are in the newest commit. WHY: every metric and forecast is worked out from these items. HOW: read every card of the chosen workflow file, whatever the server can leave out.");

        private static int DownloadsFrom(GitHost server) => server.Answers.Count(answer => answer.IsDownload);

        private static long BytesSentBy(GitHost server) => server.Answers.Sum(answer => answer.Bytes);
    }
}
