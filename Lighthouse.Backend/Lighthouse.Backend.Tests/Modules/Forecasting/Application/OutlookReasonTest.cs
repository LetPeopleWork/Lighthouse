using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    [TestFixture]
    public class OutlookReasonTest
    {
        private static readonly UnitsOpenToReader AtlasAndBorealis = OpenToTheReader.Teams([new Team { Id = 1, Name = "Borealis" }, new Team { Id = 2, Name = "Atlas" }]);

        [Test]
        public void Each_kind_is_one_entry_with_its_subjects_counted_once_and_the_readable_Teams_named_in_order()
        {
            NoForecastReason[] reasons =
            [
                new NoForecastReason.ItemHasNoChildren(7),
                new NoForecastReason.TeamHasNoForecast(1),
                new NoForecastReason.TeamHasNoForecast(2),
                new NoForecastReason.TeamHasNoForecast(1),
                new NoForecastReason.TeamHasNoForecast(9),
                new NoForecastReason.ItemHasNoWorkItems(3),
                new NoForecastReason.ItemHasNoWorkItems(4),
                new NoForecastReason.ItemHasNoChildren(8),
                new NoForecastReason.ItemHasNoChildren(7),
            ];

            var reasonsShown = OutlookReason.Of(reasons, AtlasAndBorealis);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(reasonsShown.Select(reason => (reason.Kind, reason.Count)), Is.EqualTo(new[] { (OutlookReasonKind.UnitHasNoForecast, 3), (OutlookReasonKind.ItemHasNoWorkItems, 2), (OutlookReasonKind.ItemHasNoChildren, 2) }));
                Assert.That(reasonsShown[0].Names, Is.EqualTo(new List<string> { "Atlas", "Borealis" }), "Team 9 counts but the reader may not read it, so it is not named.");
                Assert.That(reasonsShown[1].Names, Is.Empty);
                Assert.That(reasonsShown[2].Names, Is.Empty);
            }
        }

        [TestCase(1, 2, ExpectedResult = "1: Atlas", TestName = "Two_readable_Teams_that_share_a_name_count_as_the_one_name_the_reader_is_shown")]
        [TestCase(1, 2, 9, ExpectedResult = "2: Atlas", TestName = "A_Team_the_reader_may_not_read_still_counts_beside_two_that_share_a_name")]
        public string A_shared_name_counts_the_way_it_is_shown(params int[] teamsWithoutHistory)
        {
            var twoTeamsNamedAtlas = OpenToTheReader.Teams([new Team { Id = 1, Name = "Atlas" }, new Team { Id = 2, Name = "Atlas" }]);

            var reason = OutlookReason.Of(teamsWithoutHistory.Select(team => new NoForecastReason.TeamHasNoForecast(team)), twoTeamsNamedAtlas).Single();

            return $"{reason.Count}: {string.Join(", ", reason.Names)}";
        }

        [Test]
        public void A_kind_without_a_reason_has_no_entry()
        {
            var reasonsShown = OutlookReason.Of([new NoForecastReason.ItemHasNoChildren(1)], AtlasAndBorealis);

            Assert.That(reasonsShown.Select(reason => reason.Kind), Is.EqualTo(new List<OutlookReasonKind> { OutlookReasonKind.ItemHasNoChildren }));
        }

        [Test]
        public void An_outlook_with_nothing_left_has_no_reasons_and_one_without_a_date_has_its_own()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(OutlookReason.Of(CompletionOutlook.NothingLeft, AtlasAndBorealis), Is.Empty);
                Assert.That(
                    OutlookReason.Of(CompletionOutlook.NoForecast([new NoForecastReason.TeamHasNoForecast(2)]), AtlasAndBorealis).Select(reason => (reason.Kind, reason.Count, string.Join(",", reason.Names))),
                    Is.EqualTo(new[] { (OutlookReasonKind.UnitHasNoForecast, 1, "Atlas") }));
            }
        }

        [Test]
        public void An_item_reason_carries_the_level_of_its_items_and_items_of_two_levels_are_two_entries()
        {
            NoForecastReason[] reasons =
            [
                new NoForecastReason.ItemHasNoChildren(1),
                new NoForecastReason.ItemHasNoChildren(2),
                new NoForecastReason.ItemHasNoChildren(3),
                new NoForecastReason.ItemHasNoWorkItems(4),
                new NoForecastReason.TeamHasNoForecast(2),
            ];
            var levels = new Dictionary<int, int> { [1] = 3, [2] = 3, [3] = 4, [4] = 2 };

            var reasonsShown = OutlookReason.Of(reasons, AtlasAndBorealis, levels);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    reasonsShown.Select(reason => (reason.Kind, reason.Count, reason.Level)),
                    Is.EquivalentTo(new (OutlookReasonKind, int, int?)[] { (OutlookReasonKind.UnitHasNoForecast, 1, null), (OutlookReasonKind.ItemHasNoWorkItems, 1, 2), (OutlookReasonKind.ItemHasNoChildren, 2, 3), (OutlookReasonKind.ItemHasNoChildren, 1, 4) }));
            }
        }

        [Test]
        public void An_item_whose_level_is_not_known_has_no_level()
        {
            var reasonsShown = OutlookReason.Of([new NoForecastReason.ItemHasNoChildren(9)], AtlasAndBorealis, new Dictionary<int, int>());

            Assert.That(reasonsShown.Single().Level, Is.Null);
        }
    }
}
