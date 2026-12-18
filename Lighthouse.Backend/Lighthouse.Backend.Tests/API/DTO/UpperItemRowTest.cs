using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using static Lighthouse.Backend.Tests.Modules.Forecasting.Contracts.ItemsOfTheOutlookTests;

namespace Lighthouse.Backend.Tests.API.DTO
{
    /// <summary>An item above the Teams shows what its items below say: the outlook, the dates and how many of them are done.</summary>
    [TestFixture]
    public class UpperItemRowTest
    {
        private static readonly UnitNames Teams = new(new Dictionary<int, string> { [4] = "Comet" });

        private static readonly Dictionary<int, int> Runs = new() { [3] = 100 };

        [Test]
        public void An_item_with_dates_shows_them_with_its_progress_and_no_reason()
        {
            var facts = new UpperItemFacts(CompletionOutlook.NothingLeft, new WhenForecast(Runs), 3, 4, 0);
            var change = AFeature(1);

            var row = new FeatureListRowDto(change, ItemForecast.None(1), TestToday.Clock, [], false, Teams, new HashSet<int>(), facts);
            var item = new FeatureDto(change, ItemForecast.None(1), TestToday.Clock, [], false, null, Teams, upperItem: facts);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((row.ProgressDone, row.ProgressTotal), Is.EqualTo((3, 4)));
                Assert.That((item.ProgressDone, item.ProgressTotal), Is.EqualTo((3, 4)));
                Assert.That(row.Forecasts, Is.Not.Empty);
                Assert.That(item.Forecasts, Is.Not.Empty);
                Assert.That(row.OutlookReasons, Is.Empty);
                Assert.That(item.OutlookReasons, Is.Empty);
            }
        }

        [Test]
        public void An_item_without_a_date_shows_its_reasons_and_the_Teams_it_names_and_no_dates()
        {
            var outlook = CompletionOutlook.NoForecast([new NoForecastReason.TeamHasNoForecast(4), new NoForecastReason.ItemHasNoChildren(2)]);
            var facts = new UpperItemFacts(outlook, new WhenForecast(Runs), 0, 3, 0);
            var change = AFeature(1);

            var row = new FeatureListRowDto(change, ItemForecast.None(1), TestToday.Clock, [], false, Teams, new HashSet<int>(), facts);
            var item = new FeatureDto(change, ItemForecast.None(1), TestToday.Clock, [], false, null, Teams, upperItem: facts);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(row.Forecasts, Is.Empty);
                Assert.That(item.Forecasts, Is.Empty);
                Assert.That(row.TeamsWithoutForecast, Is.EqualTo(new List<string> { "Comet" }));
                Assert.That(item.TeamsWithoutForecast, Is.EqualTo(new List<string> { "Comet" }));
                Assert.That(row.OutlookReasons.Select(reason => reason.Kind), Is.EqualTo(new List<string> { "TeamHasNoForecast", "ItemHasNoChildren" }));
                Assert.That(item.OutlookReasons.Select(reason => reason.Kind), Is.EqualTo(new List<string> { "TeamHasNoForecast", "ItemHasNoChildren" }));
            }
        }

        [Test]
        public void An_item_that_holds_the_work_of_Teams_counts_its_Work_Items_and_names_the_Teams_without_a_forecast()
        {
            var epic = AFeature(5, work: [(4, 2, 5), (6, 0, 3)]);

            var row = new FeatureListRowDto(epic, AForecast(5), TestToday.Clock, [], false, Teams, new HashSet<int>());
            var item = new FeatureDto(epic, AForecast(5), TestToday.Clock, [], false, null, Teams);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((row.ProgressDone, row.ProgressTotal), Is.EqualTo((6, 8)));
                Assert.That((item.ProgressDone, item.ProgressTotal), Is.EqualTo((6, 8)));
                Assert.That(row.TeamsWithoutForecast, Is.EqualTo(new List<string> { "Comet" }));
                Assert.That(item.OutlookReasons.Select(reason => (reason.Kind, reason.Count)), Is.EqualTo(new[] { ("TeamHasNoForecast", 1) }));
                Assert.That(row.Forecasts, Is.Empty);
            }
        }

        [Test]
        public void The_dates_of_an_item_above_the_Teams_are_the_ones_it_was_given_and_never_the_stored_rows_of_the_item()
        {
            var facts = new UpperItemFacts(CompletionOutlook.NothingLeft, null, 0, 0, 0);
            var change = AFeature(1);

            var row = new FeatureListRowDto(change, AForecast(1, (3, Runs)), TestToday.Clock, [], false, Teams, new HashSet<int>(), facts);
            var item = new FeatureDto(change, AForecast(1, (3, Runs)), TestToday.Clock, [], false, null, Teams, upperItem: facts);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(row.Forecasts, Is.Empty);
                Assert.That(item.Forecasts, Is.Empty);
            }
        }

        [Test]
        public void The_units_below_are_named_by_what_the_reader_may_open_among_them_and_not_by_the_units_the_item_sits_in()
        {
            var facts = new UpperItemFacts(CompletionOutlook.NothingLeft, null, 1, 2, 0, null, [new ItemsHeldByUnit(11, "Northwind", 2, 2, 1), new ItemsHeldByUnit(12, "Contoso", 2, 1, 0)]);
            var change = AFeature(1);
            var openAmongTheUnitsBelow = new HashSet<int> { 12 };
            var openAmongTheUnitsItSitsIn = new HashSet<int> { 11 };

            var row = new FeatureListRowDto(change, ItemForecast.None(1), TestToday.Clock, [], false, Teams, openAmongTheUnitsItSitsIn, facts, openAmongTheUnitsBelow);
            var item = new FeatureDto(change, ItemForecast.None(1), TestToday.Clock, [], false, null, Teams, openAmongTheUnitsItSitsIn, upperItem: facts, readableUnitsBelowIds: openAmongTheUnitsBelow);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(row.UnitsBelow.Select(unit => unit.Id), Is.EqualTo(new List<int> { 12 }));
                Assert.That(item.UnitsBelow.Select(unit => unit.Id), Is.EqualTo(new List<int> { 12 }));
            }
        }

        [Test]
        public void The_units_below_fall_back_to_the_units_the_item_sits_in_when_nobody_answered_for_them()
        {
            var facts = new UpperItemFacts(CompletionOutlook.NothingLeft, null, 1, 2, 0, null, [new ItemsHeldByUnit(11, "Northwind", 2, 2, 1), new ItemsHeldByUnit(12, "Contoso", 2, 1, 0)]);
            var change = AFeature(1);
            var openWhereTheItemSits = new HashSet<int> { 11 };

            var item = new FeatureDto(change, ItemForecast.None(1), TestToday.Clock, [], false, null, Teams, openWhereTheItemSits, upperItem: facts);

            Assert.That(item.UnitsBelow.Select(unit => unit.Id), Is.EqualTo(new List<int> { 11 }));
        }

        [Test]
        public void The_ids_of_the_units_below_are_every_unit_any_of_the_items_holds_and_an_item_without_any_adds_none()
        {
            var withUnits = new UpperItemFacts(CompletionOutlook.NothingLeft, null, 1, 2, 0, null, [new ItemsHeldByUnit(11, "Northwind", 2, 2, 1), new ItemsHeldByUnit(12, "Contoso", 2, 1, 0)]);
            var withoutUnits = new UpperItemFacts(CompletionOutlook.NothingLeft, null, 0, 0, 0);

            Assert.That(UpperItemFacts.UnitIdsBelowIn([withoutUnits, withUnits]), Is.EqualTo(new List<int> { 11, 12 }));
        }
    }
}
