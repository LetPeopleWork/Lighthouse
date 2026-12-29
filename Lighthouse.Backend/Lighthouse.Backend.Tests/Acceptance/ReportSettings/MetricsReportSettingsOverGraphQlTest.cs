using System.Text.Json.Nodes;

namespace Lighthouse.Backend.Tests.Acceptance.ReportSettings
{
    /// <summary>Which settings the server offers for each chart, held to the table the browser is tested with.</summary>
    [TestFixture]
    public class MetricsReportSettingsOverGraphQlTest : ReportSettingsAtTheSchemaTest
    {
        private const string Offered =
            "query ReportTemplates($level: Int!, $number: Int!) { unit(level: $level, number: $number) { reportTemplates { templates { templateKey charts { key settings } } } } }";

        [TestCase(Leaf, TestName = "A unit of the lowest level is offered for each chart the settings the browser knows")]
        [TestCase(Upper, TestName = "An upper unit is offered for each chart the settings the browser knows")]
        public async Task The_settings_offered_for_each_chart_are_those_the_browser_knows(int level)
        {
            await GivenTheUnits();

            var answer = await WhenAsked(Alex, Offered, Unit(level));

            var charts = JsonNode.Parse(answer)?["data"]?["unit"]?["reportTemplates"]?["templates"]?.AsArray()
                .Single(template => template!["templateKey"]!.GetValue<string>() == "metrics")!["charts"];
            Assert.That(charts, Is.Not.Null, $"WHAT: the choices were answered {answer}. WHY: the step Sections offers for a chart only the settings it has. HOW: answer the setting names of each chart.");
            var offered = charts!.AsArray()
                .Where(chart => chart!["settings"]!.AsArray().Count > 0)
                .Select(chart => Line(chart!["key"]!.GetValue<string>(), chart["settings"]!));
            var known = JsonNode.Parse(TheSample("report-chart-settings.json"))!.AsObject().Select(chart => Line(chart.Key, chart.Value!));
            Assert.That(offered, Is.EquivalentTo(known), $"WHAT: the choices were answered {answer}. WHY: the browser's tests read report-chart-settings.json and prove nothing about another table. HOW: change the file and the server's table together.");
        }

        private static string Line(string chart, JsonNode settings)
            => $"{chart}: {string.Join(' ', settings.AsArray().Select(name => name!.GetValue<string>()).Order(StringComparer.Ordinal))}";
    }
}
