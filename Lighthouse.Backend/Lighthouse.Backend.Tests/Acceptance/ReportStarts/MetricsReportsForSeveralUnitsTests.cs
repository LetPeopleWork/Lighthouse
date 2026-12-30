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
    /// <summary>
    /// What the ready-made starts of a metrics report fill in is what a unit of its level accepts. The sections here are
    /// written out as the wizard sends them.
    /// </summary>
    [TestFixture]
    public class MetricsReportsForSeveralUnitsTests : GraphQlAtThePortTest
    {
        private const string CreateOne =
            "mutation CreateReport($unit: UnitKey!, $report: NewReport!) { createReport(unit: $unit, report: $report) { report { id } refusal { reason } } }";

        private readonly FakeLighthouseClock clock = new(new(2026, 10, 2, 7, 0, 0, TimeSpan.Zero), TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich"));

        [TestCase("Daily", 1, TestName = "What Daily fills in is accepted for a unit of the lowest level")]
        [TestCase("Daily", 3, TestName = "What Daily fills in is accepted for an upper unit")]
        [TestCase("Are we predictable?", 1, TestName = "What Are we predictable fills in is accepted for a unit of the lowest level")]
        [TestCase("Are we predictable?", 3, TestName = "What Are we predictable fills in is accepted for an upper unit")]
        [TestCase("How are we doing?", 1, TestName = "What How are we doing fills in is accepted for a unit of the lowest level")]
        [TestCase("How are we doing?", 3, TestName = "What How are we doing fills in is accepted for an upper unit")]
        public async Task The_content_of_a_start_is_accepted_for_a_unit_of_its_level(string start, int level)
        {
            await GivenTheUnits();
            var number = level == 1 ? 7 : 12;

            var created = await WhenAsked(Alex, CreateOne, new Dictionary<string, object?>
            {
                ["unit"] = new Dictionary<string, object?> { ["level"] = level, ["number"] = number },
                ["report"] = new Dictionary<string, object?>
                {
                    ["templateKey"] = "metrics",
                    ["name"] = start,
                    ["shownMetricKeys"] = Array.Empty<string>(),
                    ["metrics"] = new Dictionary<string, object?> { ["daysBack"] = start == "Daily" ? 30 : 90, ["sections"] = SectionsOf(start, level == 1) },
                },
            });

            Assert.That(JsonNode.Parse(created)?["data"]?["createReport"]?["report"]?["id"], Is.Not.Null, $"WHAT: the creation was answered {created}. WHY: a template fills in nothing the unit's level does not take. HOW: change the template or the rule that refuses it, together.");
        }

        private static List<Dictionary<string, object?>> SectionsOf(string start, bool lowest)
        {
            int[] percentiles = [50, 85];
            return start switch
            {
                "Daily" =>
                [
                    Section("work-item-aging", new() { ["sleLine"] = true, ["percentileLines"] = percentiles }, list: List(lowest ? ["name", "state", "workItemAge", "sleRisk"] : ["name", "state", "workItemAge"], lowest ? "sleRisk" : "workItemAge", descending: true, first: 5)),
                    Section("blocked-over-time", list: lowest ? List(["name", "blockedSince"], "blockedSince", descending: false) : List(["name"], "name", descending: false), showChart: false),
                    Section("work-in-progress-over-time", new() { ["wipLimitLine"] = true }),
                    Section("throughput"),
                ],
                "Are we predictable?" =>
                [
                    Section("cycle-time-scatterplot", new() { ["sleLine"] = true, ["percentileLines"] = percentiles }),
                    Section("within-sle-over-time", new() { ["horizonDays"] = 30 }),
                    Section("throughput-process-behaviour"),
                    Section("cycle-time-process-behaviour"),
                    Section("predictability-score"),
                ],
                _ =>
                [
                    Section("throughput"),
                    Section("arrivals"),
                    Section("cycle-time-scatterplot", new() { ["percentileLines"] = percentiles }),
                    Section("time-per-state"),
                    Section("total-work-item-age-over-time"),
                    Section("work-distribution"),
                    .. lowest ? Array.Empty<Dictionary<string, object?>>() : [Section("feature-size-process-behaviour")],
                ],
            };
        }

        private static Dictionary<string, object?> Section(string chart, Dictionary<string, object?>? settings = null, Dictionary<string, object?>? list = null, bool showChart = true)
        {
            var section = new Dictionary<string, object?> { ["chart"] = chart };
            if (settings is not null)
            {
                section["settings"] = settings;
            }

            if (list is not null)
            {
                section["list"] = list;
                section["showChart"] = showChart;
            }

            return section;
        }

        private static Dictionary<string, object?> List(string[] columns, string orderBy, bool descending, int? first = null)
        {
            var list = new Dictionary<string, object?> { ["columns"] = columns, ["orderBy"] = orderBy, ["descending"] = descending };
            if (first is not null)
            {
                list["first"] = first;
            }

            return list;
        }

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
            await GivenAUnit(1, 7);
            await GivenAUnit(3, 12);
        }
    }
}
