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

        [TestCase("work-item-aging", """{"ageLinesFrom":"cycle-time"}""", TestName = "Age lines drawn from Cycle Time can be asked for by name")]
        [TestCase("feature-size", """{"sizeAgainst":"cycle-time"}""", TestName = "Size against Cycle Time can be asked for by name")]
        public void The_choice_a_chart_starts_with_can_be_named(string chart, string asked)
        {
            Assert.That(MetricsReportChartSettings.For(chart, JsonElement.Parse(asked)).Code, Is.Null);
        }

        [TestCase("""{"states":"done"}""", TestName = "States that are no list are refused")]
        [TestCase("""{"states":[1]}""", TestName = "A state that is no word is refused")]
        public void States_are_a_list_of_words(string asked)
        {
            Assert.That(MetricsReportChartSettings.For("feature-size", JsonElement.Parse(asked)).Code, Is.EqualTo("unknown-selection"));
        }

        [Test]
        public void A_chart_nobody_knows_is_refused_before_its_settings_are_looked_at()
        {
            var asked = new AskedMetricsSection("no-such-chart", Settings: JsonElement.Parse("""{"sleLine":true}"""));

            var edited = MetricsReportSections.Read(JsonElement.Parse("[]"), LevelRole.Leaf).Edited([asked]);

            Assert.That(edited.Code, Is.EqualTo("unknown-chart"));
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
