using System.Buffers;
using System.Text;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>The lines a git server answers in, and the ones it is asked in. Every answer arrives one byte at a time.</summary>
    [TestFixture]
    public class PacketLinesTest
    {
        private const string LongestLength = "fff0";

        private static readonly int LongestContent = Convert.ToInt32(LongestLength, 16) - LongestLength.Length;

        [Test]
        public async Task TheLinesOfAnAnswer_AreReadOneAfterTheOther()
        {
            var lines = AnswerOf("0008NAK\n0007NAK0005\n00040000000aAfter\n");

            Assert.That(await ReadAllOf(lines, count: 6), Is.EqualTo((string[])["NAK", "NAK", "", "", "(end)", "After"]));
        }

        [Test]
        public async Task ALineOfTheGreatestLength_IsRead()
        {
            var text = new string('x', LongestContent);

            Assert.That(await ReadAllOf(AnswerOf(LongestLength + text), count: 1), Is.EqualTo((string[])[text]));
        }

        [Test]
        public async Task ARefusalOfTheServer_IsToldFromWhatItSends()
        {
            Assert.That(await ReadAllOf(AnswerOf("001bERR no access for alex\n0009ERROR"), count: 2), Is.EqualTo((string[])["(refused)", "ERROR"]));
        }

        [TestCase("", TestName = "No line where one has to be")]
        [TestCase("000", TestName = "A length that is cut")]
        [TestCase("0009NAK\n", TestName = "A line that is cut")]
        [TestCase("0001", TestName = "The length 1, which only a newer protocol has")]
        [TestCase("0003", TestName = "A length shorter than the length itself")]
        [TestCase("fff1", TestName = "A length above the greatest one")]
        [TestCase("+008NAK\n", TestName = "A length with a sign")]
        [TestCase("<htm", TestName = "A web page")]
        public void WhatIsNoLineOfGit_IsRefused(string answer)
        {
            // Enough bytes follow the wrong lengths, so nothing is refused only because the answer ends.
            var bytes = answer is "0001" or "0003" or "fff1" ? answer + new string('x', LongestContent + 1) : answer;

            Refusals.AssertNotUnderstood(() => AnswerOf(bytes).NextAsync(CancellationToken.None));
        }

        [Test]
        public async Task TheObjects_AreWhatIsSentOnTheFirstChannel()
        {
            var lines = AnswerOf("0008\u0001PAC000e\u0002Counting\n0005\u00010007\u0001K\n0000" + "0008NAK\n");

            var objects = await lines.ObjectsAsync(CancellationToken.None);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(Encoding.ASCII.GetString(objects!.Value), Is.EqualTo("PACK\n"));
            Assert.That(await ReadAllOf(lines, count: 1), Is.EqualTo((string[])["NAK"]), "What follows the objects must still be there.");
        }

        [Test]
        public async Task AServerThatRefusesInTheMiddle_GaveNoObjects()
        {
            Assert.That(await AnswerOf("0009\u0001PACK000eERR broken0000").ObjectsAsync(CancellationToken.None), Is.Null);
        }

        [TestCase("000b\u0003broken0000", TestName = "An error on the third channel")]
        [TestCase("0006\u0004x0000", TestName = "A channel that does not exist")]
        [TestCase("00040000", TestName = "A line without a channel")]
        [TestCase("0009\u0001PACK", TestName = "Objects without an end")]
        public void ObjectsThatAreNotSentAsGitDoes_AreRefused(string answer)
        {
            Refusals.AssertNotUnderstood(() => AnswerOf(answer).ObjectsAsync(CancellationToken.None));
        }

        [Test]
        public async Task ManyTinyLines_AreKeptInAFewLargePieces()
        {
            const int Lines = 70_000;
            var answer = new StringBuilder();
            for (var line = 0; line < Lines; line++)
            {
                answer.Append("0006\u0001").Append((char)('a' + (line % 26)));
            }

            var objects = (await AnswerOf($"{answer}0000", atOnce: 4_096).ObjectsAsync(CancellationToken.None))!.Value;

            List<int> pieces = [];
            foreach (var piece in objects)
            {
                pieces.Add(piece.Length);
            }

            using var _ = Assert.EnterMultipleScope();
            Assert.That(pieces, Is.EqualTo((int[])[65_536, Lines - 65_536]), "A line of one byte would take many times its size if each was kept by itself.");
            Assert.That(objects.ToArray().Select((sent, line) => sent == 'a' + (line % 26)), Is.All.True);
        }

        [Test]
        public async Task ALineThatNoLongerFitsIntoAPiece_GoesOnInTheNext()
        {
            var (first, second) = (new string('a', 40_000), new string('b', 40_000));
            const string Start = "9c45\u0001";

            var objects = await AnswerOf($"{Start}{first}{Start}{second}0000", atOnce: 4_096).ObjectsAsync(CancellationToken.None);

            Assert.That(Encoding.ASCII.GetString(objects!.Value), Is.EqualTo(first + second));
        }

        [Test]
        public void AQuestion_IsWrittenInTheSameLines()
        {
            using var question = new MemoryStream();
            PacketLines.Write(question, "want ce013625030ba8dba906f756967f9e9ca394464a");
            PacketLines.WriteEnd(question);
            PacketLines.Write(question, "done");

            Assert.That(Encoding.ASCII.GetString(question.ToArray()), Is.EqualTo("0032want ce013625030ba8dba906f756967f9e9ca394464a\n00000009done\n"));
        }

        private static async Task<string[]> ReadAllOf(PacketLines lines, int count)
        {
            List<string> read = [];
            while (read.Count < count)
            {
                read.Add(await lines.NextAsync(CancellationToken.None) switch
                {
                    PacketLine.Content content => Encoding.ASCII.GetString(content.Bytes.Span),
                    PacketLine.End => "(end)",
                    _ => "(refused)",
                });
            }

            return [.. read];
        }

        private static PacketLines AnswerOf(string text, int atOnce = 1) => new(new SlowStream(Encoding.ASCII.GetBytes(text), atOnce));

        private sealed class SlowStream(byte[] bytes, int atOnce) : MemoryStream(bytes)
        {
            public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
                => base.ReadAsync(buffer[..Math.Min(buffer.Length, atOnce)], cancellationToken);
        }
    }
}
