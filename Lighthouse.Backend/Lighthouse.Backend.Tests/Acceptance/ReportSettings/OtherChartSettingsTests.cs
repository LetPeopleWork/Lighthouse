using System.Text.Json.Nodes;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Tests.Acceptance.ReportSettings
{
    /// <summary>
    /// The settings of the charts that only had a switch or a selector of their own: what a report stores for them, which chart
    /// takes which, and which values each one has.
    /// </summary>
    [TestFixture]
    public class OtherChartSettingsTests : ReportSettingsAtTheSchemaTest
    {
        private const string ReadTheOthers =
            "query Report($level: Int!, $number: Int!, $id: Int!) { unit(level: $level, number: $number) { report(id: $id) { report { metrics { sections { id chart settings { filtered wipLimitLine trendLine namedCycleTime percentilesOf horizonDays metric } } } } refusal { reason } } } }";

        private static readonly (string Member, object Value)[] OneValueOfEach =
        [
            ("filtered", true), ("wipLimitLine", false), ("trendLine", false),
            ("percentilesOf", "work-item-age"), ("horizonDays", 90), ("metric", "work-in-progress"),
        ];

        private static readonly string[] TheNewSettingsOfEachChart =
        [
            "throughput: filtered",
            "work-in-progress-over-time: wipLimitLine",
            "cumulative-flow: trendLine",
            "predictability-score: filtered",
            "percentiles-over-time: percentilesOf",
            "within-sle-over-time: horizonDays",
            "process-behaviour-over-time: metric",
            "throughput-process-behaviour: filtered",
        ];

        private static readonly string[] OnlyNotOnThisChart = ["SETTING_NOT_ON_THIS_CHART"];

        [Test]
        public async Task A_report_keeps_what_each_of_these_charts_is_set_to_show()
        {
            await GivenTheUnits();
            (string Chart, string Set)[] asked =
            [
                ("throughput", """ "filtered":true """),
                ("predictability-score", """ "filtered":false """),
                ("throughput-process-behaviour", """ "filtered":true """),
                ("work-in-progress-over-time", """ "wipLimitLine":false """),
                ("cumulative-flow", """ "trendLine":false """),
                ("time-per-state", """ "namedCycleTime":7 """),
                ("percentiles-over-time", """ "percentilesOf":"cycle-time-60" """),
                ("within-sle-over-time", """ "horizonDays":60 """),
                ("process-behaviour-over-time", """ "metric":"cycle-time" """),
            ];

            var created = await WhenCreated(Leaf, [.. asked.Select(one => Section(one.Chart, Settings(AsSettings(one.Set))))]);
            var id = CreatedIn(created);
            var read = await WhenAsked(Alex, ReadTheOthers, new Dictionary<string, object?>(Unit(Leaf)) { ["id"] = id });

            var answered = "[" + string.Join(',', asked.Select((one, at) => $$"""{"id":"s{{at + 1}}","chart":"{{one.Chart}}","settings":{ {{one.Set}} } }""")) + "]";
            var stored = "[" + string.Join(',', asked.Select((one, at) => $$"""{"id":"s{{at + 1}}","kind":"chart","settings":{"chart":"{{one.Chart}}",{{one.Set}} } }""")) + "]";
            using (Assert.EnterMultipleScope())
            {
                ThenTheyAre(SectionsIn(read), answered, "each section reads back as it was set, a switch that is off included.");
                ThenTheyAre(await TheStoredSections(id), stored, "the row holds the settings flat beside the chart, and nothing that was not set.");
            }
        }

        [Test]
        public async Task Each_chart_accepts_these_settings_only_where_it_has_them()
        {
            await GivenTheUnits();
            var accepted = new List<string>();
            var otherwise = new HashSet<string>();

            foreach (var chart in ReportChartCatalog.ChartsOn(LevelRole.FeatureLevel))
            {
                foreach (var (member, value) in OneValueOfEach)
                {
                    var outcome = OutcomeOf(await WhenCreated(Upper, Section(chart, Settings((member, value)))));
                    if (outcome == "accepted")
                    {
                        accepted.Add($"{chart}: {member}");
                    }
                    else
                    {
                        otherwise.Add(outcome);
                    }
                }
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(accepted, Is.EquivalentTo(TheNewSettingsOfEachChart), "WHAT: other charts take these settings. WHY: a setting stored for a chart that does not have it is one its author could not have set. HOW: judge every member against the chart it comes with.");
                Assert.That(otherwise, Is.EquivalentTo(OnlyNotOnThisChart), "WHAT: a setting a chart does not have is answered otherwise. WHY: the wizard words the refusal by its reason. HOW: refuse it as setting-not-on-this-chart.");
            }
        }

        [Test]
        public async Task Every_choice_a_chart_offers_on_the_Metrics_tab_can_be_stored()
        {
            await GivenTheUnits();
            (string Chart, string Member, object[] Values)[] choices =
            [
                ("percentiles-over-time", "percentilesOf", ["work-item-age", "cycle-time-30", "cycle-time-60", "cycle-time-90"]),
                ("within-sle-over-time", "horizonDays", [30, 60, 90]),
                ("process-behaviour-over-time", "metric", ["throughput", "work-item-age", "work-in-progress", "cycle-time", "arrivals", "feature-size"]),
            ];
            var notStored = new List<string>();

            foreach (var (chart, member, values) in choices)
            {
                foreach (var value in values)
                {
                    var answer = await WhenCreated(Upper, Section(chart, Settings((member, value))));
                    if (OutcomeOf(answer) != "accepted")
                    {
                        notStored.Add($"{member}={value}: {OutcomeOf(answer)}");
                    }
                }
            }

            Assert.That(notStored, Is.Empty, "WHAT: a choice of the Metrics tab is refused. WHY: an author picks among the same choices there and here. HOW: take each of them.");
        }

        [TestCase("percentiles-over-time", "percentilesOf", "cycle-time-45", TestName = "Percentiles of a horizon that is not offered are refused")]
        [TestCase("within-sle-over-time", "horizonDays", 45, TestName = "A horizon that is not offered is refused")]
        [TestCase("process-behaviour-over-time", "metric", "Velocity", TestName = "A measure that is not offered is refused")]
        [TestCase("process-behaviour-over-time", "metric", "feature-size", TestName = "Feature sizes are refused as the measure of a unit of the lowest level")]
        public async Task A_choice_outside_the_list_is_refused_and_nothing_is_stored(string chart, string member, object value)
        {
            await GivenTheUnits();

            var created = await WhenCreated(Leaf, Section("arrivals"), Section(chart, Settings((member, value))));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(OutcomeOf(created), Is.EqualTo("UNKNOWN_SELECTION"), $"WHAT: the creation was answered {created}. WHY: a value outside the closed list is refused, never stored. HOW: refuse with its reason.");
                Assert.That(await HowManyAreStored(), Is.Zero, "WHAT: a refused report was stored. WHY: a refusal changes nothing. HOW: judge every section before writing.");
            }
        }

        [Test]
        public async Task Saving_without_touching_the_settings_keeps_them_as_they_are_stored()
        {
            const string asStored =
                """
                [{"id":"s1","kind":"chart","settings":{"chart":"throughput","filtered":true}},
                 {"id":"s2","kind":"chart","settings":{"chart":"work-in-progress-over-time","wipLimitLine":false}},
                 {"id":"s3","kind":"chart","settings":{"chart":"arrivals"}}]
                """;
            await GivenTheUnits();
            await GivenAStoredReport(5, asStored);

            var edited = await WhenEdited(5, Section("throughput", id: "s1"), Section("work-in-progress-over-time", id: "s2"), Section("arrivals", id: "s3"));
            var read = await WhenAsked(Alex, ReadTheOthers, new Dictionary<string, object?>(Unit(Leaf)) { ["id"] = 5 });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(OutcomeOf(edited, "editReport"), Is.EqualTo("accepted"), $"WHAT: the edit was answered {edited}. WHY: sections sent as they are can be saved. HOW: take settings as optional.");
                ThenTheyAre(await TheStoredSections(5), asStored, "saving without a change changes nothing of the row.");
                ThenTheyAre(
                    SectionsIn(read),
                    """
                    [{"id":"s1","chart":"throughput","settings":{"filtered":true}},
                     {"id":"s2","chart":"work-in-progress-over-time","settings":{"wipLimitLine":false}},
                     {"id":"s3","chart":"arrivals"}]
                    """,
                    "what was saved is still what a reader gets.");
            }
        }

        private static (string Member, object Value)[] AsSettings(string set)
            => [.. JsonNode.Parse("{" + set + "}")!.AsObject().Select(member => (member.Key, (object)member.Value!))];
    }
}
