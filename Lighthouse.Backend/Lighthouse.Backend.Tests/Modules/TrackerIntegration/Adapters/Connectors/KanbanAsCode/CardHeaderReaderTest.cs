using System.Text;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>What the shared example files cannot show: line endings, broken bytes, limits, and what a mistake is called.</summary>
    [TestFixture]
    public class CardHeaderReaderTest
    {
        [TestCase("\r\n", TestName = "A file saved on Windows is read like any other")]
        [TestCase("\r", TestName = "A file with the line ends of an old Mac is read like any other")]
        public void EveryLineEnding_IsRead(string lineEnd)
        {
            var header = HeaderOf("---\nid: LH1-1\ntitle: Export a report\n---\nThe text.\n".Replace("\n", lineEnd, StringComparison.Ordinal)) as CardHeader.Readable;

            Assert.That(header?.Fields.TextOf("title"), Is.EqualTo("Export a report"));
        }

        [TestCase("\n \t\n", false)]
        [TestCase("\nTwo items per person.\n", true)]
        public void OfTheTextBelowTheHeader_OnlyWhetherThereIsAny_IsTold(string below, bool isThere)
        {
            Assert.That(HeaderOf($"---\nid: LH1-1\n---\n{below}"), Is.TypeOf<CardHeader.Readable>().With.Property(nameof(CardHeader.Readable.HasTextBelow)).EqualTo(isThere));
        }

        private static IEnumerable<TestCaseData> Mistakes()
        {
            yield return new TestCaseData("id: LH1-1\ntitle: Fix: the report", "the header is not valid YAML, see line 3");
            yield return new TestCaseData("id: [LH1-1\ntitle: Export a report", "the header is not valid YAML");
            yield return new TestCaseData("id: LH1-1\ntitle: A\nid: LH1-2", "a field is there twice in line 4");
            yield return new TestCaseData("id: LH1-1\ntitle: *other", "a reference to something that is not there in line 3");
            yield return new TestCaseData("id: &a LH1-1\ntitle: &a A", "an anchor is there twice in line 3");
            yield return new TestCaseData("id: LH1-1\ntitle: !secret A", "a value has a tag of its own in line 3");
            yield return new TestCaseData("id: LH1-1\ntitle: !!binary QQ==", "a value has a tag of its own in line 3");
            yield return new TestCaseData("!!a[?", "the header is not valid YAML");
            yield return new TestCaseData("id: LH1-1\n--- { title: A }", "a second document starts in line 3");
            yield return new TestCaseData("id: LH1-1\n? [a, b]\n: c", "the name of a field is not a text in line 3");
        }

        [TestCaseSource(nameof(Mistakes))]
        public void AMistakeInTheHeader_IsNamedWithItsLineInTheFile(string header, string reason)
        {
            Assert.That(ReasonFor(HeaderOf($"---\n{header}\n---\n")), Is.EqualTo(reason));
        }

        [Test]
        public void TheTagsOfPlainYaml_AreNoMistake()
        {
            Assert.That(ReasonFor(HeaderOf("---\na: !!seq [!!str a, !!int 1, !!float 1.5, !!bool true, !!null '', !!timestamp 2026-11-02, !!map { b: c }]\n---\n")), Is.Null);
        }

        [Test]
        public void AHeaderOfNothingButARemark_IsNone()
        {
            Assert.That(HeaderOf("---\n# Nothing yet.\n---\n"), Is.TypeOf<CardHeader.Missing>());
        }

        [Test]
        public void TypingMistakes_NeverStopTheReadOfTheOtherCards()
        {
            SeededProperty.Holds(MistypedHeader, _ => [], header =>
            {
                try
                {
                    _ = HeaderOf($"---\n{header}\n---\n");
                    return null;
                }
#pragma warning disable CA1031 // whatever the YAML library throws would stop the whole read
                catch (Exception thrown)
#pragma warning restore CA1031
                {
                    return $"reading it throws {thrown.GetType().Name}";
                }
            });
        }

        private static string MistypedHeader(Random random)
        {
            const string Signs = "[]{},:&*!|>'\"%@`#?-\\\n\t ";
            var header = new StringBuilder("id: LH1-1\ntitle: \"Export\"\nlabels: [web, 'reports']\ntransitions:\n  - { to: next, at: 2026-11-02T09:00:00Z }");
            for (var mistakes = random.Next(1, 6); mistakes > 0; mistakes--)
            {
                header.Insert(random.Next(header.Length), Signs[random.Next(Signs.Length)]);
            }

            return header.ToString();
        }

        [Test]
        public void AnAnchorThatContainsItself_IsRefused()
        {
            Assert.That(ReasonFor(HeaderOf("---\nid: &a [*a]\n---\n")), Is.EqualTo("a reference to something that is not there in line 2"));
        }

        [TestCase(CardHeaderReader.MostValues - 4, null)]
        [TestCase(CardHeaderReader.MostValues - 3, "the header has too many values in line 2")]
        public void TheNumberOfValues_HasALimit(int labels, string? reason)
        {
            // The header itself, the name of its only field, the list and its last value count too.
            Assert.That(ReasonFor(HeaderOf($"---\nlabels: [{string.Concat(Enumerable.Repeat("a, ", labels))}a]\n---\n")), Is.EqualTo(reason));
        }

        [Test]
        public void AReference_CountsAsOftenAsItIsUsed()
        {
            var levels = Enumerable.Range(1, 8).Select(level => $"l{level}: &l{level} [{string.Join(", ", Enumerable.Repeat($"*l{level - 1}", 10))}]");

            var header = HeaderOf($"---\nl0: &l0 [a, a]\n{string.Join('\n', levels)}\n---\n");

            Assert.That(ReasonFor(header), Does.StartWith("the header has too many values"));
        }

        [Test]
        public void AShortReferenceLateInALongHeader_CountsOnlyForItself()
        {
            var labels = string.Concat(Enumerable.Repeat("a, ", CardHeaderReader.MostValues * 6 / 10));
            var text = new string('x', CardHeaderReader.LongestText * 6 / 10);

            Assert.That(ReasonFor(HeaderOf($"---\nlabels: [{labels}a]\ntext: {text}\nowner: &o Alex\nreviewer: *o\n---\n")), Is.Null);
        }

        [TestCase(1, null)]
        [TestCase(2, "the header is too long in line 3")]
        public void AReference_CountsWithTheWholeTextItStandsFor(int references, string? reason)
        {
            // One reference makes the header exactly as long as it may be, together with the names of its two fields.
            var half = new string('a', (CardHeaderReader.LongestText - "l".Length - "title".Length) / 2);

            Assert.That(ReasonFor(HeaderOf($"---\nl: &l {half}\ntitle: [{string.Join(", ", Enumerable.Repeat("*l", references))}]\n---\n")), Is.EqualTo(reason));
        }

        [TestCase("[", "]", CardHeaderReader.DeepestNesting - 2, null)]
        [TestCase("[", "]", CardHeaderReader.DeepestNesting + 50_000, "the header is nested too deeply in line 2")]
        [TestCase("{ a: ", "}", CardHeaderReader.DeepestNesting - 2, null)]
        [TestCase("{ a: ", "}", CardHeaderReader.DeepestNesting - 1, "the header is nested too deeply in line 2")]
        [TestCase("{", "}", CardHeaderReader.DeepestNesting - 1, "the header is nested too deeply in line 2")]
        public void TheNesting_HasALimit(string opens, string closes, int times, string? reason)
        {
            Assert.That(ReasonFor(HeaderOf($"---\nlabels: {string.Concat(Enumerable.Repeat(opens, times))}a{string.Concat(Enumerable.Repeat(closes, times))}\n---\n")), Is.EqualTo(reason));
        }

        [Test]
        public void AFileThatIsNotUtf8_IsRefused()
        {
            var bytes = Encoding.Latin1.GetBytes("---\nid: LH1-1\ntitle: Größe\n---\n");

            Assert.That(ReasonFor(HeaderOf(bytes)), Is.EqualTo("not a text in UTF-8"));
        }

        [Test]
        public void AFileOfExactlyTheLimit_IsRead()
        {
            var text = "---\nid: LH1-1\n---\n";

            Assert.That(HeaderOf(text + new string('x', RepositoryFile.LargestInBytes - text.Length)), Is.TypeOf<CardHeader.Readable>());
        }

        [Test]
        public void AFileAboveTheLimit_IsRefusedWithoutBeingOpened()
        {
            var file = RepositoryFile.From("cards/LH1-1.md", RepositoryFile.LargestInBytes + 1, () => throw new InvalidOperationException("The file was opened."));

            Assert.That(ReasonFor(CardHeaderReader.Read(file).Header), Is.EqualTo("larger than 1 MB"));
        }

        private static string? ReasonFor(CardHeader header) => (header as CardHeader.Unreadable)?.Reason;

        private static CardHeader HeaderOf(string text) => HeaderOf(Encoding.UTF8.GetBytes(text));

        private static CardHeader HeaderOf(byte[] bytes)
            => CardHeaderReader.Read(RepositoryFile.From("cards/LH1-1.md", bytes.Length, () => new MemoryStream(bytes))).Header;
    }
}
