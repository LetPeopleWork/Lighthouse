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
    public class PercentilesOverTimeRecordingHandlerTests
    {
        private static readonly int[] Horizons = [30, 60, 90];

        // ADR-107 observability contract: operator alerting filters on the metric FAMILY, so every
        // failure this handler reports — cycle time or work item age — must carry "Percentiles".
        // Metric TYPES (CycleTime / WorkItemAge) leaking into {MetricFamily} silently break those rules.
        private const string PercentilesFamily = "Percentiles";

        private DbContextOptions<LighthouseAppContext> options = null!;
        private Mock<ICryptoService> cryptoServiceMock = null!;
        private Mock<ILogger<LighthouseAppContext>> appContextLoggerMock = null!;

        private Mock<ITeamMetricsService> teamMetricsServiceMock = null!;
        private Mock<IPortfolioMetricsService> portfolioMetricsServiceMock = null!;
        private Mock<IRepository<Team>> teamRepositoryMock = null!;
        private Mock<IRepository<Portfolio>> portfolioRepositoryMock = null!;
        private Mock<ILogger<PercentilesOverTimeRecordingHandler>> handlerLoggerMock = null!;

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
            handlerLoggerMock = new Mock<ILogger<PercentilesOverTimeRecordingHandler>>();
        }

        private LighthouseAppContext CreateContext()
        {
            return new LighthouseAppContext(options, cryptoServiceMock.Object, appContextLoggerMock.Object);
        }

        private PercentilesOverTimeSnapshotRepository CreateSnapshotRepository(LighthouseAppContext context)
        {
            return new PercentilesOverTimeSnapshotRepository(context, Mock.Of<ILogger<PercentilesOverTimeSnapshotRepository>>());
        }

        private PercentilesOverTimeRecordingHandler CreateSubject(
            LighthouseAppContext context, IPercentilesOverTimeSnapshotRepository? snapshotRepository = null)
        {
            var snapshotRepo = snapshotRepository ?? CreateSnapshotRepository(context);
            return new PercentilesOverTimeRecordingHandler(
                teamMetricsServiceMock.Object,
                portfolioMetricsServiceMock.Object,
                teamRepositoryMock.Object,
                portfolioRepositoryMock.Object,
                snapshotRepo,
                new PercentileSnapshotWriter(snapshotRepo, Clock),
                handlerLoggerMock.Object);
        }

        private static Team CreateTeam(int id = 1)
        {
            return new Team
            {
                Id = id,
                Name = $"Test Team {id}",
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

        private static List<PercentileValue> Percentiles(int p50, int p70, int p85, int p95)
        {
            return
            [
                new PercentileValue(50, p50),
                new PercentileValue(70, p70),
                new PercentileValue(85, p85),
                new PercentileValue(95, p95),
            ];
        }

        // The day under test comes from the SAME clock the subject reads, pinned to a fixed instant.
        // Taking it from the machine's clock instead would make the assertion hold for every possible
        // value of "today" and prove nothing.
        private static readonly FakeLighthouseClock Clock =
            new(new DateTimeOffset(2026, 3, 17, 9, 30, 0, TimeSpan.Zero), TimeZoneInfo.Utc);

        private static DateTime TodayDate => Clock.TodayAsUtcMidnight;

        private static DateOnly Today => Clock.Today;

        private async Task<PercentilesOverTimeSnapshot?> FindSnapshot(
            LighthouseAppContext context, int ownerId, OwnerType ownerType, int horizon, DateOnly recordedAt)
        {
            return await FindSnapshot(context, ownerId, ownerType, MetricType.CycleTime, horizon, recordedAt);
        }

        private async Task<PercentilesOverTimeSnapshot?> FindSnapshot(
            LighthouseAppContext context, int ownerId, OwnerType ownerType, MetricType metricType, int horizon, DateOnly recordedAt)
        {
            return await context.PercentilesOverTimeSnapshots
                .SingleOrDefaultAsync(s =>
                    s.OwnerId == ownerId &&
                    s.OwnerType == ownerType &&
                    s.MetricType == metricType &&
                    s.Horizon == horizon &&
                    s.RecordedAt == recordedAt);
        }

        private static Task<int> CountSnapshots(LighthouseAppContext context, MetricType metricType)
        {
            return context.PercentilesOverTimeSnapshots.CountAsync(s => s.MetricType == metricType);
        }

        private static string? MetricFamilyOf(object? state)
        {
            if (state is not IEnumerable<KeyValuePair<string, object?>> properties)
            {
                return null;
            }

            return properties.FirstOrDefault(p => p.Key == "MetricFamily").Value as string;
        }

        private void VerifyRecordingFailureLoggedWithPercentilesFamily(string because)
        {
            handlerLoggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((state, _) => MetricFamilyOf(state) == PercentilesFamily),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.AtLeastOnce,
                because);
        }

        private void VerifyNoRecordingFailureLoggedUnderAnyOtherFamily()
        {
            handlerLoggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((state, _) => MetricFamilyOf(state) != PercentilesFamily),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Never,
                "the metric TYPE (CycleTime / WorkItemAge) must never leak into {MetricFamily} — operator alert rules filter on the family");
        }

        // -----------------------------------------------------------------
        // Scenario 2 — a refresh records today's CT percentiles for every horizon
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_RecordsOneRowPerHorizon_WithHorizonScopedPercentiles()
        {
            var team = CreateTeam(42);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);

            // Each horizon reads an as-of-today window [today-H, today] and yields
            // horizon-specific percentile values so we can prove the right window is used.
            teamMetricsServiceMock
                .Setup(x => x.GetCycleTimePercentilesForTeam(team, TodayDate.AddDays(-30), TodayDate))
                .Returns(Percentiles(11, 12, 13, 14));
            teamMetricsServiceMock
                .Setup(x => x.GetCycleTimePercentilesForTeam(team, TodayDate.AddDays(-60), TodayDate))
                .Returns(Percentiles(21, 22, 23, 24));
            teamMetricsServiceMock
                .Setup(x => x.GetCycleTimePercentilesForTeam(team, TodayDate.AddDays(-90), TodayDate))
                .Returns(Percentiles(31, 32, 33, 34));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var total = await CountSnapshots(context, MetricType.CycleTime);
            Assert.That(total, Is.EqualTo(3), "one row per horizon {30,60,90} must be recorded");

            var h30 = await FindSnapshot(context, team.Id, OwnerType.Team, 30, Today);
            var h60 = await FindSnapshot(context, team.Id, OwnerType.Team, 60, Today);
            var h90 = await FindSnapshot(context, team.Id, OwnerType.Team, 90, Today);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(h30, Is.Not.Null);
                Assert.That(h30!.P50, Is.EqualTo(11));
                Assert.That(h30.P70, Is.EqualTo(12));
                Assert.That(h30.P85, Is.EqualTo(13));
                Assert.That(h30.P95, Is.EqualTo(14));
                Assert.That(h30.RecordedAt, Is.EqualTo(Today));

                Assert.That(h60, Is.Not.Null);
                Assert.That(h60!.P50, Is.EqualTo(21));
                Assert.That(h60.P95, Is.EqualTo(24));

                Assert.That(h90, Is.Not.Null);
                Assert.That(h90!.P50, Is.EqualTo(31));
                Assert.That(h90.P95, Is.EqualTo(34));
            }
        }

        [Test]
        public async Task PortfolioFeaturesRefreshed_RecordsOneRowPerHorizon_WithHorizonScopedPercentiles()
        {
            var portfolio = CreatePortfolio(7);
            portfolioRepositoryMock.Setup(x => x.GetById(portfolio.Id)).Returns(portfolio);

            teamMetricsServiceMock.Reset();
            portfolioMetricsServiceMock
                .Setup(x => x.GetCycleTimePercentilesForPortfolio(portfolio, TodayDate.AddDays(-30), TodayDate))
                .Returns(Percentiles(1, 2, 3, 4));
            portfolioMetricsServiceMock
                .Setup(x => x.GetCycleTimePercentilesForPortfolio(portfolio, TodayDate.AddDays(-60), TodayDate))
                .Returns(Percentiles(5, 6, 7, 8));
            portfolioMetricsServiceMock
                .Setup(x => x.GetCycleTimePercentilesForPortfolio(portfolio, TodayDate.AddDays(-90), TodayDate))
                .Returns(Percentiles(9, 10, 11, 12));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new PortfolioFeaturesRefreshed(portfolio.Id), CancellationToken.None);

            var total = await CountSnapshots(context, MetricType.CycleTime);
            Assert.That(total, Is.EqualTo(3));

            var h60 = await FindSnapshot(context, portfolio.Id, OwnerType.Portfolio, 60, Today);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(h60, Is.Not.Null);
                Assert.That(h60!.OwnerType, Is.EqualTo(OwnerType.Portfolio));
                Assert.That(h60.MetricType, Is.EqualTo(MetricType.CycleTime));
                Assert.That(h60.P50, Is.EqualTo(5));
                Assert.That(h60.P95, Is.EqualTo(8));
            }
        }

        // -----------------------------------------------------------------
        // Scenario 3 — same-day re-refresh overwrites in place (one row per key)
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_SameDayReRefresh_OverwritesInPlace()
        {
            var team = CreateTeam(1);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);

            SetupTeamPercentiles(team, h30: Percentiles(1, 1, 1, 1), h60: Percentiles(2, 2, 2, 2), h90: Percentiles(3, 3, 3, 3));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            // Second refresh — same day, changed values.
            SetupTeamPercentiles(team, h30: Percentiles(10, 10, 10, 10), h60: Percentiles(20, 20, 20, 20), h90: Percentiles(30, 30, 30, 30));
            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var total = await CountSnapshots(context, MetricType.CycleTime);
            Assert.That(total, Is.EqualTo(3), "exactly one row per (owner, metric, horizon, day) after re-refresh");

            var h30 = await FindSnapshot(context, team.Id, OwnerType.Team, 30, Today);
            Assert.That(h30!.P50, Is.EqualTo(10), "the same-day row must carry the latest values");
        }

        // -----------------------------------------------------------------
        // Scenario 4 — forward-only: only today is recorded, no earlier days
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_RecordsOnlyToday_NeverFabricatesEarlierDays()
        {
            var team = CreateTeam(1);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamPercentiles(team, h30: Percentiles(1, 1, 1, 1), h60: Percentiles(2, 2, 2, 2), h90: Percentiles(3, 3, 3, 3));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var recordedDays = await context.PercentilesOverTimeSnapshots
                .Select(s => s.RecordedAt)
                .Distinct()
                .ToListAsync();
            Assert.That(recordedDays, Is.EquivalentTo(new[] { Today }),
                "the recorder is forward-only — it may only write today's row, never backfill earlier days");
        }

        // -----------------------------------------------------------------
        // Scenario 5 — failure isolation: recording error does not break the
        // refresh path and emits a structured recording-failed Error log.
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_MetricsReadThrows_DoesNotRethrow_AndLogsStructuredError()
        {
            var team = CreateTeam(1);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            teamMetricsServiceMock
                .Setup(x => x.GetCycleTimePercentilesForTeam(It.IsAny<Team>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Throws(new InvalidOperationException("metrics boom"));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await Assert.DoesNotThrowAsync(
                async () => await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None),
                "a recording failure must not break the refresh path — the dispatcher swallows nothing for us");

            VerifyRecordingFailureLoggedWithPercentilesFamily(
                "a structured recording-failed Error must be logged, carrying the Percentiles family per ADR-107");
            VerifyNoRecordingFailureLoggedUnderAnyOtherFamily();
        }

        [Test]
        public async Task PortfolioFeaturesRefreshed_RepositoryThrows_DoesNotRethrow_AndLogsStructuredError()
        {
            var portfolio = CreatePortfolio(7);
            portfolioRepositoryMock.Setup(x => x.GetById(portfolio.Id)).Returns(portfolio);
            portfolioMetricsServiceMock
                .Setup(x => x.GetCycleTimePercentilesForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(Percentiles(1, 2, 3, 4));

            var throwingRepo = new Mock<IPercentilesOverTimeSnapshotRepository>();
            throwingRepo
                .Setup(x => x.GetByPredicate(It.IsAny<Expression<Func<PercentilesOverTimeSnapshot, bool>>>()))
                .Throws(new InvalidOperationException("repo boom"));

            using var context = CreateContext();
            var subject = CreateSubject(context, throwingRepo.Object);

            await Assert.DoesNotThrowAsync(
                async () => await subject.HandleAsync(new PortfolioFeaturesRefreshed(portfolio.Id), CancellationToken.None));

            VerifyRecordingFailureLoggedWithPercentilesFamily(
                "a repository failure is reported under the Percentiles family too");
            VerifyNoRecordingFailureLoggedUnderAnyOtherFamily();
        }

        // -----------------------------------------------------------------
        // Null-owner guards — mirror the sibling recorder's contract.
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_NullTeam_ReturnsWithoutRecording()
        {
            teamRepositoryMock.Setup(x => x.GetById(999)).Returns((Team?)null);

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(999), CancellationToken.None);

            var count = await context.PercentilesOverTimeSnapshots.CountAsync();
            Assert.That(count, Is.Zero);
        }

        [Test]
        public async Task PortfolioFeaturesRefreshed_NullPortfolio_ReturnsWithoutRecording()
        {
            portfolioRepositoryMock.Setup(x => x.GetById(999)).Returns((Portfolio?)null);

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new PortfolioFeaturesRefreshed(999), CancellationToken.None);

            var count = await context.PercentilesOverTimeSnapshots.CountAsync();
            Assert.That(count, Is.Zero);
        }

        [Test]
        public async Task TeamDataRefreshed_NullTeam_ReadsNoMetrics_AndLeavesTheCacheAlone()
        {
            teamRepositoryMock.Setup(x => x.GetById(999)).Returns((Team?)null);

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(999), CancellationToken.None);

            teamMetricsServiceMock.VerifyNoOtherCalls();
        }

        [Test]
        public async Task PortfolioFeaturesRefreshed_NullPortfolio_ReadsNoMetrics_AndLeavesTheCacheAlone()
        {
            portfolioRepositoryMock.Setup(x => x.GetById(999)).Returns((Portfolio?)null);

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new PortfolioFeaturesRefreshed(999), CancellationToken.None);

            portfolioMetricsServiceMock.VerifyNoOtherCalls();
        }

        [Test]
        public async Task TeamDataRefreshed_SaveThrows_DoesNotRethrow_AndLogsStructuredError()
        {
            var team = CreateTeam(1);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            teamMetricsServiceMock
                .Setup(x => x.GetCycleTimePercentilesForTeam(It.IsAny<Team>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(Percentiles(1, 2, 3, 4));

            var refusingRepo = new Mock<IPercentilesOverTimeSnapshotRepository>();
            refusingRepo.Setup(x => x.Save()).ThrowsAsync(new InvalidOperationException("save boom"));

            using var context = CreateContext();
            var subject = CreateSubject(context, refusingRepo.Object);

            await Assert.DoesNotThrowAsync(
                async () => await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None));

            VerifyRecordingFailureLoggedWithPercentilesFamily(
                "a failed save is reported under the Percentiles family like any other recording failure");
        }

        // -----------------------------------------------------------------
        // ValueFor must tolerate a percentile that the metrics reader omits —
        // the missing percentile is recorded as 0, never throwing. (Guards the
        // FirstOrDefault-vs-First distinction in the percentile lookup.)
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_ReadingOmitsAPercentile_RecordsZeroForIt_WithoutThrowing()
        {
            var team = CreateTeam(3);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);

            // The reader returns only P50/P70/P85 for every horizon — P95 is absent.
            static List<PercentileValue> PartialReading() =>
            [
                new PercentileValue(50, 8),
                new PercentileValue(70, 9),
                new PercentileValue(85, 10),
            ];
            teamMetricsServiceMock
                .Setup(x => x.GetCycleTimePercentilesForTeam(team, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(PartialReading());

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var total = await CountSnapshots(context, MetricType.CycleTime);
            var h30 = await FindSnapshot(context, team.Id, OwnerType.Team, 30, Today);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(total, Is.EqualTo(3), "recording must complete for all horizons even when a percentile is missing");
                Assert.That(h30, Is.Not.Null);
                Assert.That(h30!.P50, Is.EqualTo(8));
                Assert.That(h30.P85, Is.EqualTo(10));
                Assert.That(h30.P95, Is.Zero, "an omitted percentile is stored as 0, not an error");
            }
        }

        // -----------------------------------------------------------------
        // The same-day upsert key is the FULL (owner, type, metric, horizon, day)
        // tuple: a foreign owner's row for the same day/horizon must NOT be picked
        // up as "the existing row". Guards the conjunction in the upsert predicate.
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_ForeignOwnerRowSameDayAndHorizon_AddsOwnRow_LeavesForeignRowUntouched()
        {
            var team = CreateTeam(42);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);

            const int foreignOwnerId = 999;
            using (var seedContext = CreateContext())
            {
                // A different team already has a today/horizon-30 cycle-time row.
                seedContext.PercentilesOverTimeSnapshots.Add(new PercentilesOverTimeSnapshot
                {
                    OwnerId = foreignOwnerId,
                    OwnerType = OwnerType.Team,
                    MetricType = MetricType.CycleTime,
                    Horizon = 30,
                    RecordedAt = Today,
                    P50 = 500,
                    P70 = 500,
                    P85 = 500,
                    P95 = 500,
                });
                await seedContext.SaveChangesAsync();
            }

            SetupTeamPercentiles(team, h30: Percentiles(1, 1, 1, 1), h60: Percentiles(2, 2, 2, 2), h90: Percentiles(3, 3, 3, 3));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var ownRow = await FindSnapshot(context, team.Id, OwnerType.Team, 30, Today);
            var foreignRow = await FindSnapshot(context, foreignOwnerId, OwnerType.Team, 30, Today);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ownRow, Is.Not.Null, "the recorder must add its own row, not reuse a foreign owner's row");
                Assert.That(ownRow!.P50, Is.EqualTo(1));
                Assert.That(foreignRow, Is.Not.Null);
                Assert.That(foreignRow!.P50, Is.EqualTo(500), "the foreign owner's row must be left untouched");
            }
        }

        // -----------------------------------------------------------------
        // Reading the point-in-time percentiles warms the shared metrics cache
        // under the same (owner, window) keys the Flow Overview widgets read.
        // The recorder MUST invalidate that cache afterwards so the UI recomputes
        // on settled data instead of serving the recorder's mid-refresh snapshot
        // (regression: NamedCycleTimePercentiles E2E — the Default percentile was
        // served the recorder's stale, partially-seeded value).
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_AfterRecording_InvalidatesTeamMetricsCache()
        {
            var team = CreateTeam(1);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamPercentiles(team, h30: Percentiles(1, 1, 1, 1), h60: Percentiles(2, 2, 2, 2), h90: Percentiles(3, 3, 3, 3));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            teamMetricsServiceMock.Verify(
                x => x.InvalidateTeamMetrics(team),
                Times.Once,
                "reading percentiles warms the UI metrics cache — the recorder must invalidate it so the UI recomputes on settled data");
        }

        [Test]
        public async Task TeamDataRefreshed_MetricsReadThrows_StillInvalidatesTeamMetricsCache()
        {
            var team = CreateTeam(1);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            teamMetricsServiceMock
                .Setup(x => x.GetCycleTimePercentilesForTeam(It.IsAny<Team>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Throws(new InvalidOperationException("metrics boom"));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            teamMetricsServiceMock.Verify(
                x => x.InvalidateTeamMetrics(team),
                Times.Once,
                "cache cleanup runs in a finally — a mid-loop failure must still leave the warmed cache invalidated");
        }

        [Test]
        public async Task PortfolioFeaturesRefreshed_AfterRecording_InvalidatesPortfolioMetricsCache()
        {
            var portfolio = CreatePortfolio(7);
            portfolioRepositoryMock.Setup(x => x.GetById(portfolio.Id)).Returns(portfolio);
            portfolioMetricsServiceMock
                .Setup(x => x.GetCycleTimePercentilesForPortfolio(portfolio, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(Percentiles(1, 2, 3, 4));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new PortfolioFeaturesRefreshed(portfolio.Id), CancellationToken.None);

            portfolioMetricsServiceMock.Verify(
                x => x.InvalidatePortfolioMetrics(portfolio),
                Times.Once,
                "the portfolio recorder must invalidate the portfolio metrics cache it warmed");
        }

        // -----------------------------------------------------------------
        // Milestone-2 Scenario 8 — age percentiles ride the SAME daily pipeline.
        // One WIA row per owner per day, horizon-less (NoHorizon sentinel), written
        // by the very handler that writes the cycle-time rows — no second recorder.
        // -----------------------------------------------------------------
        [Test]
        public async Task TeamDataRefreshed_RecordsTodaysWorkItemAgePercentiles_AsASingleHorizonlessRow()
        {
            var team = CreateTeam(42);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamPercentiles(team, h30: Percentiles(1, 1, 1, 1), h60: Percentiles(2, 2, 2, 2), h90: Percentiles(3, 3, 3, 3));
            teamMetricsServiceMock
                .Setup(x => x.GetWorkItemAgePercentilesForTeam(team, TodayDate))
                .Returns(Percentiles(4, 6, 9, 13));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var cycleTimeRows = await CountSnapshots(context, MetricType.CycleTime);
            var ageRows = await CountSnapshots(context, MetricType.WorkItemAge);
            var wia = await FindSnapshot(
                context, team.Id, OwnerType.Team, MetricType.WorkItemAge, PercentilesOverTimeSnapshot.NoHorizon, Today);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(cycleTimeRows, Is.EqualTo(3), "the cycle-time horizons keep being recorded by the same pass");
                Assert.That(ageRows, Is.EqualTo(1), "work item age has no horizon dimension — exactly one row per owner per day");
                Assert.That(wia, Is.Not.Null);
                Assert.That(wia!.Horizon, Is.Zero, "the horizon-less row carries the NoHorizon sentinel, never NULL");
                Assert.That(wia.RecordedAt, Is.EqualTo(Today));
                Assert.That(wia.P50, Is.EqualTo(4));
                Assert.That(wia.P70, Is.EqualTo(6));
                Assert.That(wia.P85, Is.EqualTo(9));
                Assert.That(wia.P95, Is.EqualTo(13));
            }
        }

        [Test]
        public async Task PortfolioFeaturesRefreshed_RecordsTodaysWorkItemAgePercentiles_AsASingleHorizonlessRow()
        {
            var portfolio = CreatePortfolio(7);
            portfolioRepositoryMock.Setup(x => x.GetById(portfolio.Id)).Returns(portfolio);
            portfolioMetricsServiceMock
                .Setup(x => x.GetCycleTimePercentilesForPortfolio(portfolio, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(Percentiles(1, 2, 3, 4));
            portfolioMetricsServiceMock
                .Setup(x => x.GetWorkItemAgePercentilesForPortfolio(portfolio, TodayDate))
                .Returns(Percentiles(2, 3, 5, 8));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new PortfolioFeaturesRefreshed(portfolio.Id), CancellationToken.None);

            var ageRows = await CountSnapshots(context, MetricType.WorkItemAge);
            var wia = await FindSnapshot(
                context, portfolio.Id, OwnerType.Portfolio, MetricType.WorkItemAge, PercentilesOverTimeSnapshot.NoHorizon, Today);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ageRows, Is.EqualTo(1));
                Assert.That(wia, Is.Not.Null);
                Assert.That(wia!.OwnerType, Is.EqualTo(OwnerType.Portfolio));
                Assert.That(wia.Horizon, Is.Zero);
                Assert.That(wia.P50, Is.EqualTo(2));
                Assert.That(wia.P95, Is.EqualTo(8));
            }
        }

        [Test]
        public async Task TeamDataRefreshed_SameDayReRefresh_OverwritesTheWorkItemAgeRowInPlace()
        {
            var team = CreateTeam(1);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamPercentiles(team, h30: Percentiles(1, 1, 1, 1), h60: Percentiles(2, 2, 2, 2), h90: Percentiles(3, 3, 3, 3));
            teamMetricsServiceMock
                .Setup(x => x.GetWorkItemAgePercentilesForTeam(team, TodayDate))
                .Returns(Percentiles(4, 4, 4, 4));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            teamMetricsServiceMock
                .Setup(x => x.GetWorkItemAgePercentilesForTeam(team, TodayDate))
                .Returns(Percentiles(40, 40, 40, 40));
            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            var ageRows = await CountSnapshots(context, MetricType.WorkItemAge);
            var wia = await FindSnapshot(
                context, team.Id, OwnerType.Team, MetricType.WorkItemAge, PercentilesOverTimeSnapshot.NoHorizon, Today);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ageRows, Is.EqualTo(1), "a same-day re-refresh must upsert the age row, never accrue a duplicate");
                Assert.That(wia!.P50, Is.EqualTo(40), "the surviving row carries the latest reading");
            }
        }

        [Test]
        public async Task TeamDataRefreshed_WorkItemAgeReadThrows_KeepsCycleTimeRows_LogsError_AndStillInvalidatesCache()
        {
            var team = CreateTeam(5);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamPercentiles(team, h30: Percentiles(1, 1, 1, 1), h60: Percentiles(2, 2, 2, 2), h90: Percentiles(3, 3, 3, 3));
            teamMetricsServiceMock
                .Setup(x => x.GetWorkItemAgePercentilesForTeam(It.IsAny<Team>(), It.IsAny<DateTime>()))
                .Throws(new InvalidOperationException("age boom"));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await Assert.DoesNotThrowAsync(
                async () => await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None),
                "a failing age read must not break the refresh path");

            var cycleTimeRows = await CountSnapshots(context, MetricType.CycleTime);
            var ageRows = await CountSnapshots(context, MetricType.WorkItemAge);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(cycleTimeRows, Is.EqualTo(3), "cycle-time rows written before the age failure must still be persisted");
                Assert.That(ageRows, Is.Zero);
            }

            // The age read is a WorkItemAge metric TYPE, but it belongs to the Percentiles metric
            // FAMILY — the property operators alert on. Logging "WorkItemAge" here silently stops an
            // alert rule filtering MetricFamily == "Percentiles" from matching.
            VerifyRecordingFailureLoggedWithPercentilesFamily(
                "the age failure is reported under the Percentiles family, not the WorkItemAge metric type");
            VerifyNoRecordingFailureLoggedUnderAnyOtherFamily();

            teamMetricsServiceMock.Verify(
                x => x.InvalidateTeamMetrics(team),
                Times.Once,
                "the age read warms the same shared metrics cache — cleanup must still run on the failure path");
        }

        [Test]
        public async Task TeamDataRefreshed_AfterRecordingAgePercentiles_StillInvalidatesTeamMetricsCacheExactlyOnce()
        {
            var team = CreateTeam(9);
            teamRepositoryMock.Setup(x => x.GetById(team.Id)).Returns(team);
            SetupTeamPercentiles(team, h30: Percentiles(1, 1, 1, 1), h60: Percentiles(2, 2, 2, 2), h90: Percentiles(3, 3, 3, 3));
            teamMetricsServiceMock
                .Setup(x => x.GetWorkItemAgePercentilesForTeam(team, TodayDate))
                .Returns(Percentiles(4, 4, 4, 4));

            using var context = CreateContext();
            var subject = CreateSubject(context);

            await subject.HandleAsync(new TeamDataRefreshed(team.Id), CancellationToken.None);

            teamMetricsServiceMock.Verify(
                x => x.InvalidateTeamMetrics(team),
                Times.Once,
                "reading age percentiles warms the shared cache too — one cleanup covers both families in a single pass");
        }

        private void SetupTeamPercentiles(
            Team team, List<PercentileValue> h30, List<PercentileValue> h60, List<PercentileValue> h90)
        {
            teamMetricsServiceMock
                .Setup(x => x.GetCycleTimePercentilesForTeam(team, TodayDate.AddDays(-30), TodayDate))
                .Returns(h30);
            teamMetricsServiceMock
                .Setup(x => x.GetCycleTimePercentilesForTeam(team, TodayDate.AddDays(-60), TodayDate))
                .Returns(h60);
            teamMetricsServiceMock
                .Setup(x => x.GetCycleTimePercentilesForTeam(team, TodayDate.AddDays(-90), TodayDate))
                .Returns(h90);
        }
    }
}
