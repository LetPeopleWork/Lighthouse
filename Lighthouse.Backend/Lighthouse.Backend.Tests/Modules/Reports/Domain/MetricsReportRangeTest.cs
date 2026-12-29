using System.Globalization;
using System.Text.Json;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Tests.Modules.Reports.Domain
{
    [TestFixture]
    public class MetricsReportRangeTest
    {
        [TestCase(1, "2028-03-01", "2028-03-01")]
        [TestCase(2, "2028-03-01", "2028-02-29", TestName = "The day before the first of March is the leap day")]
        [TestCase(366, "2028-12-31", "2028-01-01", TestName = "A leap year has one day more")]
        [TestCase(3650, "2026-10-02", "2016-10-05")]
        public void The_days_end_today_and_both_ends_count(int daysBack, string today, string firstDay)
        {
            var range = MetricsReportRange.Of(daysBack).Value!;

            Assert.That(range.FirstDayUpTo(Day(today)), Is.EqualTo(Day(firstDay)));
        }

        [TestCase("""{"daysBack":0}""")]
        [TestCase("""{"daysBack":3651}""")]
        [TestCase("""{"daysBack":90.5}""")]
        [TestCase("""{"daysBack":9000000000}""")]
        [TestCase("[90]")]
        [TestCase("null")]
        public void A_stored_range_this_version_cannot_work_out_days_from_is_none(string stored)
        {
            Assert.That(MetricsReportRange.Read(JsonElement.Parse(stored)), Is.Null);
        }

        [Test]
        public void A_row_without_a_range_has_none()
        {
            Assert.That(MetricsReportRange.Read(default), Is.Null);
        }

        private static DateOnly Day(string day) => DateOnly.Parse(day, CultureInfo.InvariantCulture);
    }
}
