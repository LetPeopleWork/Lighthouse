using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.API.DTO
{
    [TestFixture]
    public class OutlookReasonDtoTest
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

            var dtos = OutlookReasonDto.Of(reasons, AtlasAndBorealis);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dtos.Select(dto => (dto.Kind, dto.Count)), Is.EqualTo(new[] { ("TeamHasNoForecast", 3), ("ItemHasNoWorkItems", 2), ("ItemHasNoChildren", 2) }));
                Assert.That(dtos[0].Names, Is.EqualTo(new List<string> { "Atlas", "Borealis" }), "Team 9 counts but the reader may not read it, so it is not named.");
                Assert.That(dtos[1].Names, Is.Empty);
                Assert.That(dtos[2].Names, Is.Empty);
            }
        }

        [TestCase(1, 2, ExpectedResult = "1: Atlas", TestName = "Two_readable_Teams_that_share_a_name_count_as_the_one_name_the_reader_is_shown")]
        [TestCase(1, 2, 9, ExpectedResult = "2: Atlas", TestName = "A_Team_the_reader_may_not_read_still_counts_beside_two_that_share_a_name")]
        public string A_shared_name_counts_the_way_it_is_shown(params int[] teamsWithoutHistory)
        {
            var twoTeamsNamedAtlas = OpenToTheReader.Teams([new Team { Id = 1, Name = "Atlas" }, new Team { Id = 2, Name = "Atlas" }]);

            var reason = OutlookReasonDto.Of(teamsWithoutHistory.Select(team => new NoForecastReason.TeamHasNoForecast(team)), twoTeamsNamedAtlas).Single();

            return $"{reason.Count}: {string.Join(", ", reason.Names)}";
        }

        [Test]
        public void A_kind_without_a_reason_has_no_entry()
        {
            var dtos = OutlookReasonDto.Of([new NoForecastReason.ItemHasNoChildren(1)], AtlasAndBorealis);

            Assert.That(dtos.Select(dto => dto.Kind), Is.EqualTo(new List<string> { "ItemHasNoChildren" }));
        }

        [Test]
        public void An_outlook_with_nothing_left_has_no_reasons_and_one_without_a_date_has_its_own()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(OutlookReasonDto.Of(CompletionOutlook.NothingLeft, AtlasAndBorealis), Is.Empty);
                Assert.That(
                    OutlookReasonDto.Of(CompletionOutlook.NoForecast([new NoForecastReason.TeamHasNoForecast(2)]), AtlasAndBorealis).Select(dto => (dto.Kind, dto.Count, string.Join(",", dto.Names))),
                    Is.EqualTo(new[] { ("TeamHasNoForecast", 1, "Atlas") }));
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

            var dtos = OutlookReasonDto.Of(reasons, AtlasAndBorealis, levels);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    dtos.Select(dto => (dto.Kind, dto.Count, dto.Level)),
                    Is.EquivalentTo(new (string, int, int?)[] { ("TeamHasNoForecast", 1, null), ("ItemHasNoWorkItems", 1, 2), ("ItemHasNoChildren", 2, 3), ("ItemHasNoChildren", 1, 4) }));
            }
        }

        [Test]
        public void An_item_whose_level_is_not_known_has_no_level()
        {
            var dtos = OutlookReasonDto.Of([new NoForecastReason.ItemHasNoChildren(9)], AtlasAndBorealis, new Dictionary<int, int>());

            Assert.That(dtos.Single().Level, Is.Null);
        }
    }
}
