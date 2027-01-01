using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>The first answer of a server: its branches and what it can do. Every answer is written down here as git sends it.</summary>
    [TestFixture]
    public class NewestCommitTest
    {
        private const string One = "1111111111111111111111111111111111111111";

        private const string Two = "2222222222222222222222222222222222222222";

        private const string Three = "3333333333333333333333333333333333333333";

        private const string OfTheNewerFormat = "4444444444444444444444444444444444444444444444444444444444444444";

        private const string NotUnderstood = "The repository could not be read, because the server did not answer the way git expects.";

        [TestCase("", One)]
        [TestCase("main", Two)]
        [TestCase("team/main", Three)]
        [TestCase("Größe", One)]
        public async Task TheCommitOfTheBranch_IsFoundByItsWholeName(string branch, string id)
        {
            var newest = await Ask(branch, "side-band-64k", $"{One} HEAD", $"{Three} refs/heads/team/main", $"{Two} refs/heads/main", $"{One} refs/heads/Größe", $"{One} refs/tags/main");

            Assert.That(newest.Format.TextOf(newest.Id), Is.EqualTo(id));
        }

        [TestCase("multi_ack side-band-64k shallow filter agent=git/2", true, true)]
        [TestCase("side-band-64k shallow no-filter", false, true)]
        [TestCase("filter side-band-64k shallow-not", true, false)]
        public async Task WhatTheServerCanDo_IsReadFromItsFirstLine(string offers, bool withoutFiles, bool withoutHistory)
        {
            var newest = await Ask(string.Empty, offers, $"{One} HEAD", $"{One} refs/heads/filter");

            Assert.That((newest.CanComeWithoutFiles, newest.CanComeWithoutHistory), Is.EqualTo((withoutFiles, withoutHistory)));
        }

        [Test]
        public async Task ARepositoryInTheNewerFormat_IsReadWithItsLongerIds()
        {
            var newest = await Ask("main", "side-band-64k object-format=sha256", $"{One[..24]}{One} HEAD", $"{OfTheNewerFormat} refs/heads/main");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(newest.Format, Is.SameAs(ObjectFormat.Sha256));
            Assert.That(newest.Format.TextOf(newest.Id), Is.EqualTo(OfTheNewerFormat));
        }

        [TestCase("", "The default branch of this repository has no commit yet.")]
        [TestCase("main", "There is no branch 'main' in this repository.")]
        public void ARepositoryWithoutThatCommit_IsRefused(string branch, string message)
        {
            using var _ = Assert.EnterMultipleScope();
            AssertRefused(() => Ask(branch, "side-band-64k", $"{new string('0', 40)} capabilities^{{}}"), message);
            AssertRefused(() => Ask(branch, offers: string.Empty), message);
        }

        [TestCase("multi_ack filter shallow", $"{One} HEAD", TestName = "A server that cannot keep data and messages apart")]
        [TestCase("side-band-64k object-format=sha512", $"{One} HEAD", TestName = "A format of the IDs that git does not have")]
        [TestCase("side-band-64k", "1111 HEAD", TestName = "An ID that is too short")]
        [TestCase("side-band-64k object-format=sha256", $"{One} HEAD", TestName = "An ID of the other format")]
        public void AnAnswerGitWouldNotGive_IsRefused(string offers, string line)
        {
            AssertRefused(() => Ask(string.Empty, offers, line), NotUnderstood);
        }

        [TestCase("0000", TestName = "No word about the service")]
        [TestCase("001f# service=git-receive-pack\n0000", TestName = "Another service")]
        [TestCase("001e# service=git-upload-pack\n0008NAK\n", TestName = "No end after the service")]
        [TestCase("001e# service=git-upload-pack\n0000000eERR secret\n0000", TestName = "A refusal in the words of git")]
        [TestCase("001e# service=git-upload-pack\n0000", TestName = "An answer that is cut")]
        public void AnAnswerThatDoesNotBeginAsGitDoes_IsRefused(string answer)
        {
            using var server = new ScriptedServer().ThenSaysWhatIsThere(answer);

            AssertRefused(() => NewestCommit.AskAsync(server.Talk(), string.Empty, CancellationToken.None), NotUnderstood);
        }

        [Test]
        public void AListOfBranchesThatIsTooLarge_EndsTheReadAtTheLimit()
        {
            var answer = ScriptedServer.Line("# service=git-upload-pack") + "0000" + ScriptedServer.Line($"{One} HEAD\0side-band-64k") + ScriptedServer.Line($"{Two} refs/heads/main") + "0000";

            Refusals.AssertItTakesExactly(answer.Length, allowance =>
            {
                using var server = new ScriptedServer().ThenSaysWhatIsThere(answer);
                _ = NewestCommit.AskAsync(server.Talk(allowance), string.Empty, CancellationToken.None).GetAwaiter().GetResult();
            });
        }

        private static void AssertRefused(Func<Task> ask, string message) => Assert.That(ask, Throws.TypeOf<KanbanAsCodeReadException>().With.Message.EqualTo(message));

        private static async Task<NewestCommit> Ask(string branch, string offers, params string[] branches)
        {
            using var server = new ScriptedServer().ThenNames(offers, branches);
            return await NewestCommit.AskAsync(server.Talk(), branch, CancellationToken.None);
        }
    }
}
