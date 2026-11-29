using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Models
{
    /// <summary>The window a throughput history covers on an instance day, rolling or between fixed dates.</summary>
    [TestFixture]
    public class ThroughputSettingsWindowTest
    {
        private static readonly DateOnly Today = new(2026, 11, 29);

        [Test]
        public void A_rolling_window_ends_today_and_counts_its_history_days()
        {
            var window = ThroughputSettings.For(Today, 30, false, new DateTime(2026, 1, 1), new DateTime(2026, 2, 1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(window.StartDate, Is.EqualTo(new DateTime(2026, 10, 31, 0, 0, 0, DateTimeKind.Utc)));
                Assert.That(window.EndDate, Is.EqualTo(new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc)));
                Assert.That(window.NumberOfDays, Is.EqualTo(30));
            }
        }

        [Test]
        public void A_fixed_window_counts_both_its_first_and_its_last_day()
        {
            var window = ThroughputSettings.For(Today, 30, true, new DateTime(2026, 11, 1), new DateTime(2026, 11, 10));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(window.StartDate, Is.EqualTo(new DateTime(2026, 11, 1)));
                Assert.That(window.StartDate.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(window.EndDate, Is.EqualTo(new DateTime(2026, 11, 10)));
                Assert.That(window.NumberOfDays, Is.EqualTo(10));
            }
        }

        [Test]
        public void A_fixed_window_without_dates_falls_back_to_the_rolling_start_and_today()
        {
            var window = ThroughputSettings.For(Today, 7, true, null, null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(window.StartDate, Is.EqualTo(new DateTime(2026, 11, 23, 0, 0, 0, DateTimeKind.Utc)));
                Assert.That(window.EndDate, Is.EqualTo(new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc)));
                Assert.That(window.NumberOfDays, Is.EqualTo(7));
            }
        }
    }
}
