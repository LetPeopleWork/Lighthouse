using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ReportSettings
{
    /// <summary>
    /// The scenarios of what each section of a metrics report shows and is called, asked through the schema over a database
    /// of the scenario's own.
    /// </summary>
    public abstract class ReportSettingsAtTheSchemaTest : GraphQlAtThePortTest
    {
        protected const string Scatterplot = "cycle-time-scatterplot";

        protected const string Aging = "work-item-aging";

        protected const string FeatureSize = "feature-size";

        protected const int Leaf = 1;

        protected const int Upper = 3;

        protected const string StoredToken = "11111111-1111-1111-1111-111111111111";

        private const string Members = "sleLine percentileLines hideOutliers namedCycleTime ageLinesFrom background sizeAgainst states";

        private const string Content = "id concurrencyToken metrics { sections { id chart title settings { " + Members + " } } }";

        private const string ReadOne =
            "query Report($level: Int!, $number: Int!, $id: Int!) { unit(level: $level, number: $number) { report(id: $id) { report { " + Content + " } refusal { reason } } } }";

        private const string CreateOne =
            "mutation CreateReport($unit: UnitKey!, $report: NewReport!) { createReport(unit: $unit, report: $report) { report { id } refusal { reason } } }";

        private const string EditOne =
            "mutation EditReport($unit: UnitKey!, $id: Int!, $edit: ReportEdit!) { editReport(unit: $unit, id: $id, edit: $edit) { report { " + Content + " } refusal { reason } } }";

        private readonly FakeLighthouseClock clock = new(new(2026, 10, 2, 7, 0, 0, TimeSpan.Zero), TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich"));

        protected static int NumberOn(int level) => level == Leaf ? 7 : 12;

        protected async Task GivenTheUnits()
        {
            await GivenAccessRulesAreOn(services =>
            {
                services.AddSingleton<ILighthouseClock>(clock);
                services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = true, GroupClaimName = "groups" }));

                var lighthouse = new ServiceCollection().AddReports();
                services.RemoveAll<IReportTemplate>();
                foreach (var type in lighthouse.Where(registration => registration.ServiceType == typeof(IReportTemplate)))
                {
                    services.Add(type);
                }

                services.TryAdd(lighthouse.Where(registration => registration.ServiceType != typeof(IReportTemplate)));
            });
            await GivenAUnit(Leaf, NumberOn(Leaf));
            await GivenAUnit(Upper, NumberOn(Upper));
        }

        /// <summary>A metrics report of the leaf unit as this or another version of Lighthouse left it on the row.</summary>
        protected async Task GivenAStoredReport(int id, string sections)
        {
            var report = new ReportToStore(id, "How we are doing") { Template = "metrics", ShownMetricKeys = ["s1", "s2"] }.On(new UnitId(LevelId.FromNumber(Leaf), NumberOn(Leaf)));
            report.TemplatePayloadJson = """{"range":{"daysBack":90},"sections":""" + sections + "}";
            await Seed(context => context.Reports.Add(report));
            await InTheDatabase(context => context.Database.ExecuteSqlAsync($"UPDATE \"Reports\" SET \"ConcurrencyToken\" = {StoredToken} WHERE \"Id\" = {id}"));
        }

        protected static Dictionary<string, object?> Section(string chart, object? settings = null, string? title = null, string? id = null)
        {
            var section = new Dictionary<string, object?> { ["chart"] = chart };
            if (id is not null)
            {
                section["id"] = id;
            }

            if (title is not null)
            {
                section["title"] = title;
            }

            if (settings is not null)
            {
                section["settings"] = settings;
            }

            return section;
        }

        protected static Dictionary<string, object?> Settings(params (string Member, object Value)[] set) => set.ToDictionary(one => one.Member, one => (object?)one.Value);

        protected static Dictionary<string, object?> Unit(int level) => new() { ["level"] = level, ["number"] = NumberOn(level) };

        protected Task<string> WhenCreated(int level, params Dictionary<string, object?>[] sections)
            => WhenAsked(Alex, CreateOne, new Dictionary<string, object?>
            {
                ["unit"] = Unit(level),
                ["report"] = new Dictionary<string, object?>
                {
                    ["templateKey"] = "metrics",
                    ["name"] = "How we are doing",
                    ["shownMetricKeys"] = Array.Empty<string>(),
                    ["metrics"] = new Dictionary<string, object?> { ["daysBack"] = 90, ["sections"] = sections },
                },
            });

        protected Task<string> WhenRead(int id) => WhenAsked(Alex, ReadOne, new Dictionary<string, object?>(Unit(Leaf)) { ["id"] = id });

        protected Task<string> WhenEdited(int id, params Dictionary<string, object?>[] sections)
            => WhenAsked(Alex, EditOne, new Dictionary<string, object?>
            {
                ["unit"] = Unit(Leaf),
                ["id"] = id,
                ["edit"] = new Dictionary<string, object?>
                {
                    ["name"] = "How we are doing",
                    ["shownMetricKeys"] = Array.Empty<string>(),
                    ["concurrencyToken"] = StoredToken,
                    ["metrics"] = new Dictionary<string, object?> { ["sections"] = sections },
                },
            });

        /// <summary>The id of the report just created, or a failure that shows what was answered instead.</summary>
        protected static int CreatedIn(string answer)
        {
            var id = JsonNode.Parse(answer)?["data"]?["createReport"]?["report"]?["id"]?.GetValue<int>();
            Assert.That(id, Is.Not.Null, $"WHAT: the creation was answered {answer}. WHY: these settings and titles are allowed. HOW: take a title and settings with each section.");
            return id!.Value;
        }

        protected static string OutcomeOf(string answer, string mutation = "createReport")
            => JsonNode.Parse(answer)?["data"]?[mutation] is { } payload ? payload["refusal"]?["reason"]?.GetValue<string>() ?? "accepted" : answer;

        /// <summary>The sections answered, without the members that are not set, however the answer writes an unset one.</summary>
        protected static JsonNode SectionsIn(string answer)
        {
            var sections = JsonNode.Parse(answer)?["data"]?["unit"]?["report"]?["report"]?["metrics"]?["sections"];
            Assert.That(sections, Is.Not.Null, $"WHAT: the report was answered {answer}. WHY: each section says its title and settings. HOW: answer the members title and settings of a section.");
            return new JsonArray([.. sections!.AsArray().Select(section => WithoutUnset(section!.AsObject()))]);
        }

        private static JsonObject? WithoutUnset(JsonObject members)
        {
            var kept = new JsonObject();
            foreach (var (name, value) in members)
            {
                var trimmed = value is JsonObject inner ? WithoutUnset(inner) : value?.DeepClone();
                if (trimmed is not null)
                {
                    kept[name] = trimmed;
                }
            }

            return kept.Count == 0 ? null : kept;
        }

        protected static void ThenTheyAre(JsonNode actual, string expected, string why)
            => Assert.That(JsonNode.DeepEquals(actual, JsonNode.Parse(expected)), Is.True, $"WHAT: found {actual.ToJsonString()}, expected {expected}. WHY: {why}");

        protected Task<JsonNode> TheStoredSections(int id)
            => InTheDatabase(async context => JsonNode.Parse((await context.Reports.AsNoTracking().SingleAsync(report => report.Id == id)).TemplatePayloadJson)!["sections"]!.DeepClone());

        protected Task<string> TheStoredRow(int id)
            => InTheDatabase(async context =>
            {
                var report = await context.Reports.AsNoTracking().SingleAsync(candidate => candidate.Id == id);
                return $"{report.Name} {report.ShownMetricKeysJson} {report.TemplatePayloadJson} {report.ConcurrencyToken}";
            });

        protected Task<int> HowManyAreStored() => InTheDatabase(context => context.Reports.CountAsync());

        private async Task<T> InTheDatabase<T>(Func<LighthouseAppContext, Task<T>> step)
        {
            using var scope = TheHarness.NewScope();
            return await step(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }
    }

    /// <summary>
    /// A section of a metrics report keeps what its chart is set to show and a title of the user's own. A setting a chart does
    /// not have is refused, and what a later version stored is still there after an edit.
    /// </summary>
    [TestFixture]
    public class MetricsReportSettingsTests : ReportSettingsAtTheSchemaTest
    {
        private const string AsALaterVersionLeftIt =
            """
            [{"id":"s1","kind":"chart","title":"Ours","accent":"teal","settings":{"chart":"cycle-time-scatterplot","sleLine":false,"hideOutliers":"sometimes","futureThing":{"a":1}}},
             {"id":"s2","kind":"chart","settings":{"chart":"work-item-aging","sleLine":true,"background":"aurora","ageLinesFrom":"work-item-age"}}]
            """;

        private static readonly int[] EveryPercentile = [50, 70, 85, 95];

        private static readonly string[] EveryState = ["to-do", "doing", "done"];

        private static readonly int[] EightyFifth = [85];

        private static readonly string[] DoneAlone = ["done"];

        private static readonly string[] DoneAndAnUnknownState = ["done", "later"];

        private static readonly int[] AlsoAPercentileOfOnesOwn = [50, 80];

        private static readonly string[] Charts =
        [
            Scatterplot, Aging, "throughput", "work-in-progress-over-time", "total-work-item-age-over-time", "arrivals", "cumulative-flow",
            "load-balance-matrix", "time-per-state", "blocked-over-time", "predictability-score", "percentiles-over-time", "within-sle-over-time",
            "process-behaviour-over-time", "throughput-process-behaviour", "arrivals-process-behaviour", "work-in-progress-process-behaviour",
            "total-work-item-age-process-behaviour", "cycle-time-process-behaviour", "feature-size-process-behaviour", "work-distribution",
            FeatureSize, "estimation-vs-cycle-time",
        ];

        private static readonly (string Member, object Value)[] OneValueOfEachSetting =
        [
            ("sleLine", true), ("percentileLines", EightyFifth), ("hideOutliers", false), ("namedCycleTime", 7),
            ("ageLinesFrom", "work-item-age"), ("background", "pace-percentiles"), ("sizeAgainst", "closed-date"), ("states", DoneAlone),
        ];

        private static readonly string[] TheSettingsEachChartHas =
        [
            "cycle-time-scatterplot: sleLine percentileLines hideOutliers namedCycleTime",
            "work-item-aging: sleLine percentileLines ageLinesFrom background",
            "feature-size: percentileLines sizeAgainst states",
            "time-per-state: namedCycleTime",
        ];

        private static readonly string[] OnlyNotOnThisChart = ["SETTING_NOT_ON_THIS_CHART"];

        [Test]
        public async Task A_report_keeps_each_sections_own_title_and_settings_also_for_the_same_chart_twice()
        {
            await GivenTheUnits();

            var created = await WhenCreated(
                Leaf,
                Section(Scatterplot, Settings(("sleLine", false), ("percentileLines", EveryPercentile), ("hideOutliers", false), ("namedCycleTime", 7)), "  Lead time  "),
                Section(Scatterplot, Settings(("sleLine", true), ("percentileLines", Array.Empty<int>()), ("hideOutliers", true)), "   "),
                Section(Aging, Settings(("sleLine", true), ("ageLinesFrom", "work-item-age"), ("background", "pace-percentiles"))),
                Section(FeatureSize, Settings(("sizeAgainst", "estimate"), ("states", EveryState))),
                Section("throughput", title: new string('x', Report.LongestName)));
            var id = CreatedIn(created);

            var read = await WhenRead(id);

            var longest = new string('x', Report.LongestName);
            const string first = """ "sleLine":false,"percentileLines":[50,70,85,95],"hideOutliers":false,"namedCycleTime":7 """;
            const string second = """ "sleLine":true,"percentileLines":[],"hideOutliers":true """;
            const string aging = """ "sleLine":true,"ageLinesFrom":"work-item-age","background":"pace-percentiles" """;
            const string size = """ "sizeAgainst":"estimate","states":["to-do","doing","done"] """;
            var answered = $$"""
                [{"id":"s1","chart":"{{Scatterplot}}","title":"Lead time","settings":{ {{first}} } },
                 {"id":"s2","chart":"{{Scatterplot}}","settings":{ {{second}} } },
                 {"id":"s3","chart":"{{Aging}}","settings":{ {{aging}} } },
                 {"id":"s4","chart":"{{FeatureSize}}","settings":{ {{size}} } },
                 {"id":"s5","chart":"throughput","title":"{{longest}}"}]
                """;
            var stored = $$"""
                [{"id":"s1","kind":"chart","title":"Lead time","settings":{"chart":"{{Scatterplot}}",{{first}} } },
                 {"id":"s2","kind":"chart","settings":{"chart":"{{Scatterplot}}",{{second}} } },
                 {"id":"s3","kind":"chart","settings":{"chart":"{{Aging}}",{{aging}} } },
                 {"id":"s4","kind":"chart","settings":{"chart":"{{FeatureSize}}",{{size}} } },
                 {"id":"s5","kind":"chart","title":"{{longest}}","settings":{"chart":"throughput"} }]
                """;
            using (Assert.EnterMultipleScope())
            {
                ThenTheyAre(SectionsIn(read), answered, "each section reads back as it was set, a title without the spaces around it, and a blank title is no title.");
                ThenTheyAre(await TheStoredSections(id), stored, "the row holds the settings flat beside the chart, the title on the section, and nothing that was not set.");
            }
        }

        [Test]
        public async Task Each_chart_accepts_exactly_the_settings_it_has()
        {
            await GivenTheUnits();
            var accepted = new List<string>();
            var otherwise = new HashSet<string>();

            foreach (var chart in Charts)
            {
                var taken = new List<string>();
                foreach (var (member, value) in OneValueOfEachSetting)
                {
                    var outcome = OutcomeOf(await WhenCreated(Upper, Section(chart, Settings((member, value)))));
                    if (outcome == "accepted")
                    {
                        taken.Add(member);
                    }
                    else
                    {
                        otherwise.Add(outcome);
                    }
                }

                if (taken.Count > 0)
                {
                    accepted.Add($"{chart}: {string.Join(' ', taken)}");
                }
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(accepted, Is.EquivalentTo(TheSettingsEachChartHas), "WHAT: other settings are accepted. WHY: a setting stored for a chart that does not have it is one its author could not have set. HOW: judge every member against the chart it comes with.");
                Assert.That(otherwise, Is.EquivalentTo(OnlyNotOnThisChart), "WHAT: a setting a chart does not have is answered otherwise. WHY: the wizard words the refusal by its reason. HOW: refuse it as setting-not-on-this-chart.");
            }
        }

        private static IEnumerable<TestCaseData> WhatCannotBeStored()
        {
            static TestCaseData Refused(string name, string chart, string reason, string? member, object? value, string? title = null)
                => new TestCaseData(chart, member, value, title, reason).SetName(name);

            yield return Refused("A source of age lines outside the list is refused", Aging, "UNKNOWN_SELECTION", "ageLinesFrom", "yesterday");
            yield return Refused("A background outside the list is refused", Aging, "UNKNOWN_SELECTION", "background", "rainbow");
            yield return Refused("A measure of size outside the list is refused", FeatureSize, "UNKNOWN_SELECTION", "sizeAgainst", "points");
            yield return Refused("A state outside the list is refused beside a known one", FeatureSize, "UNKNOWN_SELECTION", "states", DoneAndAnUnknownState);
            yield return Refused("A named Cycle Time that can have no such id is refused", Scatterplot, "UNKNOWN_SELECTION", "namedCycleTime", 0);
            yield return Refused("A percentile of the user's own is refused beside a regular one", Scatterplot, "PERCENTILE_OUT_OF_BOUNDS", "percentileLines", AlsoAPercentileOfOnesOwn);
            yield return Refused("No state at all is refused", FeatureSize, "NOTHING_SELECTED", "states", Array.Empty<string>());
            yield return Refused("A title longer than a report's name may be is refused", "throughput", "TITLE_TOO_LONG", null, null, new string('x', Report.LongestName + 1));
        }

        [TestCaseSource(nameof(WhatCannotBeStored))]
        public async Task A_value_that_cannot_be_drawn_is_refused_and_nothing_is_stored(string chart, string? member, object? value, string? title, string reason)
        {
            await GivenTheUnits();
            var settings = member is null ? null : Settings((member, value!));

            var created = await WhenCreated(Leaf, Section("arrivals", title: "Fine"), Section(chart, settings, title));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(OutcomeOf(created), Is.EqualTo(reason), $"WHAT: the creation was answered {created}. WHY: a value outside the closed list is refused, never stored and never put right in silence. HOW: refuse with its reason.");
                Assert.That(await HowManyAreStored(), Is.Zero, "WHAT: a refused report was stored. WHY: a refusal changes nothing, the sections that were fine included. HOW: judge every section before writing.");
            }
        }

        [Test]
        public async Task What_this_version_cannot_read_is_left_out_of_the_answer_and_kept_by_an_edit_that_names_no_settings()
        {
            await GivenTheUnits();
            await GivenAStoredReport(5, AsALaterVersionLeftIt);
            var before = await TheStoredRow(5);

            var read = await WhenRead(5);
            var afterReading = await TheStoredRow(5);
            var edited = await WhenEdited(5, Section(Scatterplot, id: "s1"), Section(Aging, id: "s2"));

            using (Assert.EnterMultipleScope())
            {
                ThenTheyAre(
                    SectionsIn(read),
                    """
                    [{"id":"s1","chart":"cycle-time-scatterplot","title":"Ours","settings":{"sleLine":false}},
                     {"id":"s2","chart":"work-item-aging","settings":{"sleLine":true,"ageLinesFrom":"work-item-age"}}]
                    """,
                    "a value of a later version is skipped when read, and the rest is shown.");
                Assert.That(afterReading, Is.EqualTo(before), "WHAT: reading changed the row. WHY: the later version still shows what this one skips. HOW: skip in the answer only.");
                Assert.That(OutcomeOf(edited, "editReport"), Is.EqualTo("accepted"), $"WHAT: the edit was answered {edited}. WHY: a section sent without settings keeps them. HOW: take title and settings as optional.");
                ThenTheyAre(await TheStoredSections(5), AsALaterVersionLeftIt, "a section sent without title and settings is stored as it was.");
            }
        }

        [Test]
        public async Task Sent_settings_replace_the_readable_ones_and_keep_what_this_version_cannot_read()
        {
            await GivenTheUnits();
            await GivenAStoredReport(5, AsALaterVersionLeftIt);

            var edited = await WhenEdited(
                5,
                Section(Scatterplot, Settings(("percentileLines", EightyFifth)), title: "", id: "s1"),
                Section(Aging, Settings(("background", "off")), title: " Ageing now ", id: "s2"));
            var stored = await TheStoredSections(5);
            var read = await WhenRead(5);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(OutcomeOf(edited, "editReport"), Is.EqualTo("accepted"), $"WHAT: the edit was answered {edited}. WHY: these settings are allowed. HOW: take them with each section.");
                ThenTheyAre(
                    stored,
                    """
                    [{"id":"s1","kind":"chart","accent":"teal","settings":{"chart":"cycle-time-scatterplot","percentileLines":[85],"hideOutliers":"sometimes","futureThing":{"a":1}}},
                     {"id":"s2","kind":"chart","title":"Ageing now","settings":{"chart":"work-item-aging","background":"off"}}]
                    """,
                    "sent settings replace the readable ones and remove those not sent, an empty title removes the title, and what cannot be read or named stays.");
                ThenTheyAre(
                    SectionsIn(read),
                    """
                    [{"id":"s1","chart":"cycle-time-scatterplot","settings":{"percentileLines":[85]}},
                     {"id":"s2","chart":"work-item-aging","title":"Ageing now","settings":{"background":"off"}}]
                    """,
                    "what an edit stores reads back as sent.");
            }
        }

        [Test]
        public async Task An_edit_with_one_wrong_setting_changes_nothing()
        {
            await GivenTheUnits();
            await GivenAStoredReport(5, AsALaterVersionLeftIt);
            var before = await TheStoredRow(5);

            var edited = await WhenEdited(
                5,
                Section(Scatterplot, Settings(("sleLine", true)), "Renamed", "s1"),
                Section(Aging, Settings(("hideOutliers", true)), id: "s2"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(OutcomeOf(edited, "editReport"), Is.EqualTo("SETTING_NOT_ON_THIS_CHART"), $"WHAT: the edit was answered {edited}. WHY: Work Item Aging has no outliers to hide. HOW: refuse it.");
                Assert.That(await TheStoredRow(5), Is.EqualTo(before), "WHAT: a refused edit changed the row. WHY: nothing of it may be stored. HOW: judge every section before writing.");
            }
        }
    }
}
