using System.Text.Json.Nodes;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.Acceptance.GraphQl;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ReportStarts
{
    /// <summary>A metrics report offered and created for several units at once, asked through the schema.</summary>
    [TestFixture]
    public class MetricsReportsForSeveralUnitsOverGraphQlTest : GraphQlAtThePortTest
    {
        private const string CreateSeveral =
            "mutation CreateReports($units: [UnitKey!]!, $report: NewReport!) { createReports(units: $units, report: $report) { outcomes { level number reportId refusal { reason } } refusal { reason } } }";

        private const string ReadOne =
            "query Report($level: Int!, $number: Int!, $id: Int!) { unit(level: $level, number: $number) { report(id: $id) { report { name notesInPdf metrics { daysBack sections { chart title showChart settings { sleLine percentileLines } list { columns orderBy descending first } } } } } } }";

        private static readonly (int Level, int Number)[] ThreeUnits = [(1, 7), (3, 12), (1, 8)];

        private static readonly int[] Percentiles = [50, 85];

        private static readonly string[] Columns = ["name", "workItemAge"];

        private static readonly string[] BothTypes = ["metrics", "then-and-now"];

        private static readonly string[] AllCreated = ["1/7 created", "3/12 created", "1/8 created"];

        private static readonly string[] OnlyTheUpperUnit = ["1/7 CHART_NOT_ON_THIS_LEVEL", "3/12 created", "1/8 CHART_NOT_ON_THIS_LEVEL"];

        private readonly FakeLighthouseClock clock = new(new(2026, 10, 2, 7, 0, 0, TimeSpan.Zero), TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich"));

        [Test]
        public async Task A_metrics_report_is_offered_for_several_units()
        {
            await GivenTheUnits();

            var options = await WhenAsked(Alex, "{ reportCreationOptions { templates { templateKey } } }");

            var offered = JsonNode.Parse(options)?["data"]?["reportCreationOptions"]?["templates"]?.AsArray().Select(template => template!["templateKey"]!.GetValue<string>());
            Assert.That(offered, Is.EquivalentTo(BothTypes), $"WHAT: the choices for several units were answered {options}. WHY: a metrics report can be made for several units at once. HOW: no longer hold the type to one unit.");
        }

        [Test]
        public async Task The_choices_say_the_charts_of_a_metrics_report_for_each_level_with_their_settings_and_columns()
        {
            await GivenTheUnits();
            const string chart = "{ key settings columns }";

            var options = await WhenAsked(Alex, "{ reportCreationOptions { templates { templateKey charts { leaf " + chart + " upper " + chart + " } } } }");

            foreach (var (role, level, number) in new[] { ("leaf", 1, 7), ("upper", 3, 12) })
            {
                var ofTheUnit = await WhenAsked(Alex, "query Offered($level: Int!, $number: Int!) { unit(level: $level, number: $number) { reportTemplates { templates { templateKey charts " + chart + " } } } }", Unit(level, number));
                foreach (var type in BothTypes)
                {
                    var expected = TemplateIn(JsonNode.Parse(ofTheUnit)?["data"]?["unit"]?["reportTemplates"], type)?["charts"];
                    var actual = TemplateIn(JsonNode.Parse(options)?["data"]?["reportCreationOptions"], type)?["charts"]?[role];
                    Assert.That(actual is not null && JsonNode.DeepEquals(actual, expected), Is.True, $"WHAT: the choices for several units were answered {options}. WHY: the wizard offers what each level has, the same as for one unit of it, and {type} has {expected?.ToJsonString()} on the {role} level. HOW: say the charts per level role beside the metric keys.");
                }
            }
        }

        private static JsonNode? TemplateIn(JsonNode? offered, string type)
            => offered?["templates"]?.AsArray().SingleOrDefault(template => template!["templateKey"]!.GetValue<string>() == type);

        [Test]
        public async Task Each_unit_gets_the_same_title_settings_list_and_choice_about_notes()
        {
            await GivenTheUnits();

            var outcomes = await WhenCreatedForSeveral(TheReport());

            Assert.That(outcomes.Select(Said), Is.EqualTo(AllCreated), "WHAT: the run was answered otherwise. WHY: every picked unit gets the report. HOW: create one report per unit.");
            var expected = JsonNode.Parse(
                """
                {"name":"Daily","notesInPdf":"WITH_NAMES","metrics":{"daysBack":30,"sections":[
                  {"chart":"work-item-aging","title":"Look here","showChart":false,"settings":{"sleLine":true,"percentileLines":[50,85]},"list":{"columns":["name","workItemAge"],"orderBy":"workItemAge","descending":true,"first":5}}]}}
                """);
            foreach (var outcome in outcomes)
            {
                var read = await WhenAsked(Alex, ReadOne, new Dictionary<string, object?>(Unit(outcome!["level"]!.GetValue<int>(), outcome["number"]!.GetValue<int>())) { ["id"] = outcome["reportId"]!.GetValue<int>() });
                var report = JsonNode.Parse(read)?["data"]?["unit"]?["report"]?["report"];
                Assert.That(JsonNode.DeepEquals(report, expected), Is.True, $"WHAT: a report of the run was answered {read}. WHY: every unit gets the title, settings, list and choice about notes that were asked for. HOW: hand the whole request to each unit.");
            }
        }

        [Test]
        public async Task A_unit_that_cannot_have_a_chart_is_refused_with_the_reason_and_the_others_are_created()
        {
            await GivenTheUnits();
            var report = TheReport();
            report["metrics"] = new Dictionary<string, object?>
            {
                ["daysBack"] = 90,
                ["sections"] = new List<Dictionary<string, object?>> { new() { ["chart"] = "feature-size-process-behaviour" } },
            };

            var outcomes = await WhenCreatedForSeveral(report);

            Assert.That(outcomes.Select(Said), Is.EqualTo(OnlyTheUpperUnit), "WHAT: the run was answered otherwise. WHY: a refused unit is told why and stops no other. HOW: judge and refuse per unit.");
        }

        private async Task<JsonArray> WhenCreatedForSeveral(Dictionary<string, object?> report)
        {
            var run = await WhenAsked(Alex, CreateSeveral, new Dictionary<string, object?> { ["units"] = ThreeUnits.Select(unit => Unit(unit.Level, unit.Number)).ToList(), ["report"] = report });
            var outcomes = JsonNode.Parse(run)?["data"]?["createReports"]?["outcomes"]?.AsArray();
            Assert.That(outcomes, Has.Count.EqualTo(ThreeUnits.Length), $"WHAT: the run was answered {run}. WHY: every picked unit is answered. HOW: offer the type for several units.");
            return outcomes!;
        }

        private static string Said(JsonNode? outcome) => $"{outcome!["level"]}/{outcome["number"]} {outcome["refusal"]?["reason"]?.GetValue<string>() ?? "created"}";

        private static Dictionary<string, object?> Unit(int level, int number) => new() { ["level"] = level, ["number"] = number };

        private static Dictionary<string, object?> TheReport() => new()
        {
            ["templateKey"] = "metrics",
            ["name"] = "Daily",
            ["notesInPdf"] = "WITH_NAMES",
            ["shownMetricKeys"] = Array.Empty<string>(),
            ["metrics"] = new Dictionary<string, object?>
            {
                ["daysBack"] = 30,
                ["sections"] = new List<Dictionary<string, object?>>
                {
                    new()
                    {
                        ["chart"] = "work-item-aging",
                        ["title"] = "Look here",
                        ["showChart"] = false,
                        ["settings"] = new Dictionary<string, object?> { ["sleLine"] = true, ["percentileLines"] = Percentiles },
                        ["list"] = new Dictionary<string, object?> { ["columns"] = Columns, ["orderBy"] = "workItemAge", ["descending"] = true, ["first"] = 5 },
                    },
                },
            },
        };

        private async Task GivenTheUnits()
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
            foreach (var (level, number) in ThreeUnits)
            {
                await GivenAUnit(level, number);
            }
        }
    }
}
