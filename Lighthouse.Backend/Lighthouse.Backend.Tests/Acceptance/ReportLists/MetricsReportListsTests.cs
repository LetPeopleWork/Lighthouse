using System.Text.Json.Nodes;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Reports.Domain;
using Lighthouse.Backend.Tests.Acceptance.ReportSettings;

namespace Lighthouse.Backend.Tests.Acceptance.ReportLists
{
    /// <summary>
    /// A section of a metrics report can show its chart, the list of the items behind it, or both. Which charts have a list and
    /// which columns a list can have is a closed list; what is outside it is refused and nothing is stored.
    /// </summary>
    [TestFixture]
    public class MetricsReportListsTests : ReportSettingsAtTheSchemaTest
    {
        private const string ReadTheLists =
            "query Report($level: Int!, $number: Int!, $id: Int!) { unit(level: $level, number: $number) { report(id: $id) { report { metrics { sections { id chart showChart list { columns orderBy descending first } } } } refusal { reason } } } }";

        private const string OfferedColumns =
            "query ReportTemplates($level: Int!, $number: Int!) { unit(level: $level, number: $number) { reportTemplates { templates { templateKey charts { key columns } } } } }";

        private static readonly string[] EveryListNamesAnItemBy = ["id", "name", "type", "state", "tags"];

        private static readonly string[] ChartsWithAList =
        [
            Scatterplot, Aging, "throughput", "work-in-progress-over-time", "total-work-item-age-over-time", "arrivals", "cumulative-flow",
            "blocked-over-time", "throughput-process-behaviour", "arrivals-process-behaviour", "work-in-progress-process-behaviour",
            "total-work-item-age-process-behaviour", "cycle-time-process-behaviour", "feature-size-process-behaviour", "work-distribution",
            FeatureSize, "estimation-vs-cycle-time",
        ];

        private static readonly bool[] TheChartsShown = [true, false, true, true, true];

        private static readonly string[] OnlyNoList = ["CHART_HAS_NO_LIST"];

        private static readonly bool[] OnlyTheListShown = [false];

        private static readonly string[] TheNewColumnsAndTheLaterOne = ["name", "state", "fromALaterVersion"];

        [Test]
        public async Task A_report_keeps_a_chart_with_its_list_a_list_alone_and_a_list_of_blocked_items()
        {
            await GivenTheUnits();

            var created = await WhenCreated(
                Leaf,
                Listed(Aging, AList(["name", "state", "workItemAge", "sleRisk", "field:12"], "sleRisk", descending: true, first: 5), showChart: true),
                Listed("throughput", AList(["name", "cycleTime"], "cycleTime", descending: false), showChart: false),
                Listed("blocked-over-time", AList(["name", "blockedSince"], "blockedSince", descending: true, first: 500)),
                Listed("arrivals", AList(["name"], "name", descending: false, first: 1)),
                Section("cumulative-flow"));
            var read = await WhenListsAreRead(CreatedIn(created));

            var sections = SectionsIn(read).AsArray();
            using (Assert.EnterMultipleScope())
            {
                ThenTheyAre(
                    ListsOf(sections),
                    """
                    [{"columns":["name","state","workItemAge","sleRisk","field:12"],"orderBy":"sleRisk","descending":true,"first":5},
                     {"columns":["name","cycleTime"],"orderBy":"cycleTime","descending":false},
                     {"columns":["name","blockedSince"],"orderBy":"blockedSince","descending":true,"first":500},
                     {"columns":["name"],"orderBy":"name","descending":false,"first":1},
                     null]
                    """,
                    "each list reads back as it was set, one without a count has none, and a section without a list has none.");
                Assert.That(ChartShownIn(sections), Is.EqualTo(TheChartsShown), $"WHAT: the report was answered {read}. WHY: a section that shows only its list draws no chart, and one that does not say draws it. HOW: store and answer showChart.");
            }
        }

