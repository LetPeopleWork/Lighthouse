using System.Linq.Expressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Adapters.Persistence;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Application.Policies;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application.Policies
{
    [TestFixture]
    [Category("epic-5427-percentiles-over-time")]
    public class ProcessBehaviorRecordingHandlerTests
    {
        // ADR-107 observability contract: operator alerting filters on the metric FAMILY, never the
        // metric type. The NPL triple ships its own family, separate from "Percentiles".
        private const string ProcessBehaviorFamily = "ProcessBehavior";

        // The day grain the recorder snapshots against, mirroring the point-in-time throughputPbc
        // widget: BaseMetricsView asks for [today - defaultDateRange, today]. For a team the
        // default range is the span of its own throughput history window (the fixture Team below
        // pins 30 days => a 29-day span); PortfolioMetricsView hard-codes 90.
        private const int TeamThroughputHistoryDays = 30;
        private const int DefaultTeamLookbackDays = TeamThroughputHistoryDays - 1;
        private const int PortfolioLookbackDays = 90;

        // A team pinning fixed throughput dates has no as-of-today range of its own, so the recorder
        // falls back to a plain 30-day window ending today.
        private const int FixedDatesTeamLookbackDays = 30;

        // The families each scope records. Feature Size is portfolio-only — there is no team-side
        // Feature Size read method to call, so the asymmetry is structural, not a filter.
        private static readonly ProcessBehaviorMetricType[] TeamFamilies =
        [
            ProcessBehaviorMetricType.Throughput,
            ProcessBehaviorMetricType.WorkItemAge,
            ProcessBehaviorMetricType.Wip,
            ProcessBehaviorMetricType.CycleTime,
            ProcessBehaviorMetricType.Arrivals,
        ];

        private static readonly ProcessBehaviorMetricType[] PortfolioFamilies =
        [
            ProcessBehaviorMetricType.Throughput,
            ProcessBehaviorMetricType.WorkItemAge,
            ProcessBehaviorMetricType.Wip,
            ProcessBehaviorMetricType.CycleTime,
            ProcessBehaviorMetricType.Arrivals,
            ProcessBehaviorMetricType.FeatureSize,
        ];

        private static readonly ProcessBehaviorMetricType[] AllFamilies = PortfolioFamilies;

        // Family 2 of 5 — deliberately neither first nor last, so isolation is proven for a family
        // with staged siblings both before and after it.
        private const ProcessBehaviorMetricType ThrowingFamily = ProcessBehaviorMetricType.WorkItemAge;

        private const ProcessBehaviorMetricType CollapsedFamily = ProcessBehaviorMetricType.Wip;

        private static ProcessBehaviourChart NoBaselineChart()
        {
            return ProcessBehaviourChart.NotReady(BaselineStatus.BaselineMissing, "no baseline stubbed for this family");
        }

        private DbContextOptions<LighthouseAppContext> options = null!;
        private Mock<ICryptoService> cryptoServiceMock = null!;
        private Mock<ILogger<LighthouseAppContext>> appContextLoggerMock = null!;

        private Mock<ITeamMetricsService> teamMetricsServiceMock = null!;
        private Mock<IPortfolioMetricsService> portfolioMetricsServiceMock = null!;
        private Mock<IRepository<Team>> teamRepositoryMock = null!;
        private Mock<IRepository<Portfolio>> portfolioRepositoryMock = null!;
        private Mock<ILogger<ProcessBehaviorRecordingHandler>> handlerLoggerMock = null!;

        [SetUp]
        public void SetUp()
        {
            options = new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            cryptoServiceMock = new Mock<ICryptoService>();
            appContextLoggerMock = new Mock<ILogger<LighthouseAppContext>>();

            teamMetricsServiceMock = new Mock<ITeamMetricsService>();
            portfolioMetricsServiceMock = new Mock<IPortfolioMetricsService>();
            teamRepositoryMock = new Mock<IRepository<Team>>();
            portfolioRepositoryMock = new Mock<IRepository<Portfolio>>();
            handlerLoggerMock = new Mock<ILogger<ProcessBehaviorRecordingHandler>>();

            // An unstubbed family reads as "no baseline" rather than null: a test that stubs one
            // family is making a claim about that family, not provoking a NullReferenceException in
            // the families it deliberately left alone.
            teamMetricsServiceMock.SetReturnsDefault(NoBaselineChart());
            portfolioMetricsServiceMock.SetReturnsDefault(NoBaselineChart());
        }

        // The day under test comes from the SAME clock the subject reads, pinned to a fixed instant.
        // Taking it from the machine's clock instead would make the assertion hold for every possible
        // value of "today" and prove nothing.
        private static readonly FakeLighthouseClock Clock =
            new(new DateTimeOffset(2026, 3, 17, 9, 30, 0, TimeSpan.Zero), TimeZoneInfo.Utc);

        private static DateTime TodayDate => Clock.TodayAsUtcMidnight;

        private static DateOnly Today => Clock.Today;

        private LighthouseAppContext CreateContext()
        {
            return new LighthouseAppContext(options, cryptoServiceMock.Object, appContextLoggerMock.Object);
        }

        private ProcessBehaviorRecordingHandler CreateSubject(
            LighthouseAppContext context, IProcessBehaviorSnapshotRepository? snapshotRepository = null)
        {
            var snapshotRepo = snapshotRepository ?? new ProcessBehaviorSnapshotRepository(
                context, Mock.Of<ILogger<ProcessBehaviorSnapshotRepository>>());

            return new ProcessBehaviorRecordingHandler(
                teamMetricsServiceMock.Object,
                portfolioMetricsServiceMock.Object,
                teamRepositoryMock.Object,
                portfolioRepositoryMock.Object,
                snapshotRepo,
                new ProcessBehaviorSnapshotWriter(
                    teamMetricsServiceMock.Object, portfolioMetricsServiceMock.Object, snapshotRepo, Clock),
                handlerLoggerMock.Object);
        }

        private static Team CreateTeam(int id = 1)
        {
            return new Team
            {
                Id = id,
                Name = $"Test Team {id}",
                ThroughputHistory = TeamThroughputHistoryDays,
                WorkTrackingSystemConnection = new WorkTrackingSystemConnection
                {
                    Name = "Connection",
                    WorkTrackingSystem = WorkTrackingSystems.Jira,
                },
            };
        }

        private static Portfolio CreatePortfolio(int id = 1)
        {
            return new Portfolio
            {
                Id = id,
                Name = $"Test Portfolio {id}",
                WorkTrackingSystemConnection = new WorkTrackingSystemConnection
                {
                    Name = "Connection",
                    WorkTrackingSystem = WorkTrackingSystems.Jira,
                },
            };
        }

        private static ProcessBehaviourChart ReadyChart(int unpl, int average, int lnpl)
        {
            return new ProcessBehaviourChart
            {
                Status = BaselineStatus.Ready,
                XAxisKind = XAxisKind.Date,
                Average = average,
                UpperNaturalProcessLimit = unpl,
                LowerNaturalProcessLimit = lnpl,
            };
        }

        private static DateTime TeamWindowStart => TodayDate.AddDays(-DefaultTeamLookbackDays);

        private static DateTime PortfolioWindowStart => TodayDate.AddDays(-PortfolioLookbackDays);

        // Chart setup is parameterised by family rather than duplicated eleven times: the family ->
        // read-method mapping is the only knowledge that varies, so it lives in exactly one place.
        // The Feature Size arm exists only on the portfolio side — that asymmetry IS the D8 rule.
        private static Expression<Func<ITeamMetricsService, ProcessBehaviourChart>> TeamChartCall(
            Team team, ProcessBehaviorMetricType family, DateTime startDate, DateTime endDate)
        {
            return family switch
            {
                ProcessBehaviorMetricType.Throughput => x => x.GetThroughputProcessBehaviourChart(team, startDate, endDate),
                ProcessBehaviorMetricType.WorkItemAge => x => x.GetTotalWorkItemAgeProcessBehaviourChart(team, startDate, endDate),
                ProcessBehaviorMetricType.Wip => x => x.GetWipProcessBehaviourChart(team, startDate, endDate),
                ProcessBehaviorMetricType.CycleTime => x => x.GetCycleTimeProcessBehaviourChart(team, startDate, endDate),
                ProcessBehaviorMetricType.Arrivals => x => x.GetArrivalsProcessBehaviourChart(team, startDate, endDate),
                _ => throw new ArgumentOutOfRangeException(
                    nameof(family), family, "no team-side read method exists for this family — Feature Size is portfolio-only (D8)"),
            };
        }

        private static Expression<Func<IPortfolioMetricsService, ProcessBehaviourChart>> PortfolioChartCall(
            Portfolio portfolio, ProcessBehaviorMetricType family, DateTime startDate, DateTime endDate)
        {
            return family switch
            {
                ProcessBehaviorMetricType.Throughput => x => x.GetThroughputProcessBehaviourChart(portfolio, startDate, endDate),
                ProcessBehaviorMetricType.WorkItemAge => x => x.GetTotalWorkItemAgeProcessBehaviourChart(portfolio, startDate, endDate),
                ProcessBehaviorMetricType.Wip => x => x.GetWipProcessBehaviourChart(portfolio, startDate, endDate),
                ProcessBehaviorMetricType.CycleTime => x => x.GetCycleTimeProcessBehaviourChart(portfolio, startDate, endDate),
                ProcessBehaviorMetricType.Arrivals => x => x.GetArrivalsProcessBehaviourChart(portfolio, startDate, endDate),
                ProcessBehaviorMetricType.FeatureSize => x => x.GetFeatureSizeProcessBehaviourChart(portfolio, startDate, endDate),
                _ => throw new ArgumentOutOfRangeException(nameof(family), family, "unmapped process-behaviour family"),
            };
        }

        // Every family gets a visibly different triple keyed off its own persisted ordinal, so a row
        // that copied a sibling family's numbers is detectable rather than merely counted.
        private static ProcessBehaviourChart DistinctChartFor(ProcessBehaviorMetricType family)
        {
            var band = ((int)family + 1) * 10;
            return ReadyChart(unpl: band + 3, average: band + 2, lnpl: band + 1);
        }

        private static ProcessBehaviourChart RerunChartFor(ProcessBehaviorMetricType family)
        {
            var band = ((int)family + 1) * 100;
            return ReadyChart(unpl: band + 3, average: band + 2, lnpl: band + 1);
        }

        private void SetupTeamChart(Team team, ProcessBehaviorMetricType family, ProcessBehaviourChart chart)
        {
            teamMetricsServiceMock.Setup(TeamChartCall(team, family, TeamWindowStart, TodayDate)).Returns(chart);
        }

        private void SetupTeamChartThrows(Team team, ProcessBehaviorMetricType family, Exception exception)
        {
            teamMetricsServiceMock.Setup(TeamChartCall(team, family, TeamWindowStart, TodayDate)).Throws(exception);
        }

        private void SetupPortfolioChart(Portfolio portfolio, ProcessBehaviorMetricType family, ProcessBehaviourChart chart)
        {
            portfolioMetricsServiceMock.Setup(PortfolioChartCall(portfolio, family, PortfolioWindowStart, TodayDate)).Returns(chart);
        }

        private void SetupTeamChartsForAllFamilies(Team team)
        {
            foreach (var family in TeamFamilies)
            {
                SetupTeamChart(team, family, DistinctChartFor(family));
            }
        }

        private void SetupPortfolioChartsForAllFamilies(Portfolio portfolio)
        {
            foreach (var family in PortfolioFamilies)
            {
                SetupPortfolioChart(portfolio, family, DistinctChartFor(family));
            }
        }

        private void SetupTeamThroughputChart(Team team, ProcessBehaviourChart chart)
        {
            SetupTeamChart(team, ProcessBehaviorMetricType.Throughput, chart);
        }

        private void SetupPortfolioThroughputChart(Portfolio portfolio, ProcessBehaviourChart chart)
        {
            SetupPortfolioChart(portfolio, ProcessBehaviorMetricType.Throughput, chart);
        }

        private static ProcessBehaviorMetricType[] TeamFamiliesExcept(ProcessBehaviorMetricType excluded)
        {
            return TeamFamilies.Where(family => family != excluded).ToArray();
        }

        private static void AssertEachRowCarriesItsOwnFamilysTriple(List<ProcessBehaviorSnapshot> rows)
        {
            foreach (var row in rows)
            {
                var expected = DistinctChartFor(row.MetricType);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(row.Unpl, Is.EqualTo(expected.UpperNaturalProcessLimit), $"{row.MetricType} must carry its own upper limit, not a sibling family's");
                    Assert.That(row.Average, Is.EqualTo(expected.Average), $"{row.MetricType} must carry its own centre line");
                    Assert.That(row.Lnpl, Is.EqualTo(expected.LowerNaturalProcessLimit), $"{row.MetricType} must carry its own lower limit");
                }
            }
        }

        // MetricType is passed explicitly at every call site: a family-blind lookup could otherwise
        // satisfy a per-family assertion by accident.
        private static Task<ProcessBehaviorSnapshot?> FindSnapshot(
            LighthouseAppContext context,
            int ownerId,
            OwnerType ownerType,
            ProcessBehaviorMetricType metricType,
            DateOnly recordedAt)
        {
            return context.ProcessBehaviorSnapshots
                .SingleOrDefaultAsync(s =>
                    s.OwnerId == ownerId &&
                    s.OwnerType == ownerType &&
                    s.MetricType == metricType &&
                    s.RecordedAt == recordedAt);
        }

        private static async Task<List<ProcessBehaviorSnapshot>> RowsFor(
            LighthouseAppContext context, int ownerId, OwnerType ownerType)
        {
            var recordedAt = Today;

            return await context.ProcessBehaviorSnapshots
                .Where(s => s.OwnerId == ownerId && s.OwnerType == ownerType && s.RecordedAt == recordedAt)
                .ToListAsync();
        }

        private static string? MetricFamilyOf(object? state)
        {
            if (state is not IEnumerable<KeyValuePair<string, object?>> properties)
            {
                return null;
            }

            return properties.FirstOrDefault(p => p.Key == "MetricFamily").Value as string;
        }

        private void VerifyRecordingFailureLoggedWithProcessBehaviorFamily(string because, Func<Times>? times = null)
        {
            Func<Times> expectedTimes = times ?? Times.AtLeastOnce;

            handlerLoggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((state, _) => MetricFamilyOf(state) == ProcessBehaviorFamily),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                expectedTimes,
                because);
        }

        private void VerifyNoRecordingFailureLoggedUnderAnyOtherFamily()
        {
            handlerLoggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((state, _) => MetricFamilyOf(state) != ProcessBehaviorFamily),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Never,
                "the metric TYPE (Throughput) must never leak into {MetricFamily} — operator alert rules filter on the family");
        }

        // -----------------------------------------------------------------
        // Milestone-3 Scenario 11 — the shared daily pipeline records today's
        // Throughput natural process limits on the very refresh events that
        // already drive the percentile families.
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_ReadyBaseline_RecordsTodaysThroughputLimits()
        {
            var team = CreateTeam(42);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamThroughputChart(team, ReadyChart(unpl: 14, average: 9, lnpl: 4));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var snapshot = await FindSnapshot(context, team.Id, OwnerType.Team, ProcessBehaviorMetricType.Throughput, Today);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(snapshot, Is.Not.Null, "the same pipeline that records percentiles must record the NPL triple");
                Assert.That(snapshot!.Unpl, Is.EqualTo(14));
                Assert.That(snapshot.Average, Is.EqualTo(9));
                Assert.That(snapshot.Lnpl, Is.EqualTo(4));
                Assert.That(snapshot.OwnerType, Is.EqualTo(OwnerType.Team));
                Assert.That(snapshot.MetricType, Is.EqualTo(ProcessBehaviorMetricType.Throughput));
                Assert.That(snapshot.RecordedAt, Is.EqualTo(Today), "the snapshot is stamped with real today, never a harness sync day");
            }
        }

        [Test]
        public async Task PortfolioFeaturesRefreshed_ReadyBaseline_RecordsTodaysThroughputLimits()
        {
            var portfolio = CreatePortfolio(7);
            portfolioRepositoryMock.Setup(x => x.GetById(portfolio.Id)).Returns(portfolio);
            SetupPortfolioThroughputChart(portfolio, ReadyChart(unpl: 21, average: 13, lnpl: 5));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new PortfolioFeaturesRefreshed(portfolio.Id), CancellationToken.None);

            var snapshot = await FindSnapshot(context, portfolio.Id, OwnerType.Portfolio, ProcessBehaviorMetricType.Throughput, Today);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(snapshot, Is.Not.Null);
                Assert.That(snapshot!.Unpl, Is.EqualTo(21));
                Assert.That(snapshot.Average, Is.EqualTo(13));
                Assert.That(snapshot.Lnpl, Is.EqualTo(5));
                Assert.That(snapshot.OwnerType, Is.EqualTo(OwnerType.Portfolio));
            }
        }

        // -----------------------------------------------------------------
        // HONESTY GATE — ProcessBehaviourChart.NotReady returns Average = UNPL =
        // LNPL = 0. Persisting that triple would render three flat lines pinned at
        // zero: a process the team never had. Nothing is written unless Ready.
        // -----------------------------------------------------------------
        [TestCase(BaselineStatus.BaselineMissing)]
        [TestCase(BaselineStatus.BaselineInvalid)]
        [TestCase(BaselineStatus.InsufficientData)]
        public async Task TeamDataRefreshed_BaselineNotReady_WritesNoRow(BaselineStatus status)
        {
            var team = CreateTeam(1);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamThroughputChart(team, ProcessBehaviourChart.NotReady(status, "not ready"));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var rows = await context.ProcessBehaviorSnapshots.CountAsync();
            Assert.That(rows, Is.Zero, $"a {status} chart carries zeroed limits — recording them would fabricate a process");
        }

        [TestCase(BaselineStatus.BaselineMissing)]
        [TestCase(BaselineStatus.BaselineInvalid)]
        [TestCase(BaselineStatus.InsufficientData)]
        public async Task PortfolioFeaturesRefreshed_BaselineNotReady_WritesNoRow(BaselineStatus status)
        {
            var portfolio = CreatePortfolio(7);
            portfolioRepositoryMock.Setup(x => x.GetById(portfolio.Id)).Returns(portfolio);
            SetupPortfolioThroughputChart(portfolio, ProcessBehaviourChart.NotReady(status, "not ready"));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new PortfolioFeaturesRefreshed(portfolio.Id), CancellationToken.None);

            var rows = await context.ProcessBehaviorSnapshots.CountAsync();
            Assert.That(rows, Is.Zero, $"a {status} chart carries zeroed limits — recording them would fabricate a process");
        }

        // The Status guard and the collapsed-band gate below are INDEPENDENT, and this pins that they
        // stay so. Every not-ready path in production zeroes the triple — BaseMetricsService stamps
        // Average = UNPL = LNPL = 0 alongside BaselineInvalid — so on reachable data the band gate
        // would catch a not-ready chart even if the Status guard stopped returning. That overlap is
        // what makes the Status check look redundant, and it is why a mutation removing its `return`
        // survives against production-shaped inputs. Status is authoritative regardless of the
        // numbers: a chart reporting "not ready" while carrying a live band must still write nothing,
        // or a future builder that stamps a not-ready status beside computed values would silently
        // start recording limits the owner was told were not ready.
        [TestCase(BaselineStatus.BaselineMissing)]
        [TestCase(BaselineStatus.BaselineInvalid)]
        [TestCase(BaselineStatus.InsufficientData)]
        public async Task TeamDataRefreshed_NotReadyChartCarryingALiveBand_WritesNoRow(BaselineStatus status)
        {
            var team = CreateTeam(1);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamThroughputChart(team, ReadyChart(unpl: 14, average: 9, lnpl: 4) with { Status = status });

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var rows = await context.ProcessBehaviorSnapshots.CountAsync();
            Assert.That(rows, Is.Zero, $"Status is authoritative: a {status} chart writes nothing even when its band is live");
        }

        // -----------------------------------------------------------------
        // HONESTY GATE, part 2 (US-05 AC4 / D6) — Ready is not the same as "has a
        // process". A valid baseline window that happens to contain no closed items
        // yields all-zero values, so XmRCalculator.Calculate returns
        // Average = UNPL = LNPL = 0 while the builder still stamps Status = Ready.
        // Persisting that triple would draw three flat lines pinned at zero, a process
        // the owner never had. An absent row is the honest empty state the widget
        // renders as "builds forward from today — no snapshots recorded yet".
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_ReadyChartWithFullyCollapsedBand_WritesNoRow()
        {
            var team = CreateTeam(1);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamThroughputChart(team, ReadyChart(unpl: 0, average: 0, lnpl: 0));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var rows = await context.ProcessBehaviorSnapshots.CountAsync();
            Assert.That(rows, Is.Zero, "a Ready chart whose whole band collapsed to zero describes no process — recording it would fabricate one");
        }

        [Test]
        public async Task PortfolioFeaturesRefreshed_ReadyChartWithFullyCollapsedBand_WritesNoRow()
        {
            var portfolio = CreatePortfolio(7);
            portfolioRepositoryMock.Setup(x => x.GetById(portfolio.Id)).Returns(portfolio);
            SetupPortfolioThroughputChart(portfolio, ReadyChart(unpl: 0, average: 0, lnpl: 0));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new PortfolioFeaturesRefreshed(portfolio.Id), CancellationToken.None);

            var rows = await context.ProcessBehaviorSnapshots.CountAsync();
            Assert.That(rows, Is.Zero, "the gate lives in the shared per-metric-type recording step, so both owner types inherit it");
        }

        // The gate stays as narrow as the honesty claim: it fires only when the WHOLE band collapsed.
        // XmRCalculator clamps a negative lower limit to zero for zero-bounded data, so a real, busy
        // process routinely reports Lnpl == 0 — folding Lnpl into the predicate would stop recording
        // real data. A live upper limit with a zero centre line is likewise still a band.
        [TestCase(6, 3, 0, TestName = "TeamDataRefreshed_ReadyChartWithClampedLowerLimit_StillRecords")]
        [TestCase(5, 0, 0, TestName = "TeamDataRefreshed_ReadyChartWithZeroCentreLineButLiveUpperLimit_StillRecords")]
        public async Task TeamDataRefreshed_ReadyChartWithPartiallyZeroedBand_StillRecords(int unpl, int average, int lnpl)
        {
            var team = CreateTeam(5);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamThroughputChart(team, ReadyChart(unpl, average, lnpl));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var snapshot = await FindSnapshot(context, team.Id, OwnerType.Team, ProcessBehaviorMetricType.Throughput, Today);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(snapshot, Is.Not.Null, "only a fully collapsed band is the empty state — a partially zeroed band is real data");
                Assert.That(snapshot!.Unpl, Is.EqualTo(unpl));
                Assert.That(snapshot.Average, Is.EqualTo(average));
                Assert.That(snapshot.Lnpl, Is.EqualTo(lnpl));
            }
        }

        // Same-day re-run: a refresh that reads back a collapsed band must not overwrite a real
        // reading with zeros. The gate returns before the upsert, so today's row keeps its values.
        [Test]
        public async Task TeamDataRefreshed_SameDayReRefreshReadsBackACollapsedBand_KeepsTheRecordedReading()
        {
            var team = CreateTeam(1);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamThroughputChart(team, ReadyChart(unpl: 12, average: 8, lnpl: 4));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            SetupTeamThroughputChart(team, ReadyChart(unpl: 0, average: 0, lnpl: 0));
            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var rows = await context.ProcessBehaviorSnapshots.CountAsync();
            var snapshot = await FindSnapshot(context, team.Id, OwnerType.Team, ProcessBehaviorMetricType.Throughput, Today);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(rows, Is.EqualTo(1), "a collapsed re-read adds no row either");
                Assert.That(snapshot!.Unpl, Is.EqualTo(12), "a zeroed re-read must not overwrite a real reading");
                Assert.That(snapshot.Average, Is.EqualTo(8));
                Assert.That(snapshot.Lnpl, Is.EqualTo(4));
            }
        }

        // -----------------------------------------------------------------
        // Idempotency (DDD-5) — one row per (owner, type, metric, day).
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_SameDayReRefresh_OverwritesInPlace()
        {
            var team = CreateTeam(1);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamThroughputChart(team, ReadyChart(unpl: 10, average: 6, lnpl: 2));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            SetupTeamThroughputChart(team, ReadyChart(unpl: 30, average: 20, lnpl: 10));
            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var rows = await context.ProcessBehaviorSnapshots.CountAsync();
            var snapshot = await FindSnapshot(context, team.Id, OwnerType.Team, ProcessBehaviorMetricType.Throughput, Today);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(rows, Is.EqualTo(1), "exactly one row per (owner, metric, day) after a same-day re-refresh");
                Assert.That(snapshot!.Unpl, Is.EqualTo(30), "the surviving row carries the latest reading");
                Assert.That(snapshot.Average, Is.EqualTo(20));
                Assert.That(snapshot.Lnpl, Is.EqualTo(10));
            }
        }

        [Test]
        public async Task TeamDataRefreshed_ForeignOwnerRowSameDay_AddsOwnRow_LeavesForeignRowUntouched()
        {
            var team = CreateTeam(42);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);

            const int foreignOwnerId = 999;
            using (var seedContext = CreateContext())
            {
                seedContext.ProcessBehaviorSnapshots.Add(new ProcessBehaviorSnapshot
                {
                    OwnerId = foreignOwnerId,
                    OwnerType = OwnerType.Team,
                    MetricType = ProcessBehaviorMetricType.Throughput,
                    RecordedAt = Today,
                    Unpl = 500,
                    Average = 500,
                    Lnpl = 500,
                });
                await seedContext.SaveChangesAsync();
            }

            SetupTeamThroughputChart(team, ReadyChart(unpl: 3, average: 2, lnpl: 1));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var ownRow = await FindSnapshot(context, team.Id, OwnerType.Team, ProcessBehaviorMetricType.Throughput, Today);
            var foreignRow = await FindSnapshot(context, foreignOwnerId, OwnerType.Team, ProcessBehaviorMetricType.Throughput, Today);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ownRow, Is.Not.Null, "the recorder must add its own row, not reuse a foreign owner's row");
                Assert.That(ownRow!.Unpl, Is.EqualTo(3));
                Assert.That(foreignRow, Is.Not.Null);
                Assert.That(foreignRow!.Unpl, Is.EqualTo(500), "the foreign owner's row must be left untouched");
            }
        }

        // -----------------------------------------------------------------
        // Failure isolation (US-02 AC4 / DDD-6) — the refresh path stays green and
        // the structured Error names the ProcessBehavior FAMILY.
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_ChartReadThrows_DoesNotRethrow_AndLogsProcessBehaviorFamily()
        {
            var team = CreateTeam(1);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            teamMetricsServiceMock
                .Setup(x => x.GetThroughputProcessBehaviourChart(
                    It.IsAny<Team>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Throws(new InvalidOperationException("pbc boom"));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await Assert.DoesNotThrowAsync(
                async () => await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None),
                "a recording failure must not break the refresh path — the handler owns its own observability");

            VerifyRecordingFailureLoggedWithProcessBehaviorFamily(
                "the recording-failed Error carries MetricFamily = ProcessBehavior per the ADR-107 contract");
            VerifyNoRecordingFailureLoggedUnderAnyOtherFamily();
        }

        [Test]
        public async Task PortfolioFeaturesRefreshed_RepositoryThrows_DoesNotRethrow_AndLogsProcessBehaviorFamily()
        {
            var portfolio = CreatePortfolio(7);
            portfolioRepositoryMock.Setup(x => x.GetById(portfolio.Id)).Returns(portfolio);
            SetupPortfolioThroughputChart(portfolio, ReadyChart(unpl: 5, average: 3, lnpl: 1));

            var throwingRepo = new Mock<IProcessBehaviorSnapshotRepository>();
            throwingRepo
                .Setup(x => x.GetByPredicate(It.IsAny<Expression<Func<ProcessBehaviorSnapshot, bool>>>()))
                .Throws(new InvalidOperationException("repo boom"));

            using var context = CreateContext();
            var subject = CreateSubject(context, throwingRepo.Object);

            await Assert.DoesNotThrowAsync(
                async () => await subject.HandleAsync(new PortfolioFeaturesRefreshed(portfolio.Id), CancellationToken.None));

            VerifyRecordingFailureLoggedWithProcessBehaviorFamily(
                "a repository failure is reported under the ProcessBehavior family too");
            VerifyNoRecordingFailureLoggedUnderAnyOtherFamily();
        }

        // The inner per-metric-type try only wraps the compute + stage step. A failure raised while
        // FLUSHING the staged rows happens after that scope has closed, so it can only be caught by
        // the outer handler — and it must be reported under the same family, or a persistence outage
        // becomes an unalerted silent data gap.
        [Test]
        public async Task TeamDataRefreshed_SnapshotFlushThrows_DoesNotRethrow_AndLogsProcessBehaviorFamily()
        {
            var team = CreateTeam(1);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamThroughputChart(team, ReadyChart(unpl: 9, average: 6, lnpl: 3));

            var throwingRepo = new Mock<IProcessBehaviorSnapshotRepository>();
            throwingRepo
                .Setup(x => x.GetByPredicate(It.IsAny<Expression<Func<ProcessBehaviorSnapshot, bool>>>()))
                .Returns((ProcessBehaviorSnapshot?)null);
            throwingRepo
                .Setup(x => x.Save())
                .ThrowsAsync(new InvalidOperationException("flush boom"));

            using var context = CreateContext();
            var subject = CreateSubject(context, throwingRepo.Object);

            await Assert.DoesNotThrowAsync(
                async () => await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None),
                "a flush failure must not break the refresh path either");

            VerifyRecordingFailureLoggedWithProcessBehaviorFamily(
                "a failure raised outside the per-metric-type scope is still reported under the ProcessBehavior family");
            VerifyNoRecordingFailureLoggedUnderAnyOtherFamily();
        }

        // -----------------------------------------------------------------
        // Standing slice-01 regression guard — reading the point-in-time chart warms
        // the shared metrics cache under the same (owner, window) keys the widgets
        // read, so the recorder must invalidate it in a finally: on the success path
        // AND on the failure path.
        // -----------------------------------------------------------------
        [TestCase(true, TestName = "TeamDataRefreshed_ChartReadThrows_StillInvalidatesTeamMetricsCache")]
        [TestCase(false, TestName = "TeamDataRefreshed_AfterRecording_InvalidatesTeamMetricsCache")]
        public async Task TeamDataRefreshed_InvalidatesTeamMetricsCache(bool chartReadThrows)
        {
            var team = CreateTeam(1);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);

            if (chartReadThrows)
            {
                teamMetricsServiceMock
                    .Setup(x => x.GetThroughputProcessBehaviourChart(
                        It.IsAny<Team>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                    .Throws(new InvalidOperationException("pbc boom"));
            }
            else
            {
                SetupTeamThroughputChart(team, ReadyChart(unpl: 7, average: 4, lnpl: 1));
            }

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            teamMetricsServiceMock.Verify(
                x => x.InvalidateTeamMetrics(team),
                Times.Once,
                "cache cleanup runs in a finally — both the success and the failure path must leave the warmed cache invalidated");
        }

        [TestCase(true, TestName = "PortfolioFeaturesRefreshed_ChartReadThrows_StillInvalidatesPortfolioMetricsCache")]
        [TestCase(false, TestName = "PortfolioFeaturesRefreshed_AfterRecording_InvalidatesPortfolioMetricsCache")]
        public async Task PortfolioFeaturesRefreshed_InvalidatesPortfolioMetricsCache(bool chartReadThrows)
        {
            var portfolio = CreatePortfolio(7);
            portfolioRepositoryMock.Setup(x => x.GetById(portfolio.Id)).Returns(portfolio);

            if (chartReadThrows)
            {
                portfolioMetricsServiceMock
                    .Setup(x => x.GetThroughputProcessBehaviourChart(
                        It.IsAny<Portfolio>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                    .Throws(new InvalidOperationException("pbc boom"));
            }
            else
            {
                SetupPortfolioThroughputChart(portfolio, ReadyChart(unpl: 7, average: 4, lnpl: 1));
            }

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new PortfolioFeaturesRefreshed(portfolio.Id), CancellationToken.None);

            portfolioMetricsServiceMock.Verify(
                x => x.InvalidatePortfolioMetrics(portfolio),
                Times.Once,
                "the portfolio recorder must invalidate the portfolio metrics cache it warmed, on both paths");
        }

        // -----------------------------------------------------------------
        // Null-owner guards — mirror the sibling recorders' contract.
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_NullTeam_ReturnsWithoutRecording()
        {
            teamRepositoryMock.Setup(x => x.GetById(999)).Returns((Team?)null);

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(999), CancellationToken.None);

            var rows = await context.ProcessBehaviorSnapshots.CountAsync();
            Assert.That(rows, Is.Zero);
        }

        [Test]
        public async Task PortfolioFeaturesRefreshed_NullPortfolio_ReturnsWithoutRecording()
        {
            portfolioRepositoryMock.Setup(x => x.GetById(999)).Returns((Portfolio?)null);

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new PortfolioFeaturesRefreshed(999), CancellationToken.None);

            var rows = await context.ProcessBehaviorSnapshots.CountAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(rows, Is.Zero);
                portfolioMetricsServiceMock.Verify(
                    x => x.GetThroughputProcessBehaviourChart(
                        It.IsAny<Portfolio>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()),
                    Times.Never,
                    "a vanished portfolio must short-circuit before the recorder reads a chart for a null owner");
                portfolioMetricsServiceMock.Verify(
                    x => x.InvalidatePortfolioMetrics(It.IsAny<Portfolio>()),
                    Times.Never,
                    "nothing was read, so there is no warmed cache entry to invalidate");
            }
        }

        // -----------------------------------------------------------------
        // Day grain — the recorder asks for the same as-of-today window the
        // point-in-time throughputPbc widget asks for, so the recorded triple
        // equals what the user sees today.
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_ReadsTheSameAsOfTodayWindowTheWidgetUses()
        {
            var team = CreateTeam(3);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamThroughputChart(team, ReadyChart(unpl: 2, average: 1, lnpl: 0));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            teamMetricsServiceMock.Verify(
                x => x.GetThroughputProcessBehaviourChart(
                    team, TodayDate.AddDays(-DefaultTeamLookbackDays), TodayDate),
                Times.Once,
                "the team window mirrors BaseMetricsView's default range — the span of the team's own throughput history, ending today");
        }

        [Test]
        public async Task PortfolioFeaturesRefreshed_ReadsTheSameAsOfTodayWindowTheWidgetUses()
        {
            var portfolio = CreatePortfolio(4);
            portfolioRepositoryMock.Setup(x => x.GetById(portfolio.Id)).Returns(portfolio);
            SetupPortfolioThroughputChart(portfolio, ReadyChart(unpl: 2, average: 1, lnpl: 0));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new PortfolioFeaturesRefreshed(portfolio.Id), CancellationToken.None);

            portfolioMetricsServiceMock.Verify(
                x => x.GetThroughputProcessBehaviourChart(
                    portfolio, TodayDate.AddDays(-PortfolioLookbackDays), TodayDate),
                Times.Once,
                "PortfolioMetricsView hard-codes defaultDateRange={90} — the recorder must match it");
        }

        // A team that pins fixed throughput dates has an arbitrary window that may sit entirely in
        // the past. Recording "today" against a past window would stamp today's date on limits the
        // team does not have today, so the recorder falls back to a plain as-of-today window instead
        // of the team's pinned span. The pinned span here is deliberately far from the fallback, so a
        // recorder that derived the window from the settings reads a visibly different range.
        [Test]
        public async Task TeamDataRefreshed_TeamPinsFixedThroughputDates_FallsBackToAnAsOfTodayWindow()
        {
            var team = CreateTeam(11);
            team.UseFixedDatesForThroughput = true;
            team.ThroughputHistoryStartDate = TodayDate.AddDays(-90);
            team.ThroughputHistoryEndDate = TodayDate.AddDays(-10);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);

            teamMetricsServiceMock
                .Setup(x => x.GetThroughputProcessBehaviourChart(
                    team, TodayDate.AddDays(-FixedDatesTeamLookbackDays), TodayDate))
                .Returns(ReadyChart(unpl: 8, average: 5, lnpl: 2));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var snapshot = await FindSnapshot(context, team.Id, OwnerType.Team, ProcessBehaviorMetricType.Throughput, Today);
            using (Assert.EnterMultipleScope())
            {
                teamMetricsServiceMock.Verify(
                    x => x.GetThroughputProcessBehaviourChart(
                        team, TodayDate.AddDays(-FixedDatesTeamLookbackDays), TodayDate),
                    Times.Once,
                    "a fixed past window is not an as-of-today window — the recorder uses the 30-day fallback range");
                teamMetricsServiceMock.Verify(
                    x => x.GetWipProcessBehaviourChart(
                        team, TodayDate.AddDays(-FixedDatesTeamLookbackDays), TodayDate),
                    Times.Once,
                    "every family shares the one window LookbackDaysFor computed — a family reading its own range would drift off the recorded day");
                Assert.That(snapshot, Is.Not.Null, "the fallback window still yields a recorded day");
                Assert.That(snapshot!.Average, Is.EqualTo(5));
            }
        }

        // -----------------------------------------------------------------
        // Persistence contract (ADR-106 / DDD-1) — MetricType is stored as the integer
        // ordinal, so the enum is APPEND-ONLY. Pinning every ordinal makes a future
        // alphabetisation or mid-list insertion fail loudly here instead of silently
        // re-mapping every already-shipped snapshot row to a different family.
        // -----------------------------------------------------------------
        [TestCase(ProcessBehaviorMetricType.Throughput, 0)]
        [TestCase(ProcessBehaviorMetricType.WorkItemAge, 1)]
        [TestCase(ProcessBehaviorMetricType.Wip, 2)]
        [TestCase(ProcessBehaviorMetricType.CycleTime, 3)]
        [TestCase(ProcessBehaviorMetricType.Arrivals, 4)]
        [TestCase(ProcessBehaviorMetricType.FeatureSize, 5)]
        public void ProcessBehaviorMetricType_PersistedOrdinal_IsPinned(ProcessBehaviorMetricType family, int persistedOrdinal)
        {
            Assert.That(
                (int)family,
                Is.EqualTo(persistedOrdinal),
                $"{family} is persisted as {persistedOrdinal} — renumbering it re-labels every shipped snapshot row as a different family");
        }

        [Test]
        public void ProcessBehaviorMetricType_EveryDeclaredMember_HasAPinnedOrdinal()
        {
            Assert.That(
                Enum.GetValues<ProcessBehaviorMetricType>(),
                Is.EquivalentTo(AllFamilies),
                "a newly appended family must also be added to the ordinal-pinning cases above, or its persisted ordinal ships unguarded");
        }

        // -----------------------------------------------------------------
        // Scenario 13 (US-05 AC1) — one shared pipeline, one row per family, each row
        // carrying its OWN triple. The assertion compares the exact family SET and each
        // family's own numbers, so five copies of Throughput's reading would satisfy a
        // row count but fail here.
        // Scenario 14 (D8 / US-05 AC2) — Feature Size is portfolio-only, enforced
        // structurally: there is no team-side Feature Size read method to call, so the
        // team SET can never contain it.
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_ReadyBaselines_RecordsOneDistinguishableRowPerTeamFamily()
        {
            var team = CreateTeam(42);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamChartsForAllFamilies(team);

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var rows = await RowsFor(context, team.Id, OwnerType.Team);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    rows.Select(r => r.MetricType),
                    Is.EquivalentTo(TeamFamilies),
                    "the team recorder reads all five team families — Feature Size has no team-side read method, so it is structurally absent");
                AssertEachRowCarriesItsOwnFamilysTriple(rows);
            }
        }

        [Test]
        public async Task PortfolioFeaturesRefreshed_ReadyBaselines_RecordsOneDistinguishableRowPerPortfolioFamily()
        {
            var portfolio = CreatePortfolio(7);
            portfolioRepositoryMock.Setup(x => x.GetById(portfolio.Id)).Returns(portfolio);
            SetupPortfolioChartsForAllFamilies(portfolio);

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new PortfolioFeaturesRefreshed(portfolio.Id), CancellationToken.None);

            var rows = await RowsFor(context, portfolio.Id, OwnerType.Portfolio);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    rows.Select(r => r.MetricType),
                    Is.EquivalentTo(PortfolioFamilies),
                    "the portfolio recorder reads the five shared families PLUS portfolio-only Feature Size");
                AssertEachRowCarriesItsOwnFamilysTriple(rows);
            }
        }

        // -----------------------------------------------------------------
        // Scenario 13 (DDD-6) — per-family failure isolation, observable for the first
        // time now that more than one family is recorded: the inner per-family try exists
        // precisely so a failing family cannot discard the rows its siblings staged.
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_OneFamilyThrows_StillRecordsTheOtherFamilies_AndLogsExactlyOneFailure()
        {
            var team = CreateTeam(42);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamChartsForAllFamilies(team);
            SetupTeamChartThrows(team, ThrowingFamily, new InvalidOperationException("work item age boom"));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var rows = await RowsFor(context, team.Id, OwnerType.Team);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    rows.Select(r => r.MetricType),
                    Is.EquivalentTo(TeamFamiliesExcept(ThrowingFamily)),
                    "one failing family must not discard the four rows the healthy families staged");
                VerifyRecordingFailureLoggedWithProcessBehaviorFamily(
                    "exactly one family failed, so exactly one failure is reported under the ProcessBehavior family",
                    Times.Once);
            }
        }

        // -----------------------------------------------------------------
        // Honesty gate, per family (D6) — a collapsed band in one family says nothing
        // about the others, so the gate suppresses that family's row alone.
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_OneFamilyReadyButFullyCollapsed_RecordsOnlyTheFamiliesWithAProcess()
        {
            var team = CreateTeam(42);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamChartsForAllFamilies(team);
            SetupTeamChart(team, CollapsedFamily, ReadyChart(unpl: 0, average: 0, lnpl: 0));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var rows = await RowsFor(context, team.Id, OwnerType.Team);
            Assert.That(
                rows.Select(r => r.MetricType),
                Is.EquivalentTo(TeamFamiliesExcept(CollapsedFamily)),
                "the ready-but-zero gate is per family — a collapsed band must not suppress the families that do have a process");
        }

        // -----------------------------------------------------------------
        // Idempotency across families (DDD-5) — one row per
        // (OwnerId, OwnerType, MetricType, RecordedAt), so a second same-day run updates
        // each family's own row instead of adding six duplicates.
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_SameDayReRefresh_UpsertsEveryFamilyInPlace()
        {
            var team = CreateTeam(42);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamChartsForAllFamilies(team);

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            foreach (var family in TeamFamilies)
            {
                SetupTeamChart(team, family, RerunChartFor(family));
            }

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var rows = await RowsFor(context, team.Id, OwnerType.Team);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(rows, Has.Count.EqualTo(TeamFamilies.Length), "a same-day re-refresh upserts in place — no family gains a duplicate row");
                foreach (var row in rows)
                {
                    Assert.That(
                        row.Unpl,
                        Is.EqualTo(RerunChartFor(row.MetricType).UpperNaturalProcessLimit),
                        $"{row.MetricType}'s surviving row carries the latest reading");
                }
            }
        }
    }
}
