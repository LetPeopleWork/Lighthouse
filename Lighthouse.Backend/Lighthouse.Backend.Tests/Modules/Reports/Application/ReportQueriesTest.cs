using Lighthouse.Backend.Models;
using System.Text.Json.Nodes;
using System.Text.Json;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application.Metrics;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Reports.Application
{
    [TestFixture]
    public class ReportQueriesTest
    {
        private const int KeepsAYear = 365;

        private static readonly ReportOwner Lightspeed = new ReportOwner(UnitId.ForTeam(42));

        private static readonly ReportOwner Apollo = new ReportOwner(UnitId.ForPortfolio(42));

        private static readonly DateTimeOffset Now = new(2026, 10, 2, 7, 0, 0, TimeSpan.Zero);

        private static readonly ReportWindow ThenInsideTheKeptYear = new(new DateOnly(2026, 7, 5), new DateOnly(2026, 10, 2), 90);

        private static readonly ReportWindow ThenBeforeTheKeptYear = new(new DateOnly(2025, 7, 5), new DateOnly(2025, 10, 2), 90);

        private static readonly string[] CycleTimeShown = [CycleTimeReportMetric.MetricKey];

        private readonly List<Report> stored = [];

        private Mock<ILogger<ReportQueries>> logger = null!;

        private Mock<IReportReader> reader = null!;

        [SetUp]
        public void SetUp()
        {
            stored.Clear();
            logger = new Mock<ILogger<ReportQueries>>();
        }

        [Test]
        public void A_listed_report_says_whether_its_Then_could_still_be_rebuilt_from_what_the_Team_keeps()
        {
            var rebuildable = Stored(PayloadOf(ThenInsideTheKeptYear));
            var beyondTheKeptYear = Stored(PayloadOf(ThenBeforeTheKeptYear));

            var summaries = Subject().List(Lightspeed).Value!.Reports.ToDictionary(summary => summary.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(summaries[rebuildable.Id].ThenAndNow, Is.EqualTo(new ThenAndNowSummary(true)));
                Assert.That(summaries[beyondTheKeptYear.Id].ThenAndNow, Is.EqualTo(new ThenAndNowSummary(false)));
            }
        }

        [Test]
        public void A_listed_report_holding_no_Then_window_says_nothing_about_Then()
        {
            var withoutThen = Stored("{}");

            var summary = Subject().List(Lightspeed).Value!.Reports.Single();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(summary.Id, Is.EqualTo(withoutThen.Id));
                Assert.That(summary.ThenAndNow, Is.Null);
            }
        }

        [Test]
        public void A_listed_report_this_version_cannot_read_is_still_listed_and_logged()
        {
            var unreadable = Stored("this is not a payload");

            var summary = Subject().List(Lightspeed).Value!.Reports.Single();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(summary, Is.EqualTo(new ReportSummary(unreadable.Id, unreadable.Name, ThenAndNowTemplate.TemplateKey, ReportOwnerKind.Team, 1, 42, new DateOnly(2026, 10, 2))));
                logger.Verify(log => log.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<JsonException>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
            }
        }

        [TestCase("then-and-now from-a-later-version", false, TestName = "A report of a type from a later version does not use up the place of one this version makes")]
        [TestCase("then-and-now metrics", true, TestName = "The free limit blocks once every type this version makes is used up")]
        public void The_free_limit_blocks_only_when_no_type_has_a_place_left(string types, bool blocked)
        {
            foreach (var type in types.Split(' '))
            {
                Stored(PayloadOf(ThenInsideTheKeptYear)).TemplateKey = type;
            }

            Assert.That(Subject().List(Lightspeed).Value!.CreationBlockedByCap, Is.EqualTo(blocked));
        }

        [TestCase("from-a-later-version", "{}")]
        [TestCase(ThenAndNowTemplate.TemplateKey, "this is not a payload")]
        public void An_opened_report_this_version_cannot_read_is_refused_and_logged(string templateKey, string payload)
        {
            var report = Stored(payload);
            report.TemplateKey = templateKey;

            var outcome = Subject().Get(Lightspeed, report.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Code, Is.EqualTo(ReportRefusalCodes.TemplateNotSupported));
                logger.Verify(log => log.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
            }
        }

        [Test]
        public void The_sections_of_a_report_the_unit_does_not_hold_are_not_found()
        {
            var report = Stored(PayloadOf(ThenInsideTheKeptYear));

            Assert.That(Subject().Layout(Apollo, report.Id).Status, Is.EqualTo(ReportOutcomeStatus.NotFound));
        }

        [Test]
        public void The_sections_of_a_report_this_version_cannot_read_are_refused()
        {
            var report = Stored("this is not a payload");

            Assert.That(Subject().Layout(Lightspeed, report.Id).Code, Is.EqualTo(ReportRefusalCodes.TemplateNotSupported));
        }

        [Test]
        public void A_type_of_report_this_version_does_not_know_offers_no_sections_and_no_charts()
        {
            var subject = Subject();

            Assert.That((subject.OfferedSections("from-a-later-version").Count, subject.ChartKeys("from-a-later-version", LevelRole.Leaf).Count), Is.EqualTo((0, 0)));
        }

        [Test]
        public void An_opened_report_shows_the_metrics_its_row_names()
        {
            var report = Stored(PayloadOf(ThenInsideTheKeptYear));
            report.ShownMetricKeysJson = JsonSerializer.Serialize(CycleTimeShown);

            var read = Subject().Get(Lightspeed, report.Id).Value!;

            Assert.That(read.ShownMetricKeys, Is.EqualTo(CycleTimeShown));
        }

        [Test]
        public void An_opened_report_whose_row_names_no_metrics_shows_none()
        {
            var report = Stored(PayloadOf(ThenInsideTheKeptYear));
            report.ShownMetricKeysJson = "null";

            var read = Subject().Get(Lightspeed, report.Id).Value!;

            Assert.That(read.ShownMetricKeys, Is.Empty);
        }

        [Test]
        public void An_opened_report_reads_a_Now_as_long_as_Then_ending_today_whatever_Now_length_an_older_version_stored()
        {
            var legacy = JsonNode.Parse(PayloadOf(ThenInsideTheKeptYear))!.AsObject();
            legacy["nowLengthDays"] = 45;
            var report = Stored(legacy.ToJsonString());

            var read = Subject().Get(Lightspeed, report.Id).Value!.ThenAndNow!;

            Assert.That(read.NowWindow, Is.EqualTo(new ReportWindow(new DateOnly(2026, 7, 5), new DateOnly(2026, 10, 2), 90)),
                "WHAT: Now is not 90 days ending today. WHY: Now is always as long as Then, whatever an older version stored. HOW: derive Now from Then's length and never read the stored Now length.");
        }

        [Test]
        public void Reports_across_owners_name_their_owner_and_come_Teams_before_Portfolios_then_by_owner_name()
        {
            var ofApollo = Stored(PayloadOf(ThenInsideTheKeptYear), Apollo);
            var ofLightspeed = Stored(PayloadOf(ThenInsideTheKeptYear));
            var unreadable = Stored(PayloadOf(ThenInsideTheKeptYear), new ReportOwner(UnitId.ForTeam(99)));

            var listed = Subject().ListAcross([Apollo, Lightspeed]).Value!.Reports;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(listed.Select(summary => (summary.Id, summary.OwnerLevel, summary.OwnerName)),
                    Is.EqualTo(new[] { (ofLightspeed.Id, 1, "Lightspeed"), (ofApollo.Id, 2, "Apollo") }));
                Assert.That(listed.Select(summary => summary.Id), Does.Not.Contain(unreadable.Id));
            }
        }

        [Test]
        public void Reports_across_no_readable_owner_are_an_empty_list()
        {
            Stored(PayloadOf(ThenInsideTheKeptYear));

            Assert.That(Subject().ListAcross([]).Value!.Reports, Is.Empty);
        }

        [Test]
        public void Reports_across_no_readable_owner_are_not_read_at_all()
        {
            Stored(PayloadOf(ThenInsideTheKeptYear));

            Subject().ListAcross([new ReportOwner(UnitId.ForTeam(99))]);

            reader.Verify(r => r.ListForOwners(It.IsAny<IReadOnlyCollection<ReportOwner>>()), Times.Never);
        }

        [Test]
        public void Reports_across_Teams_come_by_owner_name_ignoring_case_and_a_Teams_reports_oldest_first()
        {
            var ofBravo = Stored(PayloadOf(ThenInsideTheKeptYear), new ReportOwner(UnitId.ForTeam(1)));
            var firstOfAlpha = Stored(PayloadOf(ThenInsideTheKeptYear), new ReportOwner(UnitId.ForTeam(2)));
            var secondOfAlpha = Stored(PayloadOf(ThenInsideTheKeptYear), new ReportOwner(UnitId.ForTeam(2)));
            var rows = new[] { new ReportOwnerRow(new ReportOwner(UnitId.ForTeam(1)), "Bravo", KeepsAYear), new ReportOwnerRow(new ReportOwner(UnitId.ForTeam(2)), "alpha", KeepsAYear) };

            var listed = Subject(rows).ListAcross([new ReportOwner(UnitId.ForTeam(1)), new ReportOwner(UnitId.ForTeam(2))]).Value!.Reports;

            Assert.That(listed.Select(summary => summary.Id), Is.EqualTo(new[] { firstOfAlpha.Id, secondOfAlpha.Id, ofBravo.Id }));
        }

        [Test]
        public void The_creation_options_offer_each_type_with_its_metrics_per_owner_kind_today_and_the_shortest_window()
        {
            var options = Subject().CreationOptions([]).Value!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(options.Today, Is.EqualTo(new DateOnly(2026, 10, 2)));
                Assert.That(options.MinimumLengthDays, Is.EqualTo(14));
                Assert.That(options.Templates.Select(template => template.TemplateKey), Is.EqualTo(new[] { ThenAndNowTemplate.TemplateKey, MetricsReportTemplate.TemplateKey }));
                Assert.That(options.Templates[0].MetricKeysByOwnerKind[ReportOwnerKind.Team], Is.EqualTo(CycleTimeShown));
                Assert.That(options.Templates[0].MetricKeysByOwnerKind[ReportOwnerKind.Portfolio], Is.EqualTo(CycleTimeShown));
                Assert.That(options.Templates[1].MetricKeysByOwnerKind.Values, Is.All.Empty);
                Assert.That(options.Owners, Is.Empty);
            }
        }

        [Test]
        public void The_creation_options_name_each_readable_owner_with_the_first_day_it_keeps_Teams_first_then_by_name()
        {
            var rows = new[]
            {
                new ReportOwnerRow(Apollo, "Apollo", KeepsAYear),
                new ReportOwnerRow(new ReportOwner(UnitId.ForTeam(7)), "nebula", 0),
                new ReportOwnerRow(new ReportOwner(UnitId.ForTeam(9)), "Not readable", KeepsAYear),
                new ReportOwnerRow(Lightspeed, "Lightspeed", KeepsAYear),
            };

            var owners = Subject(rows).CreationOptions([Apollo, new ReportOwner(UnitId.ForTeam(7)), Lightspeed]).Value!.Owners;

            Assert.That(owners, Is.EqualTo(new[]
            {
                new ReportCreationOwner(ReportOwnerKind.Team, 1, 42, "Lightspeed", new DateOnly(2025, 10, 2)),
                new ReportCreationOwner(ReportOwnerKind.Team, 1, 7, "nebula", null),
                new ReportCreationOwner(ReportOwnerKind.Portfolio, 2, 42, "Apollo", new DateOnly(2025, 10, 2)),
            }));
        }

        private Report Stored(string payloadJson, ReportOwner? owner = null)
        {
            var report = Report.For(owner ?? Lightspeed, ThenAndNowTemplate.TemplateKey, $"Report {stored.Count + 1}", Now.UtcDateTime);
            report.Id = stored.Count + 1;
            report.TemplatePayloadJson = payloadJson;
            stored.Add(report);
            return report;
        }

        private static string PayloadOf(ReportWindow thenWindow)
            => new ThenAndNowPayload { ThenWindow = thenWindow }.ToJson();

        private ReportQueries Subject(IReadOnlyList<ReportOwnerRow>? ownerRows = null)
        {
            var clock = new FakeLighthouseClock(Now);

            reader = new Mock<IReportReader>();
            reader.Setup(r => r.ListForOwner(Lightspeed)).Returns(() => stored);
            reader.Setup(r => r.GetForOwner(Lightspeed, It.IsAny<int>())).Returns((ReportOwner _, int id) => stored.Find(report => report.Id == id));

            var owners = new Mock<IReportOwnerLookup>();
            owners.Setup(o => o.Find(Lightspeed)).Returns(new ReportOwnerFacts("Lightspeed", KeepsAYear));
            owners.Setup(o => o.All()).Returns(ownerRows ?? [new ReportOwnerRow(Apollo, "Apollo", KeepsAYear), new ReportOwnerRow(Lightspeed, "Lightspeed", KeepsAYear)]);
            reader.Setup(r => r.ListForOwners(It.IsAny<IReadOnlyCollection<ReportOwner>>()))
                .Returns((IReadOnlyCollection<ReportOwner> asked) => [.. stored.Where(report => asked.Contains(report.OwnedBy()))]);

            var series = new Mock<IReportMetricSeries>();
            series.Setup(s => s.CycleTimePercentiles(Lightspeed, It.IsAny<ReportWindow>())).Returns(new CycleTimePercentiles(6, 11, 21, 30, 20));
            var template = new ThenAndNowTemplate(new ReportMetricCatalog([new CycleTimeReportMetric(series.Object)]), clock, NullLogger<ThenAndNowTemplate>.Instance);

            return new ReportQueries(reader.Object, owners.Object, [template, new MetricsReportTemplate(clock)], Mock.Of<ILicenseService>(), clock, new FakeTimeProvider(Now), logger.Object);
        }
    }
}
