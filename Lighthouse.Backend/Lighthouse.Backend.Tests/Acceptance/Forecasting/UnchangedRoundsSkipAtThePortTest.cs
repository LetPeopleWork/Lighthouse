using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Acceptance.Forecasting
{
    /// <summary>
    /// A background round that changed nothing the forecast reads leaves the stored forecast alone, because drawing it
    /// again only costs time. When in doubt the round forecasts in full.
    /// </summary>
    [TestFixture]
    public class UnchangedRoundsSkipAtThePortTest
    {
        private static readonly string[] BothUpperItems = ["PAY-88", "LOY-1"];

        private RoundsThatMaySkipTheForecast rounds = null!;

        [SetUp]
        public void SetUp() => rounds = new RoundsThatMaySkipTheForecast();

        [TearDown]
        public void TearDown() => rounds.Dispose();

        /// <summary>A new instance, and one just upgraded into recording what a forecast was computed from, has nothing to compare with.</summary>
        [Test]
        public void A_unit_with_nothing_confirmed_yet_is_forecast_in_full_and_the_next_quiet_round_skips()
        {
            var first = rounds.EveryUnitRefreshes();
            var quiet = rounds.TheLeafUnitRefreshes();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(first.WasComputed, Is.True, $"Nothing had been confirmed for this unit, so there was nothing to skip on: {first}");
                Assert.That(quiet.WasSkipped, Is.True, $"The first round's forecast is current and nothing changed since: {quiet}");
            }
        }

        /// <summary>
        /// Upgraded, rolled back or only restarted: in between, another build may have computed forecasts without
        /// recording what from.
        /// </summary>
        [Test]
        public void The_first_quiet_round_after_the_instance_starts_again_forecasts_in_full()
        {
            GivenAQuietRoundSkippedTheForecast();

            rounds.TheInstanceStarts();
            var firstRoundAfterTheStart = rounds.TheLeafUnitRefreshes();

            Assert.That(firstRoundAfterTheStart.WasComputed, Is.True,
                $"The instance started again since the last forecast, so nothing vouches for the stored one: {firstRoundAfterTheStart}");
        }

        /// <summary>An item that left the query lowers the remaining work, so "nothing was downloaded" is not "nothing changed".</summary>
        [Test]
        public void An_item_that_left_the_query_is_forecast_in_full_though_the_round_downloaded_nothing()
        {
            rounds.TheTrackerCanBeScanned();
            GivenAQuietRoundSkippedTheForecast();

            rounds.OneOfTheLeafItemsLeavesTheQuery();
            var round = rounds.TheLeafUnitRefreshes();

            var refresh = rounds.TheLatestRefreshOfTheLeafUnit();
            using (Assert.EnterMultipleScope())
            {
                Assert.That((refresh.Mode, refresh.RecordsFetched), Is.EqualTo((SyncMode.Delta, 0)),
                    "The round that took the item out downloaded something, so it is not the case this scenario is about.");
                ThenTheForecastWasComputed(round, "An item left the query of the leaf unit");
            }
        }

        /// <summary>A leaf unit shares its capacity over everything it works on, whichever upper unit holds it.</summary>
        [Test]
        public void A_change_to_an_item_of_another_upper_unit_the_same_leaf_unit_works_on_forecasts_in_full()
        {
            rounds.AnotherUpperUnitHoldsAnItemTheLeafUnitWorksOn();
            rounds.EveryUnitRefreshes();
            GivenAQuietRoundSkippedTheForecast();

            rounds.ALeafItemOfTheOtherUpperUnitLeavesTheQuery();
            var round = rounds.TheLeafUnitRefreshes();

            ThenTheForecastWasComputed(round, "Work the leaf unit does for another upper unit changed");
        }

        [Test]
        public void An_item_that_joined_the_upper_unit_is_forecast_in_full()
        {
            GivenAQuietRoundSkippedTheForecast();

            rounds.TheUpperUnitHoldsASecondItem();
            rounds.TheLeafUnitRefreshes();
            var round = rounds.TheUpperUnitRefreshes();

            ThenTheForecastWasComputed(round, "The upper unit holds one item more");
        }

        [Test]
        public void Two_items_that_swapped_their_order_are_forecast_in_full()
        {
            rounds.TheUpperUnitHoldsASecondItem();
            GivenAQuietRoundSkippedTheForecast();

            rounds.TheTwoItemsOfTheUpperUnitSwapTheirOrder();
            var round = rounds.TheUpperUnitRefreshes();

            ThenTheForecastWasComputed(round, "The leaf unit now works on the other item first");
        }

        [Test]
        public void An_item_that_now_waits_for_another_is_forecast_in_full()
        {
            rounds.TheUpperUnitHoldsASecondItem();
            GivenAQuietRoundSkippedTheForecast();

            rounds.TheSecondItemNowWaitsForTheFirst();
            var round = rounds.TheLeafUnitRefreshes();

            ThenTheForecastWasComputed(round, "An item gained a dependency");
        }

        [Test]
        public async Task A_leaf_unit_that_now_works_on_more_items_at_once_is_forecast_in_full()
        {
            GivenAQuietRoundSkippedTheForecast();

            await rounds.TheLeafUnitNowWorksOnTwoItemsAtOnce();
            var round = rounds.TheLeafUnitRefreshes();

            ThenTheForecastWasComputed(round, "The leaf unit takes on two items at once instead of one");
        }

        [Test]
        public void A_leaf_unit_whose_throughput_changed_is_forecast_in_full()
        {
            GivenAQuietRoundSkippedTheForecast();

            rounds.TheLeafUnitDelivers(1, 0, 1, 1);
            var round = rounds.TheLeafUnitRefreshes();

            ThenTheForecastWasComputed(round, "The throughput the forecast is handed has one more day");
        }

        /// <summary>Whoever asks for a new forecast by hand gets one drawn, though the stored one is current.</summary>
        [Test]
        public async Task A_forecast_a_person_asks_for_is_computed_though_nothing_changed()
        {
            GivenAQuietRoundSkippedTheForecast();

            var asked = await rounds.APersonAsksForANewForecast();

            ThenTheForecastWasComputed(asked, "A person asked for a new forecast");
        }

        /// <summary>
        /// The forecast that is running read its inputs before the person asked. If it recorded them all the same, the one
        /// the person is owed would find them unchanged and skip.
        /// </summary>
        [Test]
        public async Task A_forecast_a_person_asks_for_while_another_runs_is_computed_after_it()
        {
            GivenAQuietRoundSkippedTheForecast();
            rounds.OneOfTheLeafItemsLeavesTheQuery();

            var recorded = await rounds.APersonAsksForANewForecastWhileTheOneOfARoundRuns();

            Assert.That(recorded.Select(entry => (entry.Success, entry.Skipped)), Is.EqualTo(new[] { (true, false), (true, false) }),
                "The forecast that was running and the one asked for meanwhile both have to compute, one after the other.");
        }

        /// <summary>
        /// The forecast of a unit covers everything its leaf units work on, so confirming it confirms the item of the other
        /// unit too. Only the first unit refreshes, so nothing else can have confirmed that item.
        /// </summary>
        [Test]
        public async Task A_skipped_forecast_reads_as_updated_at_its_round_also_for_an_item_of_another_upper_unit()
        {
            rounds.AnotherUpperUnitHoldsAnItemTheLeafUnitWorksOn();
            rounds.EveryUnitRefreshes();
            GivenAQuietRoundSkippedTheForecast();
            var before = await rounds.TheForecastsAReaderIsShown();

            var quiet = rounds.TheUpperUnitRefreshes();

            var after = await rounds.TheForecastsAReaderIsShown();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(quiet.WasSkipped, Is.True, $"Nothing the forecast reads changed: {quiet}");
                Assert.That(after.Keys, Is.EquivalentTo(BothUpperItems));
                Assert.That(after.Values.Select(shown => shown.LastUpdated), Is.All.EqualTo(rounds.TheLatestRoundWasAt),
                    "An item the round's forecast covers does not read as confirmed by it.");
                Assert.That(DatesOf(after), Is.EqualTo(DatesOf(before)), "Confirming a forecast changed its dates.");
            }
        }

        [Test]
        public async Task A_computed_forecast_reads_as_updated_at_its_round_with_its_new_dates()
        {
            rounds.EveryUnitRefreshes();
            var before = await rounds.TheForecastsAReaderIsShown();

            rounds.OneOfTheLeafItemsLeavesTheQuery();
            rounds.TheLeafUnitRefreshes();

            var after = await rounds.TheForecastsAReaderIsShown();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(after.Values.Select(shown => shown.LastUpdated), Is.EqualTo(new[] { rounds.TheLatestRoundWasAt }));
                Assert.That(DatesOf(after), Is.Not.EqualTo(DatesOf(before)), "An item left the query, yet the dates did not move.");
            }
        }

        /// <summary>A round that failed confirmed nothing, so nothing may read as confirmed by it.</summary>
        [Test]
        public async Task A_round_whose_forecast_failed_changes_nothing_a_reader_is_shown()
        {
            rounds.EveryUnitRefreshes();
            var before = await rounds.TheForecastsAReaderIsShown();

            rounds.TheThroughputCannotBeRead();
            var failed = rounds.TheLeafUnitRefreshes();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(failed.Recorded.Select(entry => (entry.Success, entry.Cancelled)), Is.EqualTo(new[] { (false, false) }), $"The forecast did not fail: {failed}");
                Assert.That(await rounds.TheForecastsAReaderIsShown(), Is.EqualTo(before));
            }
        }

        [Test]
        public async Task A_round_whose_forecast_was_stopped_changes_nothing_a_reader_is_shown()
        {
            rounds.EveryUnitRefreshes();
            var before = await rounds.TheForecastsAReaderIsShown();

            rounds.OneOfTheLeafItemsLeavesTheQuery();
            var stopped = await rounds.TheLeafUnitRefreshesAndItsForecastIsStopped();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(stopped.Recorded.Select(entry => (entry.Success, entry.Cancelled)), Is.EqualTo(new[] { (false, true) }), $"The forecast was not stopped: {stopped}");
                Assert.That(await rounds.TheForecastsAReaderIsShown(), Is.EqualTo(before));
            }
        }

        private static IEnumerable<(string Item, string Dates)> DatesOf(IReadOnlyDictionary<string, ForecastAsShown> shown)
            => shown.Select(item => (item.Key, item.Value.Dates)).OrderBy(item => item.Key, StringComparer.Ordinal);

        private static void ThenTheForecastWasComputed(ForecastOfARound round, string because)
            => Assert.That(round.WasComputed, Is.True, $"{because}, yet the stored forecast was taken for current: {round}");

        /// <summary>The skip has to be seen first: a quiet round that computes anyway cannot tell a doubt from no doubt at all.</summary>
        private void GivenAQuietRoundSkippedTheForecast()
        {
            rounds.EveryUnitRefreshes();
            var quiet = rounds.TheLeafUnitRefreshes();

            Assert.That(quiet.WasSkipped, Is.True, $"A round that changed nothing the forecast reads did not skip it: {quiet}");
        }
    }
}
