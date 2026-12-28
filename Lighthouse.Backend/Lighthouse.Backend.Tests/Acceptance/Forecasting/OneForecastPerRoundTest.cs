using System.Globalization;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Tests.Acceptance.WriteBackOnMapping;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Acceptance.Forecasting
{
    /// <summary>
    /// The simulation behind a delivery date is not seeded, so drawing it twice for one unit returns two slightly
    /// different dates, and whoever is watching sees the date settle and then move. However many refreshes ask for a
    /// forecast in one round, each upper unit gets one.
    /// </summary>
    [TestFixture]
    public class OneForecastPerRoundTest
    {
        private RefreshesThatWriteBack refreshes = null!;

        [SetUp]
        public void SetUp()
        {
            refreshes = new RefreshesThatWriteBack();
            refreshes.TheForecastRunCompletesIn(10);
        }

        [TearDown]
        public void TearDown() => refreshes.Dispose();

        [Test]
        public async Task Refreshing_everything_draws_one_forecast_for_an_upper_unit_and_not_one_per_leaf_unit()
        {
            var unit = AnUpperUnitDeliveredByTwoLeafUnits("PROJ-1");

            await refreshes.TheScheduledRefreshOfEveryUnitRuns();

            ThenTheForecastWasDrawnOnceFor(unit);
        }

        [Test]
        public async Task Refreshing_everything_announces_a_new_delivery_date_once_for_each_upper_unit()
        {
            var first = AnUpperUnitDeliveredByTwoLeafUnits("PROJ-1");
            var second = AnUpperUnitDeliveredByTwoLeafUnits("PROJ-2");

            await refreshes.TheScheduledRefreshOfEveryUnitRuns();

            ThenANewDeliveryDateWasAnnouncedOnceForEachOf(first, second);
        }

        [Test]
        public async Task An_upper_unit_refreshed_while_its_leaf_unit_still_waits_settles_on_one_delivery_date()
        {
            var unit = refreshes.AnUpperUnitWhoseSizeAndForecastAreWrittenBack();
            refreshes.AnItemWhoseStoredSizeAndForecastAreBothOutOfDate(unit, "PROJ-1", size: 5);

            await refreshes.TheScheduledRefreshRunsTogetherWithTheOneOfItsLeafUnit(unit);

            using (Assert.EnterMultipleScope())
            {
                ThenTheForecastWasDrawnOnceFor(unit);
                ThenANewDeliveryDateWasAnnouncedOnceForEachOf(unit);
                Assert.That(
                    refreshes.Writes.SelectMany(write => write).Where(update => update.TargetFieldReference == RefreshesThatWriteBack.ForecastFieldReference).Select(update => update.Value),
                    Is.EqualTo(new[] { TestToday.FrozenNow.UtcDateTime.Date.AddDays(10).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) }),
                    $"A delivery date that reaches the tracker twice in one round is one somebody watches settle and then move. Writes: {refreshes.DescribeWrites()}");
            }
        }

        private UpperUnitThatWritesBack AnUpperUnitDeliveredByTwoLeafUnits(string referenceId)
        {
            var unit = refreshes.AnUpperUnitWhoseSizeAndForecastAreWrittenBack();
            refreshes.AnItemWhoseStoredSizeAndForecastAreBothOutOfDate(unit, referenceId, size: 3, furtherLeafUnits: 1);

            return unit;
        }

        private void ThenTheForecastWasDrawnOnceFor(UpperUnitThatWritesBack unit)
            => Assert.That(refreshes.TimesTheForecastWasDrawnFor(unit), Is.EqualTo(1),
                "A second run for the same unit moves the delivery date the first one just showed.");

        private void ThenANewDeliveryDateWasAnnouncedOnceForEachOf(params UpperUnitThatWritesBack[] units)
            => Assert.That(
                refreshes.Announcements.Of<PortfolioForecastsUpdated>().Select(announced => announced.PortfolioId),
                Is.EquivalentTo(units.Select(unit => unit.Id)),
                "What listens to this announcement, the delivery snapshot above all, records a round once per announcement.");
    }
}