        [Test]
        public async Task Only_a_chart_with_items_behind_it_accepts_a_list()
        {
            await GivenTheUnits();
            var accepted = new List<string>();
            var otherwise = new HashSet<string>();

            foreach (var chart in ReportChartCatalog.ChartsOn(LevelRole.FeatureLevel))
            {
                var outcome = OutcomeOf(await WhenCreated(Upper, Listed(chart, AList(["name"], "name"))));
                if (outcome == "accepted")
                {
                    accepted.Add(chart);
                }
                else
                {
                    otherwise.Add(outcome);
                }
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(accepted, Is.EquivalentTo(ChartsWithAList), "WHAT: other charts accept a list. WHY: a list shows the items a chart stands on, and a chart without items has none. HOW: judge the list against its chart.");
                Assert.That(await HowManyAreStored(), Is.EqualTo(accepted.Count), "WHAT: a report with a refused list was stored. WHY: a refusal changes nothing. HOW: judge every section before writing.");
                Assert.That(otherwise, Is.EquivalentTo(OnlyNoList), "WHAT: a list on a chart without one is answered otherwise. WHY: the wizard words the refusal by its reason. HOW: refuse it as chart-has-no-list.");
            }
        }

        [Test]
        public async Task A_column_is_accepted_only_where_it_can_hold_something()
        {
            await GivenTheUnits();
            (int Level, string Chart, string Column, bool Offered)[] cases =
            [
                .. EveryListNamesAnItemBy.Select(column => (Leaf, "throughput", column, true)),
                (Leaf, "throughput", "field:12", true),
                (Leaf, "throughput", "cycleTime", true),
                (Leaf, "throughput", "sleRisk", false),
                (Leaf, "throughput", "size", false),
                (Leaf, "throughput", "forecasts", false),
                (Leaf, "throughput", "velocity", false),
                (Leaf, "throughput", "field:", false),
                (Leaf, Aging, "sleRisk", true),
                (Upper, Aging, "sleRisk", false),
                (Leaf, Aging, "workItemAge", true),
                (Leaf, "arrivals", "workItemAge", true),
                (Leaf, "work-in-progress-over-time", "workItemAge", true),
                (Leaf, "blocked-over-time", "blockedSince", true),
                (Upper, "blocked-over-time", "blockedSince", true),
                (Upper, Aging, "blockedSince", true),
                (Upper, "throughput", "blockedSince", false),
                (Upper, FeatureSize, "size", true),
                (Leaf, FeatureSize, "size", true),
            ];
            var wrong = new List<string>();

            foreach (var (level, chart, column, offered) in cases)
            {
                string[] columns = column == "name" ? ["name"] : ["name", column];
                var outcome = OutcomeOf(await WhenCreated(level, Listed(chart, AList(columns, "name"))));
                var expected = offered ? "accepted" : "UNKNOWN_COLUMN";
                if (outcome != expected)
                {
                    wrong.Add($"level {level} {chart} {column}: {outcome}");
                }
            }

            Assert.That(wrong, Is.Empty, "WHAT: a column is judged otherwise. WHY: a column that can hold nothing for a chart is not offered. HOW: hold the columns per chart and level in one closed list.");
        }

        private static IEnumerable<TestCaseData> ListsThatCannotBeStored()
        {
            static TestCaseData Refused(string name, string reason, string[] columns, string orderBy, int? first = null)
                => new TestCaseData(AList(columns, orderBy, first: first), reason).SetName(name);

            yield return Refused("A list without a column is refused, its order naming a column it does not show", "ORDER_BY_COLUMN_NOT_SHOWN", [], "name");
            yield return Refused("A column named twice is refused", "UNKNOWN_COLUMN", ["name", "state", "name"], "name");
            yield return Refused("A list ordered by a column it does not show is refused", "ORDER_BY_COLUMN_NOT_SHOWN", ["name", "state"], "cycleTime");
            yield return Refused("A list of no rows is refused", "COUNT_OUT_OF_BOUNDS", ["name"], "name", 0);
            yield return Refused("A list of more than five hundred rows is refused", "COUNT_OUT_OF_BOUNDS", ["name"], "name", 501);
        }

