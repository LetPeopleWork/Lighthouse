using System.Text;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// What is asked of which server. The repository holds a card in two places, a workflow file and a picture; each scenario
    /// writes down the questions and ends with the same three Markdown files.
    /// </summary>
    [TestFixture]
    public class CommitDownloadTest
    {
        private const string AllFiveHosts = "side-band-64k shallow filter";

        private const string TheEnd = "00000009done\n";

        private ScriptedServer server = null!;

        [SetUp]
        public void StartTheServer() => server = new ScriptedServer();

        [TearDown]
        public void StopTheServer() => server.Dispose();

        [TestCase("sha1", "")]
        [TestCase("sha256", " object-format=sha256")]
        public async Task AServerThatCanLeaveFilesOut_IsAskedForTheFoldersAndThenForTheMarkdownFilesOnly(string format, string otherFormat)
        {
            var made = new Made(ObjectFormat.Named(format));
            server.ThenSends(made.OnlyFolders, made.HistoryEnds + "0008NAK\n").ThenSends(made.OnlyMarkdownFiles);

            await AssertTheMarkdownFilesCome(made, AllFiveHosts + otherFormat);

            Assert.That(server.Questions, Is.EqualTo((string[])
            [
                Want(made.Commit, $" side-band-64k filter{otherFormat}") + "000ddeepen 1\n0015filter blob:none\n" + TheEnd,
                Want(made.Card, $" side-band-64k{otherFormat}") + Want(made.Workflow) + TheEnd,
            ]));
        }

        // Azure DevOps offers exactly this, and answers 400 to a question that does not say multi_ack.
        [Test]
        public async Task AServerThatOffersSeveralAnswers_IsToldThatWeUnderstandThem()
        {
            var made = new Made();
            server.ThenSends(made.OnlyFolders, made.HistoryEnds + "0008NAK\n").ThenSends(made.OnlyMarkdownFiles);

            await AssertTheMarkdownFilesCome(made, "multi_ack thin-pack side-band side-band-64k no-progress multi_ack_detailed no-done shallow allow-tip-sha1-in-want filter symref=HEAD:refs/heads/main");

            Assert.That(server.Questions, Is.EqualTo((string[])
            [
                Want(made.Commit, " multi_ack side-band-64k filter") + "000ddeepen 1\n0015filter blob:none\n" + TheEnd,
                Want(made.Card, " multi_ack side-band-64k") + Want(made.Workflow) + TheEnd,
            ]));
        }

        [Test]
        public async Task AServerThatCannotLeaveTheHistoryOut_SendsTheFoldersOfAllOfIt()
        {
            var made = new Made();
            server.ThenSends(made.OnlyFolders).ThenSends(made.OnlyMarkdownFiles);

            await AssertTheMarkdownFilesCome(made, "side-band-64k filter");

            Assert.That(server.Questions[0], Is.EqualTo(Want(made.Commit, " side-band-64k filter") + "0015filter blob:none\n" + TheEnd));
        }

        [TestCase("side-band-64k shallow", "000ddeepen 1\n")]
        [TestCase("side-band-64k", "")]
        public async Task AServerThatCannotLeaveFilesOut_IsAskedOnceForEverything(string offers, string condition)
        {
            var made = new Made();
            server.ThenSends(made.Everything, (condition.Length > 0 ? made.HistoryEnds : string.Empty) + "0008NAK\n");

            await AssertTheMarkdownFilesCome(made, offers);

            Assert.That(server.Questions, Is.EqualTo((string[])[Want(made.Commit, " side-band-64k") + condition + TheEnd]));
        }

        [Test]
        public async Task AServerThatSendsTheFilesAnyway_IsNotAskedForThemAgain()
        {
            var made = new Made();
            server.ThenSends(made.Everything);

            await AssertTheMarkdownFilesCome(made, "side-band-64k filter");

            Assert.That(server.Questions, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task OnlyTheFilesThatDidNotCome_AreAskedFor()
        {
            var made = new Made();
            server.ThenSends(made.FoldersAndTheCard).ThenSends(made.OnlyTheWorkflow);

            await AssertTheMarkdownFilesCome(made, "side-band-64k filter");

            Assert.That(server.Questions[1], Is.EqualTo(Want(made.Workflow, " side-band-64k") + TheEnd));
        }

        [TestCase(400, "", TestName = "A server that refuses to leave files out with the status 400 is asked for everything")]
        [TestCase(200, "000bERR no\n", TestName = "A server that refuses to leave files out in the words of git is asked for everything")]
        [TestCase(200, "0000000bERR no\n", TestName = "A server that refuses to leave files out after the history is asked for everything")]
        [TestCase(200, "00000008NAK\n000bERR no\n", TestName = "A server that refuses to leave files out among the objects is asked for everything")]
        public async Task ARefusalToLeaveFilesOut_IsNotTheEnd(int status, string answer)
        {
            var made = new Made();
            _ = status == 200 ? server.ThenSaysAsTheResult(answer) : server.ThenAnswersWith(status);
            server.ThenSends(made.Everything, made.HistoryEnds + "0008NAK\n");

            await AssertTheMarkdownFilesCome(made, AllFiveHosts);

            Assert.That(server.Questions[1], Is.EqualTo(Want(made.Commit, " side-band-64k") + "000ddeepen 1\n" + TheEnd));
        }

        [Test]
        public async Task AServerThatRefusesSingleFiles_IsAskedForEverything()
        {
            var made = new Made();
            server.ThenSends(made.OnlyFolders).ThenSaysAsTheResult(ScriptedServer.Line("ERR not our ref")).ThenSends(made.Everything);

            await AssertTheMarkdownFilesCome(made, "side-band-64k filter");

            Assert.That(server.Questions[2], Is.EqualTo(Want(made.Commit, " side-band-64k") + TheEnd));
        }

        [Test]
        public async Task AServerThatRefusesEverything_IsNotAskedAgain()
        {
            var newest = await ScriptedServer.Names(Text(new Made().Commit), AllFiveHosts);
            server.ThenAnswersWith(400).ThenAnswersWith(400);

            using var _ = Assert.EnterMultipleScope();
            Refusals.AssertNotUnderstood(() => Download(newest));
            Assert.That(server.Questions, Has.Count.EqualTo(2));
        }

        [Test]
        public async Task AServerThatRefusesTheOneWhoAsks_IsNotAskedForMore()
        {
            var newest = await ScriptedServer.Names(Text(new Made().Commit), AllFiveHosts);
            server.ThenAnswersWith(429);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(() => Download(newest), Throws.TypeOf<KanbanAsCodeReadException>().With.Message.EqualTo("The server git.example.test answered with the error 429. Try again later."));
            Assert.That(server.Questions, Has.Count.EqualTo(1));
        }

        [TestCase(true, TestName = "A file that is still missing after it was asked for ends the read")]
        [TestCase(false, TestName = "A file that is missing among everything ends the read")]
        public async Task AMissingFile_IsNeverLeftOut(bool isAskedForSingleFiles)
        {
            var made = new Made();
            var newest = await ScriptedServer.Names(Text(made.Commit), isAskedForSingleFiles ? "side-band-64k filter" : "side-band-64k");
            _ = isAskedForSingleFiles ? server.ThenSends(made.OnlyFolders).ThenSends(made.OnlyTheWorkflow) : server.ThenSends(made.FoldersAndTheCard);

            Refusals.AssertNotUnderstood(() => Download(newest));
        }

        [TestCase("0008NAK\n", TestName = "No word about the history that was left out")]
        [TestCase("0000", "0008ACK\n", TestName = "Another word than that nothing is known")]
        [TestCase("000aother\n0000", "0008NAK\n", TestName = "Something else among the ends of the history")]
        public async Task AnAnswerThatDoesNotBeginAsGitDoes_IsRefused(params string[] before)
        {
            var made = new Made();
            var newest = await ScriptedServer.Names(Text(made.Commit), AllFiveHosts);
            server.ThenSends(made.Everything, string.Concat(before));

            Refusals.AssertNotUnderstood(() => Download(newest));
        }

        [Test]
        public async Task TheQuestion_IsCountedBeforeItIsWritten()
        {
            var made = new Made();
            var newest = await ScriptedServer.Names(Text(made.Commit), "side-band-64k");
            var length = Want(made.Commit, " side-band-64k").Length + TheEnd.Length;
            server.ThenAnswersWith(400).ThenAnswersWith(400);

            using var _ = Assert.EnterMultipleScope();
            Refusals.AssertNotUnderstood(() => Download(newest, length));
            Assert.That(() => Download(newest, length - 1), Throws.TypeOf<KanbanAsCodeReadException>().With.Message.StartsWith("Reading the repository needs more than "));
            Assert.That(server.Questions, Has.Count.EqualTo(1));
        }

        private async Task AssertTheMarkdownFilesCome(Made made, string offers)
        {
            var files = await Download(await ScriptedServer.Names(Text(made.Commit), offers));

            Assert.That(files.ToDictionary(file => file.Key, file => Encoding.UTF8.GetString(file.Value)), Is.EquivalentTo(new Dictionary<string, string>
            {
                ["cards/LH1-1.md"] = Made.TextOfTheCard,
                ["copy.md"] = Made.TextOfTheCard,
                ["workflow.md"] = Made.TextOfTheWorkflow,
            }));
        }

        private Task<IReadOnlyDictionary<string, byte[]>> Download(NewestCommit newest, long mostBytes = 10_000_000)
        {
            var allowance = new ReadAllowance(mostBytes);
            return new CommitDownload(server.Talk(allowance), newest, allowance).MarkdownFilesAsync(CancellationToken.None);
        }

        private static string Want(byte[] id, string form = "") => ScriptedServer.Line($"want {Text(id)}{form}");

        private static string Text(byte[] id) => Convert.ToHexStringLower(id);

        /// <summary>The repository, and the packs a server makes of it.</summary>
        private sealed class Made
        {
            public const string TextOfTheCard = "The card.";

            public const string TextOfTheWorkflow = "The workflow.";

            private static readonly byte[] ThePicture = [0xff, 0xd8, 0xff];

            private readonly ObjectFormat format;

            private readonly byte[] cards;

            private readonly byte[] root;

            private readonly byte[] commit;

            public Made()
                : this(ObjectFormat.Sha1)
            {
            }

            public Made(ObjectFormat format)
            {
                this.format = format;
                Card = PackWriter.IdOf(format, PackWriter.File, Encoding.UTF8.GetBytes(TextOfTheCard));
                Workflow = PackWriter.IdOf(format, PackWriter.File, Encoding.UTF8.GetBytes(TextOfTheWorkflow));
                cards = [.. "100644 LH1-1.md\0"u8, .. Card];
                root =
                [
                    .. "100644 copy.md\0"u8, .. Card,
                    .. "100644 picture.png\0"u8, .. PackWriter.IdOf(format, PackWriter.File, ThePicture),
                    .. "100644 workflow.md\0"u8, .. Workflow,
                    .. "40000 cards\0"u8, .. PackWriter.IdOf(format, PackWriter.Folder, cards),
                ];
                commit = Encoding.ASCII.GetBytes($"tree {Text(PackWriter.IdOf(format, PackWriter.Folder, root))}\n");
                Commit = PackWriter.IdOf(format, PackWriter.Commit, commit);
            }

            public byte[] Commit { get; }

            public byte[] Card { get; }

            public byte[] Workflow { get; }

            public string HistoryEnds => ScriptedServer.Line($"shallow {Text(Commit)}") + "0000";

            public byte[] OnlyFolders => Folders().Pack();

            public byte[] FoldersAndTheCard => WithText(Folders(), TextOfTheCard).Pack();

            public byte[] OnlyTheWorkflow => WithText(new PackWriter(format), TextOfTheWorkflow).Pack();

            public byte[] OnlyMarkdownFiles => WithText(WithText(new PackWriter(format), TextOfTheWorkflow), TextOfTheCard).Pack();

            public byte[] Everything => WithText(WithText(Folders(), TextOfTheWorkflow), TextOfTheCard).Add(PackWriter.File, ThePicture).Pack();

            private PackWriter Folders() => new PackWriter(format).Add(PackWriter.Commit, commit).Add(PackWriter.Folder, root).Add(PackWriter.Folder, cards);

            private static PackWriter WithText(PackWriter writer, string text) => writer.Add(PackWriter.File, Encoding.UTF8.GetBytes(text));
        }
    }
}
