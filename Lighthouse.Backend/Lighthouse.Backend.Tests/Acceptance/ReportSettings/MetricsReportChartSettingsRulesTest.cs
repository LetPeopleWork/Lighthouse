using System.Text.Json;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Tests.Acceptance.ReportSettings
{
    /// <summary>The cases of a section's settings that the scenarios at the schema do not tell apart.</summary>
    [TestFixture]
    public class MetricsReportChartSettingsRulesTest
    {
        [TestCase("work-item-aging", """{"percentileLines":[85,85]}""", "percentile-out-of-bounds", TestName = "A percentile picked twice is refused")]
        [TestCase("feature-size", """{"states":["done","done"]}""", "unknown-selection", TestName = "A state picked twice is refused")]
        public void A_list_holds_each_of_its_values_once(string chart, string asked, string reason)
        {
            Assert.That(MetricsReportChartSettings.For(chart, JsonElement.Parse(asked)).Code, Is.EqualTo(reason));
        }

        [Test]
        public void An_edit_of_the_title_alone_keeps_the_settings()
        {
            const string stored = """[{"id":"s1","kind":"chart","settings":{"chart":"work-item-aging","sleLine":true}}]""";

            var edited = MetricsReportSections.Read(JsonElement.Parse(stored), LevelRole.Leaf).Edited([new AskedMetricsSection("work-item-aging", "s1", "Ours")]).Value!;

            Assert.That(edited.Stored().GetRawText(), Is.EqualTo("""[{"id":"s1","kind":"chart","settings":{"chart":"work-item-aging","sleLine":true},"title":"Ours"}]"""));
        }
    }
}
