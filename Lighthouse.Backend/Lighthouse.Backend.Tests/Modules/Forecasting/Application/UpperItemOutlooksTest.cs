using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;
using static Lighthouse.Backend.Tests.Modules.Forecasting.Contracts.ItemsOfTheOutlookTests;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    /// <summary>The organisation has five levels: items on level 2 hold the work of the Teams on level 1, and items on levels 3 to 5 sit above them.</summary>
    [TestFixture]
    public class UpperItemOutlooksTest
    {
        private static readonly Dictionary<int, int> TenToTwenty = new() { [10] = 50, [20] = 50 };

        private static readonly int[] TeamsThreeAndFive = [3, 5];

        private static readonly int[] TeamsThreeAndSeven = [3, 7];

        private Dictionary<int, Feature> items = [];

        private Dictionary<int, ItemForecast> forecasts = [];

        private UpperItemOutlooks reader = null!;

        [SetUp]
        public void ReadFromTheItemsHeldHere()
        {
            items = [];
            forecasts = [];

            var itemForecasts = new Mock<IItemForecastReader>();
            itemForecasts.Setup(r => r.ForecastsOf(It.IsAny<IReadOnlyCollection<int>>(), ForecastParts.Completion))
                .ReturnsAsync((IReadOnlyCollection<int> ids, ForecastParts _) => (IReadOnlyDictionary<int, ItemForecast>)ids.ToDictionary(id => id, id => forecasts.GetValueOrDefault(id) ?? AForecast(id)));

            reader = new UpperItemOutlooks(new FeaturesHeldInMemory(() => items.Values), itemForecasts.Object, BuiltLevels.UpTo(5));
        }

        [Test]
        public async Task A_Change_blends_its_Epics_and_counts_how_many_of_them_are_done()
        {
            AnUpperItem(1);
            AnEpic(2, "F-1", done: true, (3, 0, 4));
            AnEpic(3, "F-1", done: false, (3, 2, 5));
            forecasts[3] = AForecast(3, (3, TenToTwenty));

            var answer = await reader.OutlookOfEach([1]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer[1].Outlook, Is.InstanceOf<CompletionOutlook.ForecastOutlook>());
                Assert.That(answer[1].Dates, Is.Not.Null);
                Assert.That((answer[1].ItemsBelow, answer[1].ItemsBelowDone), Is.EqualTo((2, 1)));
            }
        }

        [Test]
        public async Task A_level_between_the_Change_and_the_Epics_is_blended_level_by_level()
        {
            AnUpperItem(1, level: 4);
            AnUpperItem(2, parent: "F-1");
            AnEpic(3, "F-2", done: false, (3, 1, 1));
            AnEpic(4, "F-2", done: false, (4, 1, 1));
            forecasts[3] = AForecast(3, (3, TenToTwenty));

            var answer = await reader.OutlookOfEach([1]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer[1].Outlook, Is.EqualTo(CompletionOutlook.NoForecast([new NoForecastReason.TeamHasNoForecast(4)])), "Epic 4's Team has no forecast, and that stops the date two levels up.");
                Assert.That(answer[1].Dates, Is.Null);
                Assert.That((answer[1].ItemsBelow, answer[1].ItemsBelowDone), Is.EqualTo((1, 0)), "Only the items directly below count as its progress.");
            }
        }

        [Test]
        public async Task An_open_Change_without_Epics_has_no_children_and_a_done_one_has_nothing_left_today()
        {
            AnUpperItem(1);
            AnUpperItem(2, done: true);

            var answer = await reader.OutlookOfEach([1, 2]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer[1].Outlook, Is.EqualTo(CompletionOutlook.NoForecast([new NoForecastReason.ItemHasNoChildren(1)])));
                Assert.That(answer[1].Dates, Is.Null);
                Assert.That(answer[2].Outlook, Is.EqualTo(CompletionOutlook.NothingLeft));
                Assert.That(answer[2].Dates, Is.Not.Null);
                Assert.That((answer[1].ItemsBelow, answer[2].ItemsBelow), Is.EqualTo((0, 0)));
            }
        }

        [Test]
        public async Task An_item_the_reader_holds_nothing_for_is_left_out()
        {
            AnUpperItem(1);

            var answer = await reader.OutlookOfEach([1, 99]);

            Assert.That(answer.Keys, Is.EqualTo(new List<int> { 1 }));
        }

        [Test]
        public async Task Items_that_name_each_other_as_parent_end_the_walk_instead_of_looping()
        {
            // Only an item held on two levels can sit both above and below another one.
            AnUpperItem(1, parent: "F-2", level: 5);
            items[1].UpperUnits.Add(AnUpperUnitOn(3, 11));
            AnUpperItem(2, parent: "F-1", level: 4);

            var answer = await reader.OutlookOfEach([1]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer[1].Outlook, Is.EqualTo(CompletionOutlook.NoForecast([new NoForecastReason.ItemHasNoChildren(2)])), "The item below is reached, and its way back up is not followed.");
                Assert.That(answer[1].ItemsBelow, Is.EqualTo(1));
            }
        }

        [Test]
        public async Task A_Change_sums_the_size_and_names_the_Teams_of_the_Epics_below_it_through_a_level_between()
        {
            AnUpperItem(1, level: 4);
            AnUpperItem(2, parent: "F-1");
            AnUpperItem(5, parent: "F-1");
            AnEpic(3, "F-2", done: false, (3, 1, 4));
            AnEpic(4, "F-5", done: false, (5, 0, 2), (3, 1, 1));

            var answer = await reader.OutlookOfEach([1]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer[1].SizeBelow, Is.EqualTo(7), "Both Epics count once, each through the item between.");
                Assert.That(answer[1].LeafUnitsBelow.Order(), Is.EqualTo(TeamsThreeAndFive));
            }
        }

        [Test]
        public async Task The_Teams_working_on_held_items_are_their_own_for_an_Epic_and_those_of_the_Epics_below_for_a_Change()
        {
            AnUpperItem(1);
            AnEpic(2, "F-1", done: false, (3, 1, 1));
            AnEpic(5, string.Empty, done: false, (7, 1, 1));

            var teams = await reader.LeafUnitsWorkingOn([1, 5]);

            Assert.That(teams.Order(), Is.EqualTo(TeamsThreeAndSeven));
        }

        private void AnUpperItem(int id, bool done = false, string parent = "", int level = 3)
        {
            var item = AFeature(id, done, parent: parent);
            item.UpperUnits.Add(AnUpperUnitOn(level, id));
            items[id] = item;
        }

        private void AnEpic(int id, string parent, bool done, params (int TeamId, int Remaining, int Total)[] work)
        {
            var epic = AFeature(id, done, parent: parent, work: work);
            epic.UpperUnits.Add(AnUpperUnitOn(2, 100 + id));
            items[id] = epic;
        }

        private static Portfolio AnUpperUnitOn(int level, int id)
        {
            var unit = new Portfolio { Id = id, Name = $"Unit {id}" };
            unit.PlaceOnUpperLevel(LevelId.FromNumber(level));
            return unit;
        }
    }
}
