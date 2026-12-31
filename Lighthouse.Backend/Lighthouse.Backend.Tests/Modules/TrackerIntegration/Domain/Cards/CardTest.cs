using System.Globalization;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;
using static Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards.CardTexts;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards
{
    [TestFixture]
    public class CardTest
    {
        [Test]
        public void TheHistory_HoldsEveryMoveWithItsTimeInUtcAndTheNamesOfTheStates()
        {
            var card = Accepted(
                """
                id: LH1-1
                title: Export a report
                status: test
                transitions:
                  - { to: next, at: 2026-11-02T09:00:00Z }
                  - { to: build, at: 2026-11-03T00:30:00+02:00 }
                  - { to: next, at: 2026-11-03 09:15-05:30 }
                  - { to: build, at: 20261104T080000.25Z }
                  - { to: test, at: 2026-11-04T08:00:00.25Z }
                """);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(
                card.History.Select(move => (move.FromState, move.ToState, move.TransitionedAt)),
                Is.EqualTo(new[]
                {
                    (string.Empty, "Next", Utc(2, 9, 0)),
                    ("Next", "Implementation", Utc(2, 22, 30)),
                    ("Implementation", "Next", Utc(3, 14, 45)),
                    ("Next", "Implementation", Utc(4, 8, 0).AddMilliseconds(250)),
                    ("Implementation", "Verification", Utc(4, 8, 0).AddMilliseconds(250)),
                }));
            Assert.That(card.History.Select(move => move.TransitionedAt.Kind), Is.All.EqualTo(DateTimeKind.Utc));
            Assert.That(card.State.Name, Is.EqualTo("Verification"));
            Assert.That(card.Created, Is.EqualTo(Utc(2, 9, 0)));
        }

        [TestCase("0001-01-01T00:00:00+01:00", TestName = "A time before the first one there is")]
        [TestCase("9999-12-31T23:59:59-01:00", TestName = "A time after the last one there is")]
        [TestCase("2026-11-02T09:00:00+24:00", TestName = "A zone a whole day away")]
        [TestCase("2026-11-02T09:00:00 +01:00", TestName = "A space before the zone")]
        public void ATimeThatIsNone_IsRefused(string at)
        {
            Assert.That(Refused($"id: LH1-1\ntitle: A\nstatus: next\ntransitions:\n  - {{ to: next, at: '{at}' }}").Reason, Is.EqualTo($"'{at}' is not a time with a time zone"));
        }

        [TestCase("2026-11-02T09:00:07.1234567+01:00:30", "2026-11-02T07:59:37.1234560Z", TestName = "A time is read with its seconds, to the microsecond, and with the seconds of its zone")]
        [TestCase("0001-01-01T00:00:00Z", "0001-01-01T00:00:00.0000000Z", TestName = "The first time there is counts as a time")]
        public void ATime_IsReadToItsLastPart(string at, string utc)
        {
            var card = Accepted($"id: LH1-1\ntitle: A\nstatus: next\ntransitions:\n  - {{ to: next, at: '{at}' }}");

            Assert.That(card.Created.ToString("O", CultureInfo.InvariantCulture), Is.EqualTo(utc));
        }

        [TestCase("https://example.test/items/1", "https://example.test/items/1")]
        [TestCase("http://example.test/items/1", "http://example.test/items/1")]
        [TestCase("javascript:alert(1)", null)]
        [TestCase("file:///etc/passwd", null)]
        [TestCase("/items/1", null)]
        [TestCase("''", null)]
        public void OnlyAWebAddress_BecomesTheLink(string url, string? link)
        {
            Assert.That(CardWith($"url: \"{url.Trim('\'')}\"").Url, Is.EqualTo(link));
        }

        [Test]
        public void EveryFieldLighthouseShows_IsTakenFromTheCard()
        {
            var card = CardWith("type: Bug\nlabels: [web, reports]\nparent: PORT-7\ndependencies: [LH1-2, LH1-3]\norder: 007");

            using var _ = Assert.EnterMultipleScope();
            Assert.That((card.Id, card.Title, card.Type, card.Parent, card.Order), Is.EqualTo(("LH1-1", "Export a report", "Bug", "PORT-7", "007")));
            Assert.That(card.Labels, Is.EqualTo((string[])["web", "reports"]));
            Assert.That(card.Dependencies, Is.EqualTo((string[])["LH1-2", "LH1-3"]));
        }

        [Test]
        public void WhatACardLeavesOut_IsEmptyAndItsTypeIsCard()
        {
            var card = CardWith("type:\nlabels: []");

            using var _ = Assert.EnterMultipleScope();
            Assert.That((card.Type, card.Parent, card.Order, card.Url), Is.EqualTo(("Card", (string?)null, (string?)null, (string?)null)));
            Assert.That(card.Labels, Is.Empty);
            Assert.That(card.Dependencies, Is.Empty);
        }

        [TestCase("labels: web", TestName = "A single label counts as a list of one")]
        [TestCase("labels: [web, '']", TestName = "An empty label is left out")]
        public void TheLabels_AreTheTextsThereAre(string labels)
        {
            Assert.That(CardWith(labels).Labels, Is.EqualTo((string[])["web"]));
        }

        [Test]
        public void ATitleThatYamlTakesForAList_IsShownAsItWasTyped()
        {
            var card = Accepted("id: LH1-1\ntitle: [Export, { as: csv, for: reports }]\nstatus: next\ntransitions: [{ to: next, at: 2026-11-02T09:00:00Z }]");

            Assert.That(card.Title, Is.EqualTo("[Export, {as: csv, for: reports}]"));
        }

        private static IEnumerable<TestCaseData> WhatCanBeWrong()
        {
            const string Named = "id: LH1-1\ntitle: A\n";
            const string Moved = "transitions: [{ to: next, at: 2026-11-02T09:00:00Z }]";
            var aHundredSigns = new string('x', 100);

            yield return Row("no header", "Only prose.", "no header");
            yield return Row("no ID", WithHeader($"title: A\nstatus: next\n{Moved}"), "no id");
            yield return Row("the ID of another workflow", WithHeader($"id: PORT-1\ntitle: A\nstatus: next\n{Moved}"), "the id 'PORT-1' does not start with LH1-");
            yield return Row("no status", WithHeader($"{Named}{Moved}"), "no status");
            yield return Row("a status of the longest text a message repeats", WithHeader($"{Named}status: {aHundredSigns}\n{Moved}"), $"unknown state '{aHundredSigns}', status differs from its last move");
            yield return Row("no moves", WithHeader($"{Named}status: next"), "no transitions");
            yield return Row("one entry among the moves that is none", WithHeader($"{Named}status: next\ntransitions: [{{ to: next, at: 2026-11-02T09:00:00Z }}, next]"), "transitions is not a list of moves");
            yield return Row("a move to nowhere", WithHeader($"{Named}status: next\ntransitions: [{{ at: 2026-11-02T09:00:00Z }}]"), "a move to the unknown state '', status differs from its last move");
            yield return Row("a move without a time", WithHeader($"{Named}status: next\ntransitions: [{{ to: next }}]"), "'' is not a time with a time zone");
            yield return Row(
                "a move out of order after one whose time cannot be read",
                WithHeader($"{Named}status: next\ntransitions:\n  - {{ to: next, at: 2026-11-02T09:00:00Z }}\n  - {{ to: build, at: 2026-11-04T09:00:00Z }}\n  - {{ to: test, at: yesterday }}\n  - {{ to: next, at: 2026-11-03T09:00:00Z }}"),
                "'yesterday' is not a time with a time zone, the move at '2026-11-03T09:00:00Z' is out of order");

            static TestCaseData Row(string name, string file, string reason) => new TestCaseData(file, reason).SetArgDisplayNames(name);
        }

        [TestCaseSource(nameof(WhatCanBeWrong))]
        public void ACardWithAMistake_SaysWhatIsWrong(string file, string reason)
        {
            Assert.That((JudgedFile(file) as CardVerdict.Refused)?.Card.Reason, Is.EqualTo(reason));
        }

        [Test]
        public void EveryMistake_IsNamedAtOnce()
        {
            var refused = Refused(
                """
                id: LH1-1
                status: next
                transitions:
                  - { to: next, at: 2026-11-02T09:00:00Z }
                  - { to: review, at: 2026-11-01T09:00:00Z }
                  - { to: build, at: yesterday }
                """);

            Assert.That(
                refused.Reason,
                Is.EqualTo("no title, a move to the unknown state 'review', the move at '2026-11-01T09:00:00Z' is out of order, 'yesterday' is not a time with a time zone, status differs from its last move"));
        }

        [TestCase("LH1-1", "LH1-1", "LH1-1")]
        [TestCase("LH-1", null, "some-file.md")]
        [TestCase("''", null, "some-file.md")]
        public void AnUnreadableCard_IsKnownByAnIdOfItsWorkflowOrElseByItsFile(string id, string? usableId, string name)
        {
            var refused = Refused($"id: {id}\nstatus: next");

            Assert.That((refused.Id, refused.Name), Is.EqualTo((usableId, name)));
        }

        [Test]
        public void WhatAMessageRepeatsFromAFile_StaysOnOneLineAndShort()
        {
            var refused = Refused($"id: LH1-1\ntitle: A\nstatus: \"a\\nb{new string('x', 200)}\"\ntransitions: x");

            Assert.That(refused.Reason, Is.EqualTo($"unknown state 'a b{new string('x', 97)}...', transitions is not a list of moves"));
        }

        private static DateTime Utc(int day, int hour, int minute) => new(2026, 11, day, hour, minute, 0, DateTimeKind.Utc);

        private static Card CardWith(string moreFields)
            => Accepted($"id: LH1-1\ntitle: Export a report\nstatus: next\ntransitions:\n  - {{ to: next, at: 2026-11-02T09:00:00Z }}\n{moreFields}");

        private static Card Accepted(string header) => Judged(header) switch
        {
            CardVerdict.Accepted accepted => accepted.Card,
            CardVerdict.Refused refused => throw new AssertionException($"The card was refused: {refused.Card.Reason}"),
            _ => throw new AssertionException("The card was not judged."),
        };

        private static UnreadableCard Refused(string header)
            => (Judged(header) as CardVerdict.Refused)?.Card ?? throw new AssertionException("The card was accepted.");

        private static CardVerdict Judged(string header) => JudgedFile(WithHeader(header));

        private static CardVerdict JudgedFile(string text) => Card.From(FileAt("features/cards/some-file.md", text), TheWorkflow());
    }
}
