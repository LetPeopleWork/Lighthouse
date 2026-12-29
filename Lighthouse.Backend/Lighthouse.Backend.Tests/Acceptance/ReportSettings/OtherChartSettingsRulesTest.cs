using System.Text.Json;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Tests.Acceptance.ReportSettings
{
    /// <summary>The cases of the other charts' settings that the scenarios at the schema cannot ask for.</summary>
    [TestFixture]
    public class OtherChartSettingsRulesTest
    {
        [Test]
        public void A_stored_horizon_that_is_no_number_is_left_out_instead_of_breaking_the_report()
        {
            var read = MetricsReportChartSettings.Read("within-sle-over-time", JsonElement.Parse("""{"horizonDays":"60"}"""));

            Assert.That(read, Is.Null);
        }
    }
}
