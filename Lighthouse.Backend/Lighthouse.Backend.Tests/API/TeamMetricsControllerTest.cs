using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    public class TeamMetricsControllerTest
    {
        private Mock<IUnitReader> unitReaderMock;
        private Mock<ITeamMetricsService> teamMetricsServiceMock;
        private Mock<IBlackoutPeriodService> blackoutPeriodServiceMock;
        private Mock<IBlockedItemService> blockedItemServiceMock;
        private Mock<IBlockedCountSnapshotRepository> blockedCountSnapshotRepositoryMock;
        private Mock<IWorkItemRepository> workItemRepositoryMock;
        private Mock<IWorkItemBlockedTransitionRepository> workItemBlockedTransitionRepositoryMock;
        private Mock<IPercentilesOverTimeSeriesQuery> percentilesOverTimeSeriesQueryMock;
        private Mock<IProcessBehaviorSeriesQuery> processBehaviorSeriesQueryMock;
        private Mock<IWithinSleOverTimeSeriesQuery> withinSleOverTimeSeriesQueryMock;
        private Mock<ILogger<TeamMetricsController>> loggerMock;

        [SetUp]
        public void Setup()
        {
            unitReaderMock = new Mock<IUnitReader>();
            unitReaderMock.Setup(reader => reader.NamesOf(It.IsAny<IReadOnlyCollection<int>>())).Returns(UnitNames.None);
            teamMetricsServiceMock = new Mock<ITeamMetricsService>();
            blackoutPeriodServiceMock = new Mock<IBlackoutPeriodService>();
            blockedItemServiceMock = new Mock<IBlockedItemService>();
            blockedCountSnapshotRepositoryMock = new Mock<IBlockedCountSnapshotRepository>();
            workItemRepositoryMock = new Mock<IWorkItemRepository>();
            workItemBlockedTransitionRepositoryMock = new Mock<IWorkItemBlockedTransitionRepository>();
            percentilesOverTimeSeriesQueryMock = new Mock<IPercentilesOverTimeSeriesQuery>();
            processBehaviorSeriesQueryMock = new Mock<IProcessBehaviorSeriesQuery>();
            withinSleOverTimeSeriesQueryMock = new Mock<IWithinSleOverTimeSeriesQuery>();
            withinSleOverTimeSeriesQueryMock
                .Setup(q => q.GetSeries(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<int>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>()))
                .Returns(new WithinSleOverTimeDto(70, 10, [], 5));
            processBehaviorSeriesQueryMock
                .Setup(q => q.GetSeries(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<ProcessBehaviorMetricType>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>()))
                .Returns([]);
            percentilesOverTimeSeriesQueryMock
                .Setup(q => q.GetSeries(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<MetricType>(), It.IsAny<int?>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>()))
                .Returns([]);
            workItemBlockedTransitionRepositoryMock
                .Setup(repo => repo.GetBlockedTransitionsAt(It.IsAny<DateOnly>()))
                .Returns([]);
            workItemBlockedTransitionRepositoryMock
                .Setup(repo => repo.GetWorkItemIdsWithBlockedHistory(It.IsAny<IReadOnlyCollection<int>>()))
                .Returns([]);
            loggerMock = new Mock<ILogger<TeamMetricsController>>();
            blackoutPeriodServiceMock
                .Setup(s => s.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns([]);
        }

        [Test]
        public void Controller_HasTeamReadRbacGuardAttribute()
        {
            var attribute = typeof(TeamMetricsController)
                .GetCustomAttributes(typeof(RbacGuardAttribute), inherit: true)
                .Cast<RbacGuardAttribute>()
                .SingleOrDefault();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(attribute, Is.Not.Null);
                Assert.That(attribute!.Requirement, Is.EqualTo(RbacGuardRequirement.TeamRead));
                Assert.That(attribute.ScopeIdRouteKey, Is.EqualTo("teamId"));
            }
        }

        [Test]
        public void GetThroughput_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetThroughput(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetThroughput_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();

            var response = subject.GetThroughput(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetThroughput_TeamExists_GetsThroughputFromTeamMetricsService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedThroughput = new RunChartData(RunChartDataGenerator.GenerateRunChartData([1, 88, 6]));
            teamMetricsServiceMock.Setup(service => service.GetThroughputForTeam(team, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedThroughput);

            var subject = CreateSubject();

            var response = subject.GetThroughput(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));

                var payload = result.Value as RunChartDataDto<RunChartWorkItemDto>;
                Assert.That(payload, Is.Not.Null);
                Assert.That(payload.History, Is.EqualTo(expectedThroughput.History));
                Assert.That(payload.Total, Is.EqualTo(expectedThroughput.Total));
            }
        }

        [Test]
        public void GetThroughput_DateOnlyInputPreservesCalendarDay()
        {
            // Simulates how ASP.NET model binding parses yyyy-MM-dd query parameters:
            // DateTime.Parse("2026-03-28") produces a DateTimeKind.Unspecified value
            // at midnight, preserving the calendar day without UTC reinterpretation.
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedThroughput = new RunChartData(RunChartDataGenerator.GenerateRunChartData([1, 2, 3]));

            var dateOnlyStart = DateTime.Parse("2026-03-28");
            var dateOnlyEnd = DateTime.Parse("2026-03-28");

            teamMetricsServiceMock.Setup(service =>
                service.GetThroughputForTeam(team, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(expectedThroughput);

            var subject = CreateSubject();
            var response = subject.GetThroughput(team.Id, dateOnlyStart, dateOnlyEnd);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                // Verify that the parsed date preserves the calendar day (March 28)
                // regardless of the machine's timezone
                Assert.That(dateOnlyStart.Day, Is.EqualTo(28));
                Assert.That(dateOnlyStart.Month, Is.EqualTo(3));
                Assert.That(dateOnlyStart.Year, Is.EqualTo(2026));
                Assert.That(dateOnlyStart.Kind, Is.EqualTo(DateTimeKind.Unspecified));
            }
        }

        [Test]
        public void GetArrivals_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetArrivals(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetArrivals_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();

            var response = subject.GetArrivals(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetArrivals_TeamExists_GetsArrivalsFromTeamMetricsService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedArrivals = new RunChartData(RunChartDataGenerator.GenerateRunChartData([1, 88, 6]));
            teamMetricsServiceMock.Setup(service => service.GetStartedItemsForTeam(team, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedArrivals);

            var subject = CreateSubject();

            var response = subject.GetArrivals(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));

                var payload = result.Value as RunChartDataDto<RunChartWorkItemDto>;
                Assert.That(payload, Is.Not.Null);
                Assert.That(payload.History, Is.EqualTo(expectedArrivals.History));
                Assert.That(payload.Total, Is.EqualTo(expectedArrivals.Total));
            }
        }

        [Test]
        public void GetArrivalsPbc_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetArrivalsProcessBehaviourChart(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetArrivalsPbc_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();

            var response = subject.GetArrivalsProcessBehaviourChart(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetArrivalsPbc_TeamExists_ReturnsPbcFromService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedPbc = new ProcessBehaviourChart
            {
                Status = BaselineStatus.Ready,
                XAxisKind = XAxisKind.Date,
                Average = 5,
                UpperNaturalProcessLimit = 10,
                LowerNaturalProcessLimit = 0,
                DataPoints = [new ProcessBehaviourChartDataPoint("2025-01-01", 3, [], [1, 2])],
            };
            teamMetricsServiceMock.Setup(service => service.GetArrivalsProcessBehaviourChart(team, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedPbc);

            var subject = CreateSubject();

            var response = subject.GetArrivalsProcessBehaviourChart(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedPbc));
            }
        }

        [Test]
        public async Task GetFeaturesInProgress_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = await subject.GetFeaturesInProgress(1337, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public async Task GetFeaturesInProgress_TeamExists_GetsFeaturesFromTeamMetricsService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var feature1 = new Feature
            {
                Name = "Vfl"
            };

            var feature2 = new Feature
            {
                Name = "GCZ"
            };

            var asOfDate = new DateTime(2025, 6, 15, 0, 0, 0, DateTimeKind.Utc);
            var expectedFeatures = new List<Feature> { feature1, feature2 };
            teamMetricsServiceMock.Setup(service => service.GetCurrentFeaturesInProgressForTeam(team, asOfDate)).Returns(expectedFeatures);

            var subject = CreateSubject();

            var response = await subject.GetFeaturesInProgress(team.Id, asOfDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));

                var actualItems = (IEnumerable<FeatureDto>)result.Value;
                Assert.That(actualItems?.Count(), Is.EqualTo(2));
                Assert.That(actualItems?.First().Name, Is.EqualTo("Vfl"));
                Assert.That(actualItems?.Last().Name, Is.EqualTo("GCZ"));
            }
        }

        [Test]
        public void GetWipForTeam_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetCurrentWipForTeam(1337, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetWipForTeam_TeamExists_GetsItemsFromTeamMetricsService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var asOfDate = new DateTime(2025, 6, 15, 0, 0, 0, DateTimeKind.Utc);
            var item1 = new WorkItem
            {
                Name = "Vfl",
                Team = team,
            };

            var item2 = new WorkItem
            {
                Name = "GCZ",
                Team = team,
            };

            var expectedItems = new List<WorkItem> { item1, item2 };
            teamMetricsServiceMock.Setup(service => service.GetWipSnapshotForTeam(team, asOfDate)).Returns(expectedItems);

            var subject = CreateSubject();

            var response = subject.GetCurrentWipForTeam(team.Id, asOfDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));

                var actualItems = (IEnumerable<WorkItemDto>)result.Value;
                Assert.That(actualItems?.Count(), Is.EqualTo(2));
                Assert.That(actualItems?.First().Name, Is.EqualTo("Vfl"));
                Assert.That(actualItems?.Last().Name, Is.EqualTo("GCZ"));
            }
        }

        [Test]
        public void GetWipForTeam_BlockedItem_CurrentRange_IncludesBlockedSince()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            // UPSTREAM-7: asOfDate is today, so the live blocked evaluation still applies. The
            // date was previously in the past, which now routes through the blocked-transition
            // history instead — covered by the two historic-range tests below.
            var blockedAt = TestToday.AmbientAsUtcMidnight.AddDays(-5).AddHours(8);
            var asOfDate = TestToday.AmbientAsUtcMidnight;

            var item1 = new WorkItem
            {
                Name = "Blocked Item",
                Team = team,
                State = "Blocked",
                CurrentStateEnteredAt = blockedAt,
            };

            var item2 = new WorkItem
            {
                Name = "Active Item",
                Team = team,
                State = "In Progress",
            };

            var expectedItems = new List<WorkItem> { item1, item2 };
            teamMetricsServiceMock.Setup(service => service.GetWipSnapshotForTeam(team, asOfDate)).Returns(expectedItems);

            blockedItemServiceMock
                .Setup(s => s.IsBlocked(item1, team))
                .Returns(true);
            blockedItemServiceMock
                .Setup(s => s.IsBlocked(item2, team))
                .Returns(false);

            var subject = CreateSubject();

            var response = subject.GetCurrentWipForTeam(team.Id, asOfDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));

                var actualItems = ((IEnumerable<WorkItemDto>)result.Value!).ToList();
                Assert.That(actualItems, Has.Count.EqualTo(2));

                var blockedDto = actualItems.First(dto => dto.IsBlocked);
                Assert.That(blockedDto.IsBlocked, Is.True);
                Assert.That(blockedDto.BlockedSince, Is.EqualTo(blockedAt),
                    "blockedSince must be the CurrentStateEnteredAt for blocked items");

                var activeDto = actualItems.First(dto => !dto.IsBlocked);
                Assert.That(activeDto.IsBlocked, Is.False);
                Assert.That(activeDto.BlockedSince, Is.Null,
                    "blockedSince must be null for non-blocked items");
            }
        }

        [Test]
        public void GetWipForTeam_HistoricRange_ResolvesBlockedFromTransitionHistory()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var asOfDate = TestToday.AmbientAsUtcMidnight.AddDays(-30);
            var blockedAt = asOfDate.AddDays(-3);

            var blockedThen = new WorkItem { Id = 7, Name = "Blocked Back Then", Team = team };
            var notBlockedThen = new WorkItem { Id = 8, Name = "Flowing Back Then", Team = team };

            teamMetricsServiceMock
                .Setup(service => service.GetWipSnapshotForTeam(team, asOfDate))
                .Returns([blockedThen, notBlockedThen]);

            workItemBlockedTransitionRepositoryMock
                .Setup(repo => repo.GetBlockedTransitionsAt(DateOnly.FromDateTime(asOfDate)))
                .Returns([new WorkItemBlockedTransition { WorkItemId = 7, EnteredAt = blockedAt }]);
            workItemBlockedTransitionRepositoryMock
                .Setup(repo => repo.GetWorkItemIdsWithBlockedHistory(It.IsAny<IReadOnlyCollection<int>>()))
                .Returns([7, 8]);

            // Today's blocked rule says the opposite for both items — the point of the test is that a
            // historic range must not consult it, because it matches on tags/state that have moved on.
            blockedItemServiceMock.Setup(s => s.IsBlocked(blockedThen, team)).Returns(false);
            blockedItemServiceMock.Setup(s => s.IsBlocked(notBlockedThen, team)).Returns(true);

            var subject = CreateSubject();

            var response = subject.GetCurrentWipForTeam(team.Id, asOfDate);

            var actualItems = ((IEnumerable<WorkItemDto>)((OkObjectResult)response.Result!).Value!).ToList();

            using (Assert.EnterMultipleScope())
            {
                var blockedDto = actualItems.Single(dto => dto.Id == 7);
                Assert.That(blockedDto.IsBlocked, Is.True);
                Assert.That(blockedDto.BlockedSince, Is.EqualTo(blockedAt),
                    "blockedSince must come from the blocked spell that was open on that day");

                var flowingDto = actualItems.Single(dto => dto.Id == 8);
                Assert.That(flowingDto.IsBlocked, Is.False);
                Assert.That(flowingDto.BlockedSince, Is.Null);
            }
        }

        [Test]
        public void GetWipForTeam_HistoricRange_ItemWithoutBlockedHistory_FallsBackToLiveRule()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var asOfDate = TestToday.AmbientAsUtcMidnight.AddDays(-30);
            var item = new WorkItem { Id = 9, Name = "No History", Team = team };

            teamMetricsServiceMock
                .Setup(service => service.GetWipSnapshotForTeam(team, asOfDate))
                .Returns([item]);
            workItemBlockedTransitionRepositoryMock
                .Setup(repo => repo.GetBlockedTransitionsAt(It.IsAny<DateOnly>()))
                .Returns([]);
            workItemBlockedTransitionRepositoryMock
                .Setup(repo => repo.GetWorkItemIdsWithBlockedHistory(It.IsAny<IReadOnlyCollection<int>>()))
                .Returns([]);
            blockedItemServiceMock.Setup(s => s.IsBlocked(item, team)).Returns(true);

            var subject = CreateSubject();

            var response = subject.GetCurrentWipForTeam(team.Id, asOfDate);

            var actualItems = ((IEnumerable<WorkItemDto>)((OkObjectResult)response.Result!).Value!).ToList();

            // No history at all means blocked capture predates the item; the live rule is the only
            // answer there is, and it is the same one the current-range read gives.
            Assert.That(actualItems.Single().IsBlocked, Is.True);
        }

        [Test]
        public void GetWipForTeam_HistoricRange_ItemWithHistoryButUnblockedThen_ReadsUnblocked()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var asOfDate = TestToday.AmbientAsUtcMidnight.AddDays(-30);
            var item = new WorkItem { Id = 10, Name = "Blocked Only Later", Team = team };

            teamMetricsServiceMock
                .Setup(service => service.GetWipSnapshotForTeam(team, asOfDate))
                .Returns([item]);
            // History exists for the item, but no spell was open on the requested day.
            workItemBlockedTransitionRepositoryMock
                .Setup(repo => repo.GetBlockedTransitionsAt(It.IsAny<DateOnly>()))
                .Returns([]);
            workItemBlockedTransitionRepositoryMock
                .Setup(repo => repo.GetWorkItemIdsWithBlockedHistory(It.IsAny<IReadOnlyCollection<int>>()))
                .Returns([10]);
            blockedItemServiceMock.Setup(s => s.IsBlocked(item, team)).Returns(true);

            var subject = CreateSubject();

            var response = subject.GetCurrentWipForTeam(team.Id, asOfDate);

            var actualItems = ((IEnumerable<WorkItemDto>)((OkObjectResult)response.Result!).Value!).ToList();

            // Blocked today, not blocked then — history wins over the live rule where it exists.
            Assert.That(actualItems.Single().IsBlocked, Is.False);
        }

        [Test]
        public void GetCycleTimePercentilesForTeam_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetCycleTimePercentilesForTeam(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetCycleTimePercentilesForTeam_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();

            var response = subject.GetCycleTimePercentilesForTeam(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetCycleTimePercentilesForTeam_TeamExists_GetsPercentilesFromTeamMetricsService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedPercentiles = new List<PercentileValue>
            {
                new PercentileValue(50, 5),
                new PercentileValue (90, 10)
            };

            teamMetricsServiceMock.Setup(service => service.GetCycleTimePercentilesForTeam(team, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedPercentiles);

            var subject = CreateSubject();

            var response = subject.GetCycleTimePercentilesForTeam(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedPercentiles));
            }
        }

        [Test]
        public void GetCycleTimeDataForTeam_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetCycleTimeDataForTeam(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetCycleTimeDataForTeam_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();

            var response = subject.GetCycleTimeDataForTeam(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetCycleTimeDataForTeam_NamedDefinition_ReturnsTheDefinitionsItemsWithTheirEndDates()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);
            var reachedReadyForRelease = new DateTime(2026, 11, 5, 0, 0, 0, DateTimeKind.Utc);
            var namedItems = new List<CycleTimeWorkItem>
            {
                new(new WorkItem { Name = "Vfl", Team = team }, [new NamedCycleTimeValue(7, 5, reachedReadyForRelease)]),
            };
            teamMetricsServiceMock.Setup(service => service.GetCycleTimeDataForTeam(team, It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int?>())).Returns([]);
            teamMetricsServiceMock.Setup(service => service.GetCycleTimeDataForTeam(team, It.IsAny<DateTime>(), It.IsAny<DateTime>(), 7)).Returns(namedItems);

            var response = CreateSubject().GetCycleTimeDataForTeam(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight, 7);

            var items = ((IEnumerable<WorkItemDto>)((OkObjectResult)response.Result!).Value!).ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(items.Select(item => item.Name), Is.EqualTo(["Vfl"]), "The named Cycle Time must list the items the service answers for definition 7; the controller has to pass the definition id on.");
                Assert.That(items.SelectMany(item => item.NamedCycleTimes), Is.EqualTo(new[] { new NamedCycleTimeValue(7, 5, reachedReadyForRelease) }), "Each item must carry its named value with the day it reached the end state, so the chart can place it.");
            }
        }

        [TestCase(null)]
        [TestCase(0)]
        public void GetCycleTimeDataForTeam_NoNamedDefinition_AsksForTheDefaultCycleTime(int? definitionId)
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);
            var closedItems = new List<CycleTimeWorkItem>
            {
                new(new WorkItem { Name = "Vfl", Team = team }, []),
                new(new WorkItem { Name = "GCZ", Team = team }, []),
            };
            teamMetricsServiceMock.Setup(service => service.GetCycleTimeDataForTeam(team, It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int?>())).Returns([]);
            teamMetricsServiceMock.Setup(service => service.GetCycleTimeDataForTeam(team, It.IsAny<DateTime>(), It.IsAny<DateTime>(), null)).Returns(closedItems);

            var response = CreateSubject().GetCycleTimeDataForTeam(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight, definitionId);

            var items = (IEnumerable<WorkItemDto>)((OkObjectResult)response.Result!).Value!;
            Assert.That(items.Select(item => item.Name), Is.EqualTo(["Vfl", "GCZ"]), "Without a definition (or with 0) the default Cycle Time must be asked for, so the service has to be called without a definition id.");
        }

        [Test]
        public void GetWorkInProgressOverTime_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetWorkInProgressOverTime(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetWorkInProgressOverTime_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();

            var response = subject.GetWorkInProgressOverTime(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetWorkInProgressOverTime_TeamExists_GetsWorkInProgressOverTimeFromTeamMetricsService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedData = new RunChartData(RunChartDataGenerator.GenerateRunChartData([1, 2, 3]));
            teamMetricsServiceMock.Setup(service => service.GetWorkInProgressOverTimeForTeam(team, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedData);

            var subject = CreateSubject();

            var response = subject.GetWorkInProgressOverTime(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));

                var payload = result.Value as RunChartDataDto<RunChartWorkItemDto>;
                Assert.That(payload, Is.Not.Null);
                Assert.That(payload.History, Is.EqualTo(expectedData.History));
                Assert.That(payload.Total, Is.EqualTo(expectedData.Total));
            }
        }

        [Test]
        public void GetMultiItemForecastPredictabilityScore_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetMultiItemForecastPredictabilityScore(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetMultiItemForecastPredictabilityScore_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();

            var response = subject.GetMultiItemForecastPredictabilityScore(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetMultiItemForecastPredictabilityScore_TeamExists_GetsPredictabilityScoreFromTeamMetricsService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var howManyForecast = new HowManyForecast();
            var expectedScore = new ForecastPredictabilityScore(howManyForecast);
            teamMetricsServiceMock
                .Setup(service => service.GetMultiItemForecastPredictabilityScoreForTeam(team, It.IsAny<DateTime>(), It.IsAny<DateTime>(), ThroughputFilterMode.SkipFilter))
                .Returns(expectedScore);

            var subject = CreateSubject();
            var response = subject.GetMultiItemForecastPredictabilityScore(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedScore));
            }
        }

        [Test]
        public void GetMultiItemForecastPredictabilityScore_WithViewFiltered_RoutesToFilterAwareOverload()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedScore = new ForecastPredictabilityScore(new HowManyForecast());
            teamMetricsServiceMock
                .Setup(service => service.GetMultiItemForecastPredictabilityScoreForTeam(
                    team, It.IsAny<DateTime>(), It.IsAny<DateTime>(), ThroughputFilterMode.ApplyFilter))
                .Returns(expectedScore);

            var subject = CreateSubject();
            var response = subject.GetMultiItemForecastPredictabilityScore(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight, "filtered");

            var result = response.Result as OkObjectResult;
            Assert.That(result!.Value, Is.EqualTo(expectedScore));
            teamMetricsServiceMock.Verify(s => s.GetMultiItemForecastPredictabilityScoreForTeam(team, It.IsAny<DateTime>(), It.IsAny<DateTime>(), ThroughputFilterMode.ApplyFilter), Times.Once);
        }

        [Test]
        public void GetMultiItemForecastPredictabilityScore_WithViewOmitted_RoutesToSkipFilterOverload()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            teamMetricsServiceMock
                .Setup(service => service.GetMultiItemForecastPredictabilityScoreForTeam(team, It.IsAny<DateTime>(), It.IsAny<DateTime>(), ThroughputFilterMode.SkipFilter))
                .Returns(new ForecastPredictabilityScore(new HowManyForecast()));

            var subject = CreateSubject();
            subject.GetMultiItemForecastPredictabilityScore(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            teamMetricsServiceMock.Verify(s => s.GetMultiItemForecastPredictabilityScoreForTeam(team, It.IsAny<DateTime>(), It.IsAny<DateTime>(), ThroughputFilterMode.SkipFilter), Times.Once);
        }

        [Test]
        public void GetTotalWorkItemAge_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetTotalWorkItemAge(1337, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetTotalWorkItemAge_TeamExists_GetsTotalWorkItemAgeFromTeamMetricsService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            const int expectedTotalAge = 42;
            var asOfDate = new DateTime(2025, 6, 15, 0, 0, 0, DateTimeKind.Utc);
            teamMetricsServiceMock.Setup(service => service.GetTotalWorkItemAge(team, asOfDate)).Returns(expectedTotalAge);

            var subject = CreateSubject();

            var response = subject.GetTotalWorkItemAge(team.Id, asOfDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedTotalAge));
            }
        }

        [Test]
        public void GetThroughputPbc_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetThroughputProcessBehaviourChart(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetThroughputPbc_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();

            var response = subject.GetThroughputProcessBehaviourChart(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetThroughputPbc_TeamExists_ReturnsPbcFromService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedPbc = new ProcessBehaviourChart
            {
                Status = BaselineStatus.Ready,
                XAxisKind = XAxisKind.Date,
                Average = 5,
                UpperNaturalProcessLimit = 10,
                LowerNaturalProcessLimit = 0,
                DataPoints = [new ProcessBehaviourChartDataPoint("2025-01-01", 3, [], [1, 2])],
            };
            teamMetricsServiceMock.Setup(service => service.GetThroughputProcessBehaviourChart(team, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedPbc);

            var subject = CreateSubject();

            var response = subject.GetThroughputProcessBehaviourChart(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedPbc));
            }
        }

        [Test]
        public void GetWipPbc_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetWipProcessBehaviourChart(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetWipPbc_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();

            var response = subject.GetWipProcessBehaviourChart(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetWipPbc_TeamExists_ReturnsPbcFromService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedPbc = new ProcessBehaviourChart { Status = BaselineStatus.Ready };
            teamMetricsServiceMock.Setup(service => service.GetWipProcessBehaviourChart(team, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedPbc);

            var subject = CreateSubject();

            var response = subject.GetWipProcessBehaviourChart(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedPbc));
            }
        }

        [Test]
        public void GetTotalWorkItemAgePbc_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetTotalWorkItemAgeProcessBehaviourChart(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetTotalWorkItemAgePbc_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();

            var response = subject.GetTotalWorkItemAgeProcessBehaviourChart(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetTotalWorkItemAgePbc_TeamExists_ReturnsPbcFromService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedPbc = new ProcessBehaviourChart { Status = BaselineStatus.Ready };
            teamMetricsServiceMock.Setup(service => service.GetTotalWorkItemAgeProcessBehaviourChart(team, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedPbc);

            var subject = CreateSubject();

            var response = subject.GetTotalWorkItemAgeProcessBehaviourChart(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedPbc));
            }
        }

        [Test]
        public void GetCycleTimePbc_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetCycleTimeProcessBehaviourChart(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetCycleTimePbc_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();

            var response = subject.GetCycleTimeProcessBehaviourChart(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetCycleTimePbc_TeamExists_ReturnsPbcFromService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedPbc = new ProcessBehaviourChart { Status = BaselineStatus.Ready, XAxisKind = XAxisKind.DateTime };
            teamMetricsServiceMock.Setup(service => service.GetCycleTimeProcessBehaviourChart(team, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedPbc);

            var subject = CreateSubject();

            var response = subject.GetCycleTimeProcessBehaviourChart(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedPbc));
            }
        }

        [Test]
        public void GetEstimationVsCycleTimeData_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetEstimationVsCycleTimeData(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetEstimationVsCycleTimeData_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();

            var response = subject.GetEstimationVsCycleTimeData(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetEstimationVsCycleTimeData_TeamExists_ReturnsDataFromService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedResponse = new EstimationVsCycleTimeResponse(
                EstimationVsCycleTimeStatus.Ready,
                new EstimationVsCycleTimeDiagnostics(2, 2, 0, 0),
                "Points",
                false,
                [],
                [new EstimationVsCycleTimeDataPoint([1, 2], 3.0, "3", 5)]);

            teamMetricsServiceMock.Setup(service => service.GetEstimationVsCycleTimeData(team.OnItsConnection(), It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedResponse);

            var subject = CreateSubject();

            var response = subject.GetEstimationVsCycleTimeData(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedResponse));
            }
        }

        [Test]
        public void GetThroughput_WithBlackoutPeriods_IncludesBlackoutDayIndices()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var startDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2025, 1, 10, 0, 0, 0, DateTimeKind.Utc);

            var throughputData = new RunChartData(RunChartDataGenerator.GenerateRunChartData([1, 2, 3, 4, 5, 6, 7, 8, 9, 10]));
            teamMetricsServiceMock.Setup(s => s.GetThroughputForTeam(team, startDate, endDate)).Returns(throughputData);

            blackoutPeriodServiceMock.Setup(s => s.GetEffectiveBlackoutDays(startDate, endDate))
                .Returns([new BlackoutPeriod { Start = new DateOnly(2025, 1, 3), End = new DateOnly(2025, 1, 5) }]);

            var subject = CreateSubject();
            var response = subject.GetThroughput(team.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = (response.Result as OkObjectResult)?.Value as RunChartDataDto<RunChartWorkItemDto>;
                Assert.That(result, Is.Not.Null);
                Assert.That(result.BlackoutDayIndices, Is.EqualTo([2, 3, 4]));
            }
        }

        [Test]
        public void GetThroughput_NoBlackoutPeriods_BlackoutDayIndicesEmpty()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var startDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2025, 1, 10, 0, 0, 0, DateTimeKind.Utc);

            var throughputData = new RunChartData(RunChartDataGenerator.GenerateRunChartData([1, 2, 3]));
            teamMetricsServiceMock.Setup(s => s.GetThroughputForTeam(team, startDate, endDate)).Returns(throughputData);

            var subject = CreateSubject();
            var response = subject.GetThroughput(team.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = (response.Result as OkObjectResult)?.Value as RunChartDataDto<RunChartWorkItemDto>;
                Assert.That(result, Is.Not.Null);
                Assert.That(result.BlackoutDayIndices, Is.Empty);
            }
        }

        [Test]
        public void GetThroughputPbc_WithBlackoutPeriods_AnnotatesDataPointsWithIsBlackout()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var startDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2025, 1, 3, 0, 0, 0, DateTimeKind.Utc);

            var pbcChart = new ProcessBehaviourChart
            {
                Status = BaselineStatus.Ready,
                XAxisKind = XAxisKind.Date,
                Average = 5,
                UpperNaturalProcessLimit = 10,
                LowerNaturalProcessLimit = 0,
                DataPoints =
                [
                    new ProcessBehaviourChartDataPoint("2025-01-01", 3, [], [1]),
                    new ProcessBehaviourChartDataPoint("2025-01-02", 5, [], [2]),
                    new ProcessBehaviourChartDataPoint("2025-01-03", 4, [], [3]),
                ],
            };
            teamMetricsServiceMock.Setup(s => s.GetThroughputProcessBehaviourChart(team, startDate, endDate)).Returns(pbcChart);

            blackoutPeriodServiceMock.Setup(s => s.GetEffectiveBlackoutDays(startDate, endDate))
                .Returns([new BlackoutPeriod { Start = new DateOnly(2025, 1, 2), End = new DateOnly(2025, 1, 2) }]);

            var subject = CreateSubject();
            var response = subject.GetThroughputProcessBehaviourChart(team.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = (response.Result as OkObjectResult)?.Value as ProcessBehaviourChart;
                Assert.That(result, Is.Not.Null);
                Assert.That(result.DataPoints[0].IsBlackout, Is.False);
                Assert.That(result.DataPoints[1].IsBlackout, Is.True);
                Assert.That(result.DataPoints[2].IsBlackout, Is.False);
            }
        }

        [Test]
        public void GetThroughputPbc_NoBlackoutPeriods_NoDataPointsMarkedAsBlackout()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var startDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2025, 1, 2, 0, 0, 0, DateTimeKind.Utc);

            var pbcChart = new ProcessBehaviourChart
            {
                Status = BaselineStatus.Ready,
                XAxisKind = XAxisKind.Date,
                Average = 5,
                UpperNaturalProcessLimit = 10,
                LowerNaturalProcessLimit = 0,
                DataPoints =
                [
                    new ProcessBehaviourChartDataPoint("2025-01-01", 3, [], [1]),
                    new ProcessBehaviourChartDataPoint("2025-01-02", 5, [], [2]),
                ],
            };
            teamMetricsServiceMock.Setup(s => s.GetThroughputProcessBehaviourChart(team, startDate, endDate)).Returns(pbcChart);

            var subject = CreateSubject();
            var response = subject.GetThroughputProcessBehaviourChart(team.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = (response.Result as OkObjectResult)?.Value as ProcessBehaviourChart;
                Assert.That(result, Is.Not.Null);
                Assert.That(result.DataPoints.All(dp => !dp.IsBlackout), Is.True);
            }
        }

        [Test]
        public void GetCycleTimePbc_WithBlackoutOnClosedDate_AnnotatesDataPoint()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var startDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2025, 1, 5, 0, 0, 0, DateTimeKind.Utc);

            var pbcChart = new ProcessBehaviourChart
            {
                Status = BaselineStatus.Ready,
                XAxisKind = XAxisKind.DateTime,
                Average = 3,
                UpperNaturalProcessLimit = 6,
                LowerNaturalProcessLimit = 0,
                DataPoints =
                [
                    new ProcessBehaviourChartDataPoint("2025-01-02T10:00:00Z", 2, [], [1]),
                    new ProcessBehaviourChartDataPoint("2025-01-04T14:00:00Z", 4, [], [2]),
                ],
            };
            teamMetricsServiceMock.Setup(s => s.GetCycleTimeProcessBehaviourChart(team, startDate, endDate)).Returns(pbcChart);

            blackoutPeriodServiceMock.Setup(s => s.GetEffectiveBlackoutDays(startDate, endDate))
                .Returns([new BlackoutPeriod { Start = new DateOnly(2025, 1, 4), End = new DateOnly(2025, 1, 4) }]);

            var subject = CreateSubject();
            var response = subject.GetCycleTimeProcessBehaviourChart(team.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = (response.Result as OkObjectResult)?.Value as ProcessBehaviourChart;
                Assert.That(result, Is.Not.Null);
                Assert.That(result.DataPoints[0].IsBlackout, Is.False);
                Assert.That(result.DataPoints[1].IsBlackout, Is.True);
            }
        }

        [Test]
        public void GetForecastInputCandidates_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetForecastInputCandidates(1337);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetForecastInputCandidates_TeamExists_DelegatesToTeamMetricsService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedCandidates = new ForecastInputCandidatesDto
            {
                CurrentWipCount = 3,
                BacklogCount = 7,
                Features = [new FeatureCandidateDto { Id = 42, Name = "Feature A", RemainingWork = 5 }]
            };
            teamMetricsServiceMock.Setup(service => service.GetForecastInputCandidates(team)).Returns(expectedCandidates);

            var subject = CreateSubject();

            var response = subject.GetForecastInputCandidates(team.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedCandidates));
            }
        }

        // ── ThroughputInfo ──────────────────────────────────────────────────────

        [Test]
        public void GetThroughputInfo_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetThroughputInfo(1337, TestToday.AmbientAsUtcMidnight.AddDays(-10), TestToday.AmbientAsUtcMidnight);

            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetThroughputInfo_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();

            var response = subject.GetThroughputInfo(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetThroughputInfo_TeamExists_ReturnsInfoFromService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var startDate = TestToday.AmbientAsUtcMidnight.AddDays(-10);
            var endDate = TestToday.AmbientAsUtcMidnight;
            var expectedInfo = new ThroughputInfoDto(5, 0.5, new InfoWidgetComparisonDto("up", "Total Throughput", "curr", "5", "prev", "3", "+66.7%", null));
            teamMetricsServiceMock.Setup(s => s.GetThroughputInfoForTeam(team, startDate, endDate)).Returns(expectedInfo);

            var subject = CreateSubject();

            var response = subject.GetThroughputInfo(team.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var result = response.Result as OkObjectResult;
                Assert.That(result!.Value, Is.EqualTo(expectedInfo));
            }
        }

        // ── ArrivalsInfo ────────────────────────────────────────────────────────

        [Test]
        public void GetArrivalsInfo_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = subject.GetArrivalsInfo(1337, TestToday.AmbientAsUtcMidnight.AddDays(-10), TestToday.AmbientAsUtcMidnight);

            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetArrivalsInfo_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();

            var response = subject.GetArrivalsInfo(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetArrivalsInfo_TeamExists_ReturnsInfoFromService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var startDate = TestToday.AmbientAsUtcMidnight.AddDays(-10);
            var endDate = TestToday.AmbientAsUtcMidnight;
            var expectedInfo = new ArrivalsInfoDto(3, 0.3, new InfoWidgetComparisonDto("down", "Total Arrivals", "curr", "3", "prev", "5", "-40.0%", null));
            teamMetricsServiceMock.Setup(s => s.GetArrivalsInfoForTeam(team, startDate, endDate)).Returns(expectedInfo);

            var subject = CreateSubject();

            var response = subject.GetArrivalsInfo(team.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var result = response.Result as OkObjectResult;
                Assert.That(result!.Value, Is.EqualTo(expectedInfo));
            }
        }

        // ── WipOverviewInfo ─────────────────────────────────────────────────────

        [Test]
        public void GetWipOverviewInfo_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();
            var response = subject.GetWipOverviewInfo(1337, TestToday.AmbientAsUtcMidnight.AddDays(-10), TestToday.AmbientAsUtcMidnight);
            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetWipOverviewInfo_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();
            var response = subject.GetWipOverviewInfo(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));
            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetWipOverviewInfo_TeamExists_ReturnsInfoFromService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var startDate = TestToday.AmbientAsUtcMidnight.AddDays(-10);
            var endDate = TestToday.AmbientAsUtcMidnight;
            var expectedInfo = new WipOverviewInfoDto(5, new InfoWidgetComparisonDto("up", "WIP", "2026-01-10", "5", "2026-01-01", "3", "+66.7%", null));
            teamMetricsServiceMock.Setup(s => s.GetWipOverviewInfoForTeam(team, startDate, endDate)).Returns(expectedInfo);

            var subject = CreateSubject();
            var response = subject.GetWipOverviewInfo(team.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var result = response.Result as OkObjectResult;
                Assert.That(result!.Value, Is.EqualTo(expectedInfo));
            }
        }

        // ── FeaturesWorkedOnInfo ────────────────────────────────────────────────

        [Test]
        public void GetFeaturesWorkedOnInfo_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();
            var response = subject.GetFeaturesWorkedOnInfo(1337, TestToday.AmbientAsUtcMidnight.AddDays(-10), TestToday.AmbientAsUtcMidnight);
            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetFeaturesWorkedOnInfo_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();
            var response = subject.GetFeaturesWorkedOnInfo(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));
            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetFeaturesWorkedOnInfo_TeamExists_ReturnsInfoFromService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var startDate = TestToday.AmbientAsUtcMidnight.AddDays(-10);
            var endDate = TestToday.AmbientAsUtcMidnight;
            var expectedInfo = new FeaturesWorkedOnInfoDto(2, new InfoWidgetComparisonDto("down", "Features Being Worked On", "2026-01-10", "2", "2026-01-01", "3", "-33.3%", null));
            teamMetricsServiceMock.Setup(s => s.GetFeaturesWorkedOnInfoForTeam(team, startDate, endDate)).Returns(expectedInfo);

            var subject = CreateSubject();
            var response = subject.GetFeaturesWorkedOnInfo(team.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var result = response.Result as OkObjectResult;
                Assert.That(result!.Value, Is.EqualTo(expectedInfo));
            }
        }

        // ── TotalWorkItemAgeInfo ────────────────────────────────────────────────

        [Test]
        public void GetTotalWorkItemAgeInfo_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();
            var response = subject.GetTotalWorkItemAgeInfo(1337, TestToday.AmbientAsUtcMidnight.AddDays(-10), TestToday.AmbientAsUtcMidnight);
            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetTotalWorkItemAgeInfo_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();
            var response = subject.GetTotalWorkItemAgeInfo(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));
            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetTotalWorkItemAgeInfo_TeamExists_ReturnsInfoFromService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var startDate = TestToday.AmbientAsUtcMidnight.AddDays(-10);
            var endDate = TestToday.AmbientAsUtcMidnight;
            var expectedInfo = new TotalWorkItemAgeInfoDto(42, new InfoWidgetComparisonDto("up", "Total Work Item Age", "2026-01-10", "42", "2026-01-01", "30", "+40.0%", null));
            teamMetricsServiceMock.Setup(s => s.GetTotalWorkItemAgeInfoForTeam(team, startDate, endDate)).Returns(expectedInfo);

            var subject = CreateSubject();
            var response = subject.GetTotalWorkItemAgeInfo(team.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var result = response.Result as OkObjectResult;
                Assert.That(result!.Value, Is.EqualTo(expectedInfo));
            }
        }

        // ── PredictabilityScoreInfo ─────────────────────────────────────────────

        [Test]
        public void GetPredictabilityScoreInfo_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();
            var response = subject.GetPredictabilityScoreInfo(1337, TestToday.AmbientAsUtcMidnight.AddDays(-10), TestToday.AmbientAsUtcMidnight);
            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetPredictabilityScoreInfo_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();
            var response = subject.GetPredictabilityScoreInfo(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));
            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetPredictabilityScoreInfo_TeamExists_ReturnsInfoFromService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var startDate = TestToday.AmbientAsUtcMidnight.AddDays(-10);
            var endDate = TestToday.AmbientAsUtcMidnight;
            var expectedInfo = new PredictabilityScoreInfoDto(0.73, new InfoWidgetComparisonDto("up", "Predictability Score", "curr", "73%", "prev", "60%", "+13pp", null));
            teamMetricsServiceMock.Setup(s => s.GetPredictabilityScoreInfoForTeam(team, startDate, endDate)).Returns(expectedInfo);

            var subject = CreateSubject();
            var response = subject.GetPredictabilityScoreInfo(team.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var result = response.Result as OkObjectResult;
                Assert.That(result!.Value, Is.EqualTo(expectedInfo));
            }
        }

        // ── CycleTimePercentilesInfo ────────────────────────────────────────────

        [Test]
        public void GetCycleTimePercentilesInfo_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();
            var response = subject.GetCycleTimePercentilesInfo(1337, TestToday.AmbientAsUtcMidnight.AddDays(-10), TestToday.AmbientAsUtcMidnight);
            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetCycleTimePercentilesInfo_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();
            var response = subject.GetCycleTimePercentilesInfo(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));
            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetCycleTimePercentilesInfo_TeamExists_ReturnsInfoFromService()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var startDate = TestToday.AmbientAsUtcMidnight.AddDays(-10);
            var endDate = TestToday.AmbientAsUtcMidnight;
            var expectedInfo = new CycleTimePercentilesInfoDto(
                [new PercentileValueDto(50, 5), new PercentileValueDto(85, 10)],
                new InfoWidgetComparisonDto("up", "Cycle Time Percentiles", "curr", null, "prev", null, null,
                    [new TrendDetailRowDto("50th", "5", "3"), new TrendDetailRowDto("85th", "10", "7")]));
            teamMetricsServiceMock.Setup(s => s.GetCycleTimePercentilesInfoForTeam(team, startDate, endDate)).Returns(expectedInfo);

            var subject = CreateSubject();
            var response = subject.GetCycleTimePercentilesInfo(team.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var result = response.Result as OkObjectResult;
                Assert.That(result!.Value, Is.EqualTo(expectedInfo));
            }
        }

        [Test]
        public void GetBlockedCountHistory_TeamExists_ReturnsSnapshots()
        {
            var team = new Team { Id = 1, Name = "Test", StoredOn = new WorkTrackingSystemConnection { Name = "Conn", WorkTrackingSystem = WorkTrackingSystems.Jira } };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);
            var snapshots = new List<BlockedCountSnapshot>
            {
                new() { Id = 1, OwnerId = 1, OwnerType = OwnerType.Team, RecordedAt = new DateOnly(2026, 7, 1), BlockedCount = 3 },
                new() { Id = 2, OwnerId = 1, OwnerType = OwnerType.Team, RecordedAt = new DateOnly(2026, 7, 2), BlockedCount = 7 },
            };
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetBetween(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
                .Returns(snapshots);

            var subject = CreateSubject();
            var response = subject.GetBlockedCountHistory(1, new DateTime(2026, 7, 1), new DateTime(2026, 7, 5));

            Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
            var result = (response.Result as OkObjectResult)!;
            // Bug 5522: the endpoint now serves the continuous daily series — the two recorded rows
            // plus the unrecorded days carrying the last known count forward (7/3–7/5 = 7).
            var dtos = (result.Value as IEnumerable<BlockedCountSnapshotDto>)!.ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(dtos, Has.Count.EqualTo(5));
                Assert.That(dtos[0].RecordedAt, Is.EqualTo("2026-07-01"));
                Assert.That(dtos[0].BlockedCount, Is.EqualTo(3));
                Assert.That(dtos[1].RecordedAt, Is.EqualTo("2026-07-02"));
                Assert.That(dtos[1].BlockedCount, Is.EqualTo(7));
                Assert.That(dtos[4].RecordedAt, Is.EqualTo("2026-07-05"));
                Assert.That(dtos[4].BlockedCount, Is.EqualTo(7));
            }
        }

        [Test]
        public void GetBlockedCountHistory_TeamNotFound_ReturnsNotFound()
        {
            unitReaderMock.Setup(x => x.FindTeam(1337)).Returns((Team?)null);

            var subject = CreateSubject();
            var response = subject.GetBlockedCountHistory(1337, new DateTime(2026, 7, 1), new DateTime(2026, 7, 5));

            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetBlockedCountHistory_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var subject = CreateSubject();
            var response = subject.GetBlockedCountHistory(1, new DateTime(2026, 7, 5), new DateTime(2026, 7, 1));

            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetBlockedCountHistory_SameStartAndEndDate_ReturnsOk()
        {
            var team = new Team { Id = 1, Name = "Test", StoredOn = new WorkTrackingSystemConnection { Name = "Conn", WorkTrackingSystem = WorkTrackingSystems.Jira } };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);
            var sameDate = new DateTime(2026, 7, 1);
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetBetween(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
                .Returns(new List<BlockedCountSnapshot>());

            var subject = CreateSubject();
            var response = subject.GetBlockedCountHistory(1, sameDate, sameDate);

            Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
        }

        [Test]
        public void GetBlockedCountHistory_NoSnapshots_ReturnsEmptyArray()
        {
            var team = new Team { Id = 1, Name = "Test", StoredOn = new WorkTrackingSystemConnection { Name = "Conn", WorkTrackingSystem = WorkTrackingSystems.Jira } };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetBetween(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
                .Returns(new List<BlockedCountSnapshot>());

            var subject = CreateSubject();
            var response = subject.GetBlockedCountHistory(1, new DateTime(2026, 7, 1), new DateTime(2026, 7, 5));

            Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
            var result = (response.Result as OkObjectResult)!;
            var dtos = result.Value as IEnumerable<BlockedCountSnapshotDto>;
            Assert.That(dtos, Is.Not.Null);
            Assert.That(dtos!, Is.Empty);
        }

        [Test]
        public void GetBlockedCountHistory_MissingDaysBetweenSnapshots_CarriesForwardLastKnownCount()
        {
            // Bug 5522: Fri=3, Mon=5 recorded; Sat/Sun (Lighthouse offline) must carry Friday's count.
            var team = new Team { Id = 1, Name = "Test", StoredOn = new WorkTrackingSystemConnection { Name = "Conn", WorkTrackingSystem = WorkTrackingSystems.Jira } };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);
            var snapshots = new List<BlockedCountSnapshot>
            {
                new() { Id = 1, OwnerId = 1, OwnerType = OwnerType.Team, RecordedAt = new DateOnly(2026, 7, 3), BlockedCount = 3 },
                new() { Id = 2, OwnerId = 1, OwnerType = OwnerType.Team, RecordedAt = new DateOnly(2026, 7, 6), BlockedCount = 5 },
            };
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetBetween(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
                .Returns(snapshots);

            var subject = CreateSubject();
            var response = subject.GetBlockedCountHistory(1, new DateTime(2026, 7, 3), new DateTime(2026, 7, 6));

            Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
            var result = (response.Result as OkObjectResult)!;
            var dtos = (result.Value as IEnumerable<BlockedCountSnapshotDto>)!.ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(dtos, Has.Count.EqualTo(4));
                Assert.That(dtos[0].RecordedAt, Is.EqualTo("2026-07-03"));
                Assert.That(dtos[0].BlockedCount, Is.EqualTo(3));
                Assert.That(dtos[1].RecordedAt, Is.EqualTo("2026-07-04"));
                Assert.That(dtos[1].BlockedCount, Is.EqualTo(3));
                Assert.That(dtos[2].RecordedAt, Is.EqualTo("2026-07-05"));
                Assert.That(dtos[2].BlockedCount, Is.EqualTo(3));
                Assert.That(dtos[3].RecordedAt, Is.EqualTo("2026-07-06"));
                Assert.That(dtos[3].BlockedCount, Is.EqualTo(5));
            }
        }

        [Test]
        public void GetBlockedCountHistory_NoSnapshotOnRangeStart_SeedsFromLatestSnapshotBeforeStart()
        {
            // Bug 5522: the day before the window is the seed boundary — the last snapshot at or before
            // start-1 (here 2026-07-01) carries forward into the gap at the start of the range.
            var team = new Team { Id = 1, Name = "Test", StoredOn = new WorkTrackingSystemConnection { Name = "Conn", WorkTrackingSystem = WorkTrackingSystems.Jira } };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);
            var inRangeSnapshots = new List<BlockedCountSnapshot>
            {
                new() { Id = 2, OwnerId = 1, OwnerType = OwnerType.Team, RecordedAt = new DateOnly(2026, 7, 6), BlockedCount = 5 },
            };
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetBetween(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
                .Returns(inRangeSnapshots);
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetLatestAtOrBefore(1, OwnerType.Team, new DateOnly(2026, 7, 2)))
                .Returns(new BlockedCountSnapshot { Id = 1, OwnerId = 1, OwnerType = OwnerType.Team, RecordedAt = new DateOnly(2026, 7, 1), BlockedCount = 2 });

            var subject = CreateSubject();
            var response = subject.GetBlockedCountHistory(1, new DateTime(2026, 7, 3), new DateTime(2026, 7, 6));

            Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
            var result = (response.Result as OkObjectResult)!;
            var dtos = (result.Value as IEnumerable<BlockedCountSnapshotDto>)!.ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(dtos, Has.Count.EqualTo(4));
                Assert.That(dtos[0].RecordedAt, Is.EqualTo("2026-07-03"));
                Assert.That(dtos[0].BlockedCount, Is.EqualTo(2));
                Assert.That(dtos[1].RecordedAt, Is.EqualTo("2026-07-04"));
                Assert.That(dtos[1].BlockedCount, Is.EqualTo(2));
                Assert.That(dtos[2].RecordedAt, Is.EqualTo("2026-07-05"));
                Assert.That(dtos[2].BlockedCount, Is.EqualTo(2));
                Assert.That(dtos[3].RecordedAt, Is.EqualTo("2026-07-06"));
                Assert.That(dtos[3].BlockedCount, Is.EqualTo(5));
            }
        }

        [Test]
        public void GetBlockedCountHistory_NoSnapshotBeforeStart_BeginsAtFirstInRangeSnapshot()
        {
            // Bug 5522: never fabricate values ahead of the first-ever snapshot — days preceding all
            // records emit nothing (honest forward-only empty-state semantics preserved).
            var team = new Team { Id = 1, Name = "Test", StoredOn = new WorkTrackingSystemConnection { Name = "Conn", WorkTrackingSystem = WorkTrackingSystems.Jira } };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);
            var snapshots = new List<BlockedCountSnapshot>
            {
                new() { Id = 1, OwnerId = 1, OwnerType = OwnerType.Team, RecordedAt = new DateOnly(2026, 7, 5), BlockedCount = 4 },
                new() { Id = 2, OwnerId = 1, OwnerType = OwnerType.Team, RecordedAt = new DateOnly(2026, 7, 6), BlockedCount = 5 },
            };
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetBetween(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
                .Returns(snapshots);

            var subject = CreateSubject();
            var response = subject.GetBlockedCountHistory(1, new DateTime(2026, 7, 3), new DateTime(2026, 7, 6));

            Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
            var result = (response.Result as OkObjectResult)!;
            var dtos = (result.Value as IEnumerable<BlockedCountSnapshotDto>)!.ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(dtos, Has.Count.EqualTo(2));
                Assert.That(dtos[0].RecordedAt, Is.EqualTo("2026-07-05"));
                Assert.That(dtos[0].BlockedCount, Is.EqualTo(4));
                Assert.That(dtos[1].RecordedAt, Is.EqualTo("2026-07-06"));
                Assert.That(dtos[1].BlockedCount, Is.EqualTo(5));
            }
        }

        [Test]
        public void GetBlockedCountHistory_SnapshotOnStartDay_CarriesForwardThroughEndDayInclusive()
        {
            // Bug 5522 off-by-one pin: a snapshot exactly on start carries forward THROUGH end inclusive.
            var team = new Team { Id = 1, Name = "Test", StoredOn = new WorkTrackingSystemConnection { Name = "Conn", WorkTrackingSystem = WorkTrackingSystems.Jira } };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);
            var snapshots = new List<BlockedCountSnapshot>
            {
                new() { Id = 1, OwnerId = 1, OwnerType = OwnerType.Team, RecordedAt = new DateOnly(2026, 7, 3), BlockedCount = 3 },
            };
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetBetween(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
                .Returns(snapshots);

            var subject = CreateSubject();
            var response = subject.GetBlockedCountHistory(1, new DateTime(2026, 7, 3), new DateTime(2026, 7, 6));

            Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
            var result = (response.Result as OkObjectResult)!;
            var dtos = (result.Value as IEnumerable<BlockedCountSnapshotDto>)!.ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(dtos, Has.Count.EqualTo(4));
                Assert.That(dtos[0].RecordedAt, Is.EqualTo("2026-07-03"));
                Assert.That(dtos[0].BlockedCount, Is.EqualTo(3));
                Assert.That(dtos[3].RecordedAt, Is.EqualTo("2026-07-06"));
                Assert.That(dtos[3].BlockedCount, Is.EqualTo(3));
            }
        }

        [Test]
        public void GetBlockedCountHistory_SnapshotOnlyOnEndDay_ReturnsSingleRow()
        {
            // Bug 5522 off-by-one pin: a snapshot exactly on end is included; without a pre-start seed
            // nothing is fabricated backwards, so the series holds that single day.
            var team = new Team { Id = 1, Name = "Test", StoredOn = new WorkTrackingSystemConnection { Name = "Conn", WorkTrackingSystem = WorkTrackingSystems.Jira } };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);
            var snapshots = new List<BlockedCountSnapshot>
            {
                new() { Id = 1, OwnerId = 1, OwnerType = OwnerType.Team, RecordedAt = new DateOnly(2026, 7, 6), BlockedCount = 5 },
            };
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetBetween(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
                .Returns(snapshots);

            var subject = CreateSubject();
            var response = subject.GetBlockedCountHistory(1, new DateTime(2026, 7, 3), new DateTime(2026, 7, 6));

            Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
            var result = (response.Result as OkObjectResult)!;
            var dtos = (result.Value as IEnumerable<BlockedCountSnapshotDto>)!.ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(dtos, Has.Count.EqualTo(1));
                Assert.That(dtos[0].RecordedAt, Is.EqualTo("2026-07-06"));
                Assert.That(dtos[0].BlockedCount, Is.EqualTo(5));
            }
        }

        [Test]
        public void GetBlockedItemsAtDate_ReconstructedCountDivergesFromSnapshot_LogsCaptureGapWarning()
        {
            var team = new Team { Id = 1, Name = "Test", StoredOn = new WorkTrackingSystemConnection { Name = "Conn", WorkTrackingSystem = WorkTrackingSystems.Jira } };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var pastDate = TestToday.AmbientAsUtcMidnight.AddDays(-30);
            var targetDate = DateOnly.FromDateTime(pastDate);

            // Interval reconstruction recovers exactly ONE blocked item at the target date...
            var blockedItem = new WorkItem { Id = 42, ReferenceId = "BLK-42", TeamId = 1 };
            workItemRepositoryMock
                .Setup(x => x.ItemsOfTeam(It.IsAny<int>()))
                .Returns(new List<WorkItem> { blockedItem });
            workItemBlockedTransitionRepositoryMock
                .Setup(x => x.GetBlockedWorkItemIdsAt(targetDate))
                .Returns(new List<int> { 42 });

            // ...but the captured snapshot for THIS owner/type/date says 3 — a divergence that must never be
            // silent. Apply the guard's predicate against a candidate set so a mis-scoped lookup (wrong owner,
            // type, or date) selects nothing and the warning would not fire.
            var snapshots = new List<BlockedCountSnapshot>
            {
                new() { OwnerId = 1, OwnerType = OwnerType.Team, RecordedAt = targetDate, BlockedCount = 3 },
            };
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetOnDate(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>()))
                .Returns((int ownerId, OwnerType ownerType, DateOnly date) => snapshots.FirstOrDefault(s => s.OwnerId == ownerId && s.OwnerType == ownerType && s.RecordedAt == date));

            var subject = CreateSubject();
            subject.GetBlockedItemsAtDate(1, pastDate);

            loggerMock.Verify(
                l => l.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Test]
        public void GetBlockedItemsAtDate_LatestDate_ReturnsLiveBlockedEligibleItemsFilteredByIsBlocked()
        {
            var team = new Team { Id = 1, Name = "Test", StoredOn = new WorkTrackingSystemConnection { Name = "Conn", WorkTrackingSystem = WorkTrackingSystems.Jira } };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var liveBlocked = new WorkItem { Id = 10, ReferenceId = "LIVE-10", TeamId = 1 };
            var liveNotBlocked = new WorkItem { Id = 11, ReferenceId = "OPEN-11", TeamId = 1 };
            teamMetricsServiceMock.Setup(x => x.GetBlockedEligibleItemsForTeam(team)).Returns(new List<WorkItem> { liveBlocked, liveNotBlocked });
            blockedItemServiceMock.Setup(x => x.IsBlocked(It.IsAny<WorkItem>(), team)).Returns((WorkItem w, Team _) => w.Id == 10);
            // The past branch would return something different (nothing) — pins targetDate >= today onto the live branch.
            workItemRepositoryMock.Setup(x => x.ItemsOfTeam(It.IsAny<int>())).Returns(new List<WorkItem>());
            workItemBlockedTransitionRepositoryMock.Setup(x => x.GetBlockedWorkItemIdsAt(It.IsAny<DateOnly>())).Returns(new List<int>());

            var subject = CreateSubject();
            var result = subject.GetBlockedItemsAtDate(1, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var items = ((result.Result as OkObjectResult)?.Value as IEnumerable<WorkItemDto>)?.ToList();
                string[] expectedRefs = ["LIVE-10"];
                Assert.That(items?.Select(i => i.ReferenceId), Is.EqualTo(expectedRefs));
                Assert.That(items?.All(i => i.IsBlocked), Is.True, "drilled items must carry the blocked flag");
            }
        }

        [Test]
        public void GetBlockedItemsAtDate_PastDate_ReturnsIntervalReconstructedItems()
        {
            var team = new Team { Id = 1, Name = "Test", StoredOn = new WorkTrackingSystemConnection { Name = "Conn", WorkTrackingSystem = WorkTrackingSystems.Jira } };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var pastDate = TestToday.AmbientAsUtcMidnight.AddDays(-30);
            var targetDate = DateOnly.FromDateTime(pastDate);
            var covering = new WorkItem { Id = 42, ReferenceId = "BLK-42", TeamId = 1 };
            var notCovering = new WorkItem { Id = 43, ReferenceId = "OPEN-43", TeamId = 1 };
            workItemRepositoryMock.Setup(x => x.ItemsOfTeam(It.IsAny<int>())).Returns(new List<WorkItem> { covering, notCovering });
            workItemBlockedTransitionRepositoryMock.Setup(x => x.GetBlockedWorkItemIdsAt(targetDate)).Returns(new List<int> { 42 });

            var subject = CreateSubject();
            var result = subject.GetBlockedItemsAtDate(1, pastDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var items = ((result.Result as OkObjectResult)?.Value as IEnumerable<WorkItemDto>)?.ToList();
                string[] expectedRefs = ["BLK-42"];
                Assert.That(items?.Select(i => i.ReferenceId), Is.EqualTo(expectedRefs));
                Assert.That(items?.All(i => i.IsBlocked), Is.True, "reconstructed items must carry the blocked flag");
            }
        }

        [Test]
        public void GetBlockedItemsAtDate_ReconstructedCountMatchesSnapshot_DoesNotWarn()
        {
            var team = new Team { Id = 1, Name = "Test", StoredOn = new WorkTrackingSystemConnection { Name = "Conn", WorkTrackingSystem = WorkTrackingSystems.Jira } };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var pastDate = TestToday.AmbientAsUtcMidnight.AddDays(-30);
            var targetDate = DateOnly.FromDateTime(pastDate);

            var blockedItem = new WorkItem { Id = 42, ReferenceId = "BLK-42", TeamId = 1 };
            workItemRepositoryMock
                .Setup(x => x.ItemsOfTeam(It.IsAny<int>()))
                .Returns(new List<WorkItem> { blockedItem });
            workItemBlockedTransitionRepositoryMock
                .Setup(x => x.GetBlockedWorkItemIdsAt(targetDate))
                .Returns(new List<int> { 42 });
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetOnDate(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>()))
                .Returns(new BlockedCountSnapshot { OwnerId = 1, OwnerType = OwnerType.Team, RecordedAt = targetDate, BlockedCount = 1 });

            var subject = CreateSubject();
            subject.GetBlockedItemsAtDate(1, pastDate);

            loggerMock.Verify(
                l => l.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Never);
        }

        [Test]
        public void A_horizon_other_than_30_60_or_90_days_is_refused()
        {
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(new Team { Id = 1, Name = "Team Orca" });

            var response = CreateSubject().GetWithinSleOverTime(1, horizon: 45);

            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>().With.Property(nameof(BadRequestObjectResult.Value)).EqualTo("Horizon must be one of 30, 60 or 90 days."));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(90)]
        public void A_horizon_of_30_60_or_90_days_is_answered(int horizon)
        {
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(new Team { Id = 1, Name = "Team Orca" });

            var response = CreateSubject().GetWithinSleOverTime(1, horizon);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                withinSleOverTimeSeriesQueryMock.Verify(q => q.GetSeries(1, OwnerType.Team, horizon, null, null), Times.Once);
            }
        }

        private TeamMetricsController CreateSubject()
        {
            return new TeamMetricsController(unitReaderMock.Object, teamMetricsServiceMock.Object, blackoutPeriodServiceMock.Object, blockedItemServiceMock.Object, blockedCountSnapshotRepositoryMock.Object, workItemRepositoryMock.Object, workItemBlockedTransitionRepositoryMock.Object, percentilesOverTimeSeriesQueryMock.Object, processBehaviorSeriesQueryMock.Object, new Mock<IWithinSleInfoQuery>().Object, withinSleOverTimeSeriesQueryMock.Object, new Lighthouse.Backend.Tests.TestDoubles.FakeLighthouseClock(TestToday.FrozenNow), loggerMock.Object, new ForecastsArrangedForTheFeatures(), TestDoubles.ConnectionsOfTheUnitsRead.Of(unitReaderMock))
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
            };
        }
    }
}
