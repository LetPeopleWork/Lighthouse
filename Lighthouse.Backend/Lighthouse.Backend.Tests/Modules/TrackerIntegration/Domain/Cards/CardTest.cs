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

        [Test]
        public void ASingleLabel_CountsAsAListOfOne()
        {
            Assert.That(CardWith("labels: web").Labels, Is.EqualTo((string[])["web"]));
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

        private static CardVerdict Judged(string header) => Card.From(FileAt("features/cards/some-file.md", WithHeader(header)), TheWorkflow());
    }
}
