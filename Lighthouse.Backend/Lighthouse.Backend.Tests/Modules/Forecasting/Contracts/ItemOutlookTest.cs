using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using static Lighthouse.Backend.Tests.Modules.Forecasting.Contracts.ItemsOfTheOutlookTests;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Contracts
{
    [TestFixture]
    public class ItemOutlookTest
    {
        private static readonly Dictionary<int, int> TenToTwenty = new() { [10] = 50, [20] = 50 };

        private static readonly DateTime SomeDay = new(2026, 10, 27, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateOnly Today = new(2026, 10, 2);

        [Test]
        public void A_Feature_with_nothing_left_has_nothing_left()
        {
            var feature = AFeature(1, done: true, work: (1, 0, 4));

            Assert.That(ItemOutlook.Of(feature, AForecast(1)), Is.EqualTo(CompletionOutlook.NothingLeft));
        }

        [Test]
        public void A_Team_with_work_left_and_a_row_adds_its_row_for_that_item_and_Team()
        {
            var feature = AFeature(7, work: (3, 2, 5));

            var outlook = ItemOutlook.Of(feature, AForecast(7, (3, TenToTwenty)));

            var forecast = outlook as CompletionOutlook.ForecastOutlook;
            Assert.That(forecast, Is.Not.Null, "A Team with work left and a row must give a forecast.");
            Assert.That(forecast!.Rows.Select(row => (row.ItemId, row.TeamId)), Is.EqualTo(new[] { (7, 3) }));
        }

        [Test]
        public void A_Team_with_work_left_and_no_row_is_named_and_a_Team_with_nothing_left_is_not()
        {
            var feature = AFeature(7, work: [(3, 2, 5), (4, 0, 2)]);

            var outlook = ItemOutlook.Of(feature, AForecast(7));

            Assert.That(outlook, Is.EqualTo(CompletionOutlook.NoForecast([new NoForecastReason.TeamHasNoForecast(3)])));
        }

        [Test]
        public void A_Team_with_a_row_without_runs_is_named_like_one_without_a_row()
        {
            var feature = AFeature(7, work: (3, 2, 5));

            var outlook = ItemOutlook.Of(feature, AForecast(7, (3, [])));

            Assert.That(outlook, Is.EqualTo(CompletionOutlook.NoForecast([new NoForecastReason.TeamHasNoForecast(3)])));
        }

        [Test]
        public void One_Team_without_forecast_stops_the_date_of_a_Feature_beside_a_Team_with_a_forecast()
        {
            var feature = AFeature(7, work: [(3, 2, 5), (4, 1, 1)]);

            var outlook = ItemOutlook.Of(feature, AForecast(7, (3, TenToTwenty)));

            Assert.That(outlook, Is.EqualTo(CompletionOutlook.NoForecast([new NoForecastReason.TeamHasNoForecast(4)])));
        }

        [Test]
        public void An_open_Feature_without_Work_Items_cannot_be_forecast_unless_a_default_size_counts_it()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ItemOutlook.Of(AFeature(8), AForecast(8)), Is.EqualTo(CompletionOutlook.NoForecast([new NoForecastReason.ItemHasNoWorkItems(8)])));
                Assert.That(ItemOutlook.Of(AFeature(9, usesDefaultSize: true), AForecast(9)), Is.EqualTo(CompletionOutlook.NothingLeft));
                Assert.That(ItemOutlook.Of(AFeature(10, done: true), AForecast(10)), Is.EqualTo(CompletionOutlook.NothingLeft));
            }
        }

        [Test]
        public void OfAll_blends_every_Feature_and_a_reason_of_any_of_them_wins()
        {
            var forecasted = AFeature(1, work: (3, 2, 5));
            var unforecasted = AFeature(2, work: (4, 1, 1));
            var forecasts = new Dictionary<int, ItemForecast> { [1] = AForecast(1, (3, TenToTwenty)) };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ItemOutlook.OfAll([forecasted], forecasts), Is.InstanceOf<CompletionOutlook.ForecastOutlook>());
                Assert.That(ItemOutlook.OfAll([forecasted, unforecasted], forecasts), Is.EqualTo(CompletionOutlook.NoForecast([new NoForecastReason.TeamHasNoForecast(4)])));
                Assert.That(ItemOutlook.OfAll([], forecasts), Is.EqualTo(CompletionOutlook.NothingLeft));
            }
        }

        [Test]
        public void An_item_above_the_Teams_without_items_below_is_done_or_has_no_children()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ItemOutlook.OfUpper(5, true, []), Is.EqualTo(CompletionOutlook.NothingLeft));
                Assert.That(ItemOutlook.OfUpper(5, false, []), Is.EqualTo(CompletionOutlook.NoForecast([new NoForecastReason.ItemHasNoChildren(5)])));
            }
        }

        [Test]
        public void An_item_above_the_Teams_with_items_below_takes_what_they_say_whether_it_is_done_or_not()
        {
            var below = new[] { ItemOutlook.Of(AFeature(1, work: (3, 2, 5)), AForecast(1, (3, TenToTwenty))), CompletionOutlook.NothingLeft };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ItemOutlook.OfUpper(5, false, below), Is.InstanceOf<CompletionOutlook.ForecastOutlook>());
                Assert.That(ItemOutlook.OfUpper(5, true, below), Is.InstanceOf<CompletionOutlook.ForecastOutlook>());
                Assert.That(ItemOutlook.OfUpper(5, false, [CompletionOutlook.NothingLeft]), Is.EqualTo(CompletionOutlook.NothingLeft));
            }
        }

        [Test]
        public void The_Teams_an_outlook_names_are_listed_once_in_id_order_and_only_for_reasons_about_Teams()
        {
            var outlook = CompletionOutlook.NoForecast(
            [
                new NoForecastReason.TeamHasNoForecast(5),
                new NoForecastReason.ItemHasNoChildren(1),
                new NoForecastReason.TeamHasNoForecast(3),
            ]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ItemOutlook.LeafUnitsWithoutForecastIn(outlook), Is.EqualTo(new List<int> { 3, 5 }));
                Assert.That(ItemOutlook.LeafUnitsWithoutForecastIn(CompletionOutlook.NothingLeft), Is.Empty);
                Assert.That(ItemOutlook.LeafUnitsWithoutForecastIn(CompletionOutlook.NoForecast([new NoForecastReason.ItemHasNoWorkItems(2)])), Is.Empty);
            }
        }

        [Test]
        public void The_likelihood_of_a_Feature_is_certain_with_nothing_left_and_unknown_without_a_forecast()
        {
            var finished = AFeature(1, done: true, work: (3, 0, 5));
            var waiting = AFeature(2, work: (3, 2, 5));
            var forecasted = AFeature(3, work: (3, 2, 5));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ItemOutlook.LikelihoodOn(finished, AForecast(1), SomeDay, Today, []), Is.EqualTo(100));
                Assert.That(ItemOutlook.LikelihoodOn(waiting, AForecast(2), SomeDay, Today, []), Is.Null);
                Assert.That(ItemOutlook.LikelihoodOn(forecasted, AForecast(3, (3, TenToTwenty)), SomeDay, Today, []), Is.GreaterThan(0).And.LessThanOrEqualTo(100));
            }
        }

        [Test]
        public void Done_today_reads_as_a_single_run_on_day_zero()
        {
            var today = ItemOutlook.DoneToday();

            Assert.That(today.SimulationResult.ToDictionary(day => day.Key, day => day.Value), Is.EqualTo(new Dictionary<int, int> { [0] = 0 }));
        }

        [Test]
        public void A_Team_with_nothing_left_is_not_named_even_when_its_row_has_no_runs()
        {
            var feature = AFeature(7, work: [(3, 2, 5), (4, 0, 2)]);

            var outlook = ItemOutlook.Of(feature, AForecast(7, (3, TenToTwenty), (4, [])));

            Assert.That(outlook, Is.InstanceOf<CompletionOutlook.ForecastOutlook>(), "Team 4 has nothing left, so its empty row says nothing against the date.");
        }

        [Test]
        public void What_a_forecast_excluded_reaches_the_dates_only_when_it_excluded_something()
        {
            var feature = AFeature(1, work: (3, 2, 5));
            var plain = new Dictionary<int, ItemForecast> { [1] = AForecast(1, (3, TenToTwenty)) };
            var excluding = new Dictionary<int, ItemForecast>
            {
                [1] = new ItemForecast(1, [new WhenForecast(TenToTwenty) { FeatureId = 1, TeamId = 3, ExcludedSummary = "2 outliers" }], []),
            };

            var withNothingExcluded = OutlookDates.Build(ItemOutlook.Of(feature, plain[1]), plain);
            var withSomethingExcluded = OutlookDates.Build(ItemOutlook.Of(feature, excluding[1]), excluding);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(withNothingExcluded!.ExcludedSummary, Is.Null);
                Assert.That(withSomethingExcluded!.ExcludedSummary, Is.EqualTo("2 outliers"));
            }
        }
    }
}
