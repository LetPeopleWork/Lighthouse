using System.Text;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>What each status means, and that everything that arrives is counted. The answers are made here.</summary>
    [TestFixture]
    public class GitConversationTest
    {
        private const string NotFoundOrNoAccess = "The repository was not found, or the token has no access to it.";

        [TestCase(300, "The repository has another address now. Enter https://git.example.test/moved instead.")]
        [TestCase(400, NotFoundOrNoAccess)]
        [TestCase(429, "The server git.example.test answered with the error 429. Try again later.")]
        [TestCase(500, "The server git.example.test answered with the error 500. Try again later.")]
        public void EachStatusOfTheFirstAnswer_IsRefusedAsWhatItMeans(int status, string message)
        {
            using var server = new ScriptedServer().ThenAnswersWith(status, new Uri("https://git.example.test/moved/info/refs"));

            Assert.That(() => server.Talk().AskWhatIsThereAsync(_ => Task.FromResult("read"), CancellationToken.None), Throws.TypeOf<KanbanAsCodeReadException>().With.Message.EqualTo(message));
        }

        [TestCase("http://git.example.test/moved/info/refs", NotFoundOrNoAccess, TestName = "A redirect to an address without encryption")]
        [TestCase("https://git.example.test/users/sign-in?back=/info/refs", NotFoundOrNoAccess, TestName = "A redirect to a sign-in page")]
        [TestCase("/cards/info/refs?again=1", NotFoundOrNoAccess, TestName = "A redirect to the same address")]
        [TestCase("/moved/info/refs", "The repository has another address now. Enter https://git.example.test/moved instead.", TestName = "A redirect to another path of the same server")]
        public void ARedirect_NamesTheNewAddressOnlyWhenItIsOneOfARepository(string location, string message)
        {
            using var server = new ScriptedServer().ThenAnswersWith(302, new Uri(location, UriKind.RelativeOrAbsolute));

            Assert.That(() => server.Talk().AskWhatIsThereAsync(_ => Task.FromResult("read"), CancellationToken.None), Throws.TypeOf<KanbanAsCodeReadException>().With.Message.EqualTo(message));
        }

        [TestCase(400)]
        [TestCase(402)]
        [TestCase(422)]
        [TestCase(499)]
        public async Task ARefusalOfTheQuestion_IsNoEndOfTheRead(int status)
        {
            using var server = new ScriptedServer().ThenAnswersWith(status);

            Assert.That(await server.Talk().AskForObjectsAsync([], _ => Task.FromResult<string?>("read"), CancellationToken.None), Is.Null);
        }

        [TestCase(401)]
        [TestCase(403)]
        [TestCase(404)]
        [TestCase(429)]
        [TestCase(500)]
        public void ARefusalOfTheOneWhoAsks_EndsTheRead(int status)
        {
            using var server = new ScriptedServer().ThenAnswersWith(status);

            Assert.That(() => server.Talk().AskForObjectsAsync([], _ => Task.FromResult<string?>("read"), CancellationToken.None), Throws.TypeOf<KanbanAsCodeReadException>());
        }

        [Test]
        public void WhatArrives_IsCountedByteForByte()
        {
            const string Answer = "0008NAK\n";

            Refusals.AssertItTakesExactly(Answer.Length, allowance =>
            {
                using var server = new ScriptedServer().ThenSaysAsTheResult(Answer);
                _ = server.Talk(allowance).AskForObjectsAsync<PacketLine>([], async lines => await lines.NextAsync(CancellationToken.None), CancellationToken.None).GetAwaiter().GetResult();
            });
        }

        [Test]
        public void AServerThatSendsNothingButProgressForEver_IsLeftAtTheLimit()
        {
            using var server = new ScriptedServer().ThenStreams(new EndlessProgress());

            Assert.That(
                () => server.Talk(new ReadAllowance(1_000_000)).AskForObjectsAsync<object>([], async lines => await lines.ObjectsAsync(CancellationToken.None), CancellationToken.None),
                Throws.TypeOf<KanbanAsCodeReadException>().With.Message.StartsWith("Reading the repository needs more than 1 MB, so Lighthouse stopped."));
        }

        private sealed class EndlessProgress : Stream
        {
            private static readonly byte[] Progress = Encoding.ASCII.GetBytes("000e\u0002Counting\n");

            private long sent;

            public override bool CanRead => true;

            public override bool CanSeek => false;

            public override bool CanWrite => false;

            public override long Length => throw new NotSupportedException();

            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

            public override int Read(byte[] buffer, int offset, int count)
            {
                for (var at = 0; at < count; at++)
                {
                    buffer[offset + at] = Progress[sent++ % Progress.Length];
                }

                return count;
            }

            public override void Flush() => throw new NotSupportedException();

            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

            public override void SetLength(long value) => throw new NotSupportedException();

            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }
    }
}