        [TestCaseSource(nameof(ListsThatCannotBeStored))]
        public async Task A_list_that_cannot_be_drawn_is_refused_and_nothing_is_stored(Dictionary<string, object?> list, string reason)
        {
            await GivenTheUnits();

            var created = await WhenCreated(Leaf, Section("arrivals"), Listed("throughput", list));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(OutcomeOf(created), Is.EqualTo(reason), $"WHAT: the creation was answered {created}. WHY: what cannot be drawn is refused, never stored or put right in silence. HOW: refuse with its reason.");
                Assert.That(await HowManyAreStored(), Is.Zero, "WHAT: a refused report was stored. WHY: a refusal changes nothing. HOW: judge every section before writing.");
            }
        }

        [Test]
        public async Task A_section_with_neither_chart_nor_list_is_refused_also_on_a_stored_one()
        {
            await GivenTheUnits();
            await GivenAStoredReport(5, """[{"id":"s1","kind":"chart","settings":{"chart":"throughput"}}]""");
            var before = await TheStoredRow(5);
            var hidden = Section("throughput");
            hidden["showChart"] = false;

            var created = await WhenCreated(Leaf, hidden);
            var edited = await WhenEdited(5, new Dictionary<string, object?>(hidden) { ["id"] = "s1" });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(OutcomeOf(created), Is.EqualTo("SECTION_SHOWS_NOTHING"), $"WHAT: the creation was answered {created}. WHY: a section shows its chart, its list or both. HOW: refuse it.");
                Assert.That(OutcomeOf(edited, "editReport"), Is.EqualTo("SECTION_SHOWS_NOTHING"), $"WHAT: the edit was answered {edited}. WHY: the section has no list to show instead of its chart. HOW: judge the section as it would be stored.");
                Assert.That(await HowManyAreStored(), Is.EqualTo(1), "WHAT: a refused report was stored. WHY: a refusal changes nothing. HOW: judge before writing.");
                Assert.That(await TheStoredRow(5), Is.EqualTo(before), "WHAT: a refused edit changed the row. WHY: a refusal changes nothing. HOW: judge before writing.");
            }
        }

        [Test]
        public async Task An_edit_that_leaves_the_list_out_keeps_it()
        {
            await GivenTheUnits();
            var id = CreatedIn(await WhenCreated(Leaf, Listed("throughput", AList(["name", "cycleTime"], "cycleTime", first: 5), showChart: false)));
            await GivenTheReportHasTheTokenASaveSends(id);

            var edited = await WhenEdited(id, Section("throughput", title: "Ours", id: "s1"));
            var sections = SectionsIn(await WhenListsAreRead(id)).AsArray();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(OutcomeOf(edited, "editReport"), Is.EqualTo("accepted"), $"WHAT: the edit was answered {edited}. WHY: a section sent without a list keeps its own. HOW: take the list as optional.");
                ThenTheyAre(ListsOf(sections), """[{"columns":["name","cycleTime"],"orderBy":"cycleTime","descending":false,"first":5}]""", "a list that is left out stays as it is stored.");
                Assert.That(ChartShownIn(sections), Is.EqualTo(OnlyTheListShown), "WHAT: the chart is shown again. WHY: what an edit does not send stays. HOW: keep showChart when it is left out.");
            }
        }

        [Test]
        public async Task An_edit_with_no_list_in_so_many_words_removes_it_unless_nothing_would_be_left()
        {
            await GivenTheUnits();
            var withChart = CreatedIn(await WhenCreated(Leaf, Listed("throughput", AList(["name"], "name"))));
            var listAlone = CreatedIn(await WhenCreated(Leaf, Listed("throughput", AList(["name"], "name"), showChart: false)));
            await GivenTheReportHasTheTokenASaveSends(withChart);
            await GivenTheReportHasTheTokenASaveSends(listAlone);
            var before = await TheStoredRow(listAlone);

            var removed = await WhenEdited(withChart, WithoutItsList(Section("throughput", id: "s1")));
            var refused = await WhenEdited(listAlone, WithoutItsList(Section("throughput", id: "s1")));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(OutcomeOf(removed, "editReport"), Is.EqualTo("accepted"), $"WHAT: the edit was answered {removed}. WHY: the chart is still shown. HOW: remove the list.");
                ThenTheyAre(ListsOf(SectionsIn(await WhenListsAreRead(withChart)).AsArray()), "[null]", "a list sent as null is removed.");
                Assert.That(OutcomeOf(refused, "editReport"), Is.EqualTo("SECTION_SHOWS_NOTHING"), $"WHAT: the edit was answered {refused}. WHY: without its list the section shows nothing. HOW: judge the section as it would be stored.");
                Assert.That(await TheStoredRow(listAlone), Is.EqualTo(before), "WHAT: a refused edit changed the row. WHY: a refusal changes nothing. HOW: judge before writing.");
            }
        }

        [Test]
        public async Task A_stored_column_that_cannot_be_named_is_left_out_of_the_answer_and_kept_by_a_save()
        {
            await GivenTheUnits();
            var id = CreatedIn(await WhenCreated(Leaf, Listed("throughput", AList(["name", "cycleTime"], "name"), showChart: false)));
            var asALaterVersionLeftIt = await GivenAColumnOfALaterVersion(id, "fromALaterVersion");

            var read = await WhenListsAreRead(id);
            var edited = await WhenEdited(id, Section("throughput", id: "s1"));

            using (Assert.EnterMultipleScope())
            {
                ThenTheyAre(ListsOf(SectionsIn(read).AsArray()), """[{"columns":["name","cycleTime"],"orderBy":"name","descending":false}]""", "a column this version cannot name is skipped when read.");
                Assert.That(OutcomeOf(edited, "editReport"), Is.EqualTo("accepted"), $"WHAT: the edit was answered {edited}. WHY: a section sent without list and showChart keeps them. HOW: take both as optional.");
                ThenTheyAre(await TheStoredSections(id), asALaterVersionLeftIt, "saving without a change changes nothing of the section.");
            }

            await GivenTheReportHasTheTokenASaveSends(id);
            var changed = Section("throughput", id: "s1");
            changed["list"] = AList(["name", "state"], "state");
            var listChanged = await WhenEdited(id, changed);
            var afterAChange = TheColumnsIn(await TheStoredSections(id));

            await GivenTheReportHasTheTokenASaveSends(id);
            var gone = WithoutItsList(Section("throughput", id: "s1"));
            gone["showChart"] = true;
            var listRemoved = await WhenEdited(id, gone);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(OutcomeOf(listChanged, "editReport"), Is.EqualTo("accepted"), $"WHAT: the edit was answered {listChanged}. WHY: these columns are offered. HOW: take the changed list.");
                Assert.That(afterAChange?.Select(column => column!.GetValue<string>()), Is.EquivalentTo(TheNewColumnsAndTheLaterOne), "WHAT: a changed list lost or gained a column. WHY: the later version still shows what this one cannot name. HOW: replace the columns that can be named and keep the others.");
                Assert.That(OutcomeOf(listRemoved, "editReport"), Is.EqualTo("accepted"), $"WHAT: the edit was answered {listRemoved}. WHY: the chart is shown. HOW: remove the list.");
                Assert.That(TheColumnsIn(await TheStoredSections(id)), Is.Null, "WHAT: a removed list is still stored. WHY: the user took it away. HOW: remove it with all its columns.");
            }
        }

        [TestCase(Leaf, TestName = "A unit of the lowest level is offered columns that can hold something there")]
        [TestCase(Upper, TestName = "An upper unit is offered columns that can hold something there")]
        public async Task The_step_is_offered_the_columns_of_each_chart(int level)
        {
            await GivenTheUnits();

            var answer = await WhenAsked(Alex, OfferedColumns, Unit(level));

            var charts = JsonNode.Parse(answer)?["data"]?["unit"]?["reportTemplates"]?["templates"]?.AsArray()
                .Single(template => template!["templateKey"]!.GetValue<string>() == "metrics")!["charts"];
            Assert.That(charts, Is.Not.Null, $"WHAT: the choices were answered {answer}. WHY: the step Sections offers a list only where there is one. HOW: answer the columns of each chart.");
            var offered = charts!.AsArray().ToDictionary(
                chart => chart!["key"]!.GetValue<string>(),
                chart => chart!["columns"]!.AsArray().Select(column => column!.GetValue<string>()).ToArray());
            string[] With(string column) => [.. offered.Where(chart => chart.Value.Contains(column)).Select(chart => chart.Key)];
            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    offered.Where(chart => chart.Value.Length > 0).Select(chart => chart.Key),
                    Is.EquivalentTo(ChartsWithAList.Where(chart => level == Upper || chart != "feature-size-process-behaviour")),
                    "WHAT: other charts are offered columns. WHY: a chart without columns offers no list. HOW: answer none for a chart without items behind it.");
                Assert.That(offered.Values.Where(columns => columns.Length > 0 && EveryListNamesAnItemBy.Except(columns).Any()), Is.Empty, "WHAT: a list cannot name an item. WHY: every list offers these. HOW: offer them on every chart with a list.");
                if (level == Leaf)
                {
                    Assert.That(With("sleRisk"), Does.Contain(Aging).And.No.Member("throughput"), "WHAT: the SLE risk is offered wrongly. WHY: an item in progress has one, a finished one has none. HOW: offer it for items in progress.");
                }
                else
                {
                    Assert.That(With("sleRisk"), Is.Empty, "WHAT: an upper unit is offered the SLE risk. WHY: only the lowest level has it. HOW: leave it out there.");
                }

                Assert.That(With("blockedSince"), Is.EquivalentTo(new[] { Aging, "blocked-over-time" }), "WHAT: blocked since is offered wrongly. WHY: an open item of any level carries that date, a finished one does not. HOW: offer it on every level, for items in progress and blocked items.");
            }
        }

        private static Dictionary<string, object?> AList(string[] columns, string orderBy, bool descending = false, int? first = null)
        {
            var list = new Dictionary<string, object?> { ["columns"] = columns, ["orderBy"] = orderBy, ["descending"] = descending };
            if (first is not null)
            {
                list["first"] = first;
            }

            return list;
        }

        private static Dictionary<string, object?> Listed(string chart, Dictionary<string, object?> list, bool? showChart = null)
        {
            var section = Section(chart);
            section["list"] = list;
            if (showChart is not null)
            {
                section["showChart"] = showChart;
            }

            return section;
        }

        private Task<string> WhenListsAreRead(int id) => WhenAsked(Alex, ReadTheLists, new Dictionary<string, object?>(Unit(Leaf)) { ["id"] = id });

        // The column is added to the row as it was written, and the report gets the token a save sends back.
        private async Task<string> GivenAColumnOfALaterVersion(int id, string column)
        {
            var sections = string.Empty;
            await Seed(context =>
            {
                var report = context.Reports.Single(candidate => candidate.Id == id);
                var payload = JsonNode.Parse(report.TemplatePayloadJson)!;
                var columns = TheColumnsIn(payload);
                Assert.That(columns, Is.Not.Null, $"WHAT: the row holds no list of columns: {report.TemplatePayloadJson}. WHY: a list is stored with its section. HOW: store it.");
                columns!.Add(column);
                report.TemplatePayloadJson = payload.ToJsonString();
                sections = payload["sections"]!.ToJsonString();
            });
            await GivenTheReportHasTheTokenASaveSends(id);
            return sections;
        }

        private Task GivenTheReportHasTheTokenASaveSends(int id)
            => Seed(context => context.Reports.Single(report => report.Id == id).ConcurrencyToken = Guid.Parse(StoredToken));

        private static Dictionary<string, object?> WithoutItsList(Dictionary<string, object?> section)
        {
            section["list"] = null;
            return section;
        }

        private static JsonArray? TheColumnsIn(JsonNode? node) => node switch
        {
            JsonObject members => members["columns"] as JsonArray ?? members.Select(member => TheColumnsIn(member.Value)).FirstOrDefault(found => found is not null),
            JsonArray items => items.Select(TheColumnsIn).FirstOrDefault(found => found is not null),
            _ => null,
        };

        private static JsonArray ListsOf(JsonArray sections) => new([.. sections.Select(section => section!["list"]?.DeepClone())]);

        private static bool[] ChartShownIn(JsonArray sections) => [.. sections.Select(section => section!["showChart"]?.GetValue<bool>() ?? true)];
    }
}
