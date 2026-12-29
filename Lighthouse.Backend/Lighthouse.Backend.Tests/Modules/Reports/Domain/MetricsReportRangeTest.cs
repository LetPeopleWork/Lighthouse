using System.Text.Json;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Tests.Modules.Reports.Domain
{
    [TestFixture]
    public class MetricsReportRangeTest
    {
        [Test]
        public void The_days_end_today_and_both_ends_count()
        {
            var range = MetricsReportRange.Of(2).Value!;

            Assert.That(range.FirstDayUpTo(new DateOnly(2026, 10, 2)), Is.EqualTo(new DateOnly(2026, 10, 1)));
        }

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
    }
}
