using NUnit.Framework;

namespace Lighthouse.Backend.Tests.API.Integration.PercentilesOverTime
{
    /// <summary>
    /// The window of the dashboard date range on the recorded over-time days, read through the history port over a
    /// real database and with no web host. Which windows are refused is pinned by OverTimeHistoryTest, and the
    /// words the address answers a refusal with by OverTimeRefusalResponseTest.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    [Category("epic-5427-percentiles-over-time")]
    public partial class Slice03bDateRangeTest
    {
        [TestCase(Series.Percentiles)]
        [TestCase(Series.ProcessBehavior)]
        public void AWindowInsideTheRecordedHistory_IsInclusiveAtBothEnds(Series series)
        {
            var days = GivenFiveConsecutiveRecordedDays();

            var recorded = WhenTheSeriesIsAskedFor(series, days[1], days[3]);

            Assert.That(recorded, Is.EqualTo(new[] { days[1], days[2], days[3] }));
        }

        [TestCase(Series.Percentiles)]
        [TestCase(Series.ProcessBehavior)]
        public void AStartDateAlone_ReturnsEveryRecordedDayOnOrAfterIt(Series series)
        {
            var days = GivenFiveConsecutiveRecordedDays();

            var recorded = WhenTheSeriesIsAskedFor(series, days[3], to: null);

            Assert.That(recorded, Is.EqualTo(new[] { days[3], days[4] }));
        }

        [TestCase(Series.Percentiles)]
        [TestCase(Series.ProcessBehavior)]
        public void AnEndDateAlone_ReturnsEveryRecordedDayOnOrBeforeIt(Series series)
        {
            var days = GivenFiveConsecutiveRecordedDays();

            var recorded = WhenTheSeriesIsAskedFor(series, from: null, days[1]);

            Assert.That(recorded, Is.EqualTo(new[] { days[0], days[1] }));
        }
    }
}
