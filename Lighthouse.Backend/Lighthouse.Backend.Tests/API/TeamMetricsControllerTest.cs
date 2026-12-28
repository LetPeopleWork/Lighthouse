using Lighthouse.Backend.Modules.Forecasting.Application;
﻿using Lighthouse.Backend.Tests.TestDoubles;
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
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.API
{
    public class TeamMetricsControllerTest
    {
        private Mock<IUnitReader> unitReaderMock;
        private Mock<ILeafUnitItems> leafUnitItemsMock;
        private Mock<ISleRisk> sleRiskMock;
        private Mock<IWorkOnFeatures> workOnFeaturesMock;
        private Mock<IUnitSizeMetrics> sizeMetricsMock;
        private Mock<IUnitThroughput> unitThroughputMock;
        private Mock<IUnitMetrics> unitMetricsMock;
        private Mock<ILeafUnitThroughputMetrics> leafUnitThroughputMetricsMock;
        private Mock<IBlackoutPeriodService> blackoutPeriodServiceMock;
        private Mock<IBlockedItemService> blockedItemServiceMock;
        private Mock<IBlockedHistoryQuery> blockedHistoryMock;
        private Mock<IPercentilesOverTimeSeriesQuery> percentilesOverTimeSeriesQueryMock;
        private Mock<IProcessBehaviorSeriesQuery> processBehaviorSeriesQueryMock;
        private Mock<IWithinSleOverTimeSeriesQuery> withinSleOverTimeSeriesQueryMock;
        private Mock<ILogger<TeamMetricsController>> loggerMock;

        [SetUp]
        public void Setup()
        {
            unitReaderMock = new Mock<IUnitReader>();
            unitReaderMock.Setup(reader => reader.NamesOf(It.IsAny<IReadOnlyCollection<int>>())).Returns(UnitNames.None);
            leafUnitItemsMock = new Mock<ILeafUnitItems>();
            sleRiskMock = new Mock<ISleRisk>();
            workOnFeaturesMock = new Mock<IWorkOnFeatures>();
            sizeMetricsMock = new Mock<IUnitSizeMetrics>();
            unitThroughputMock = new Mock<IUnitThroughput>();
            unitMetricsMock = new Mock<IUnitMetrics>();
            leafUnitThroughputMetricsMock = new Mock<ILeafUnitThroughputMetrics>();
            blackoutPeriodServiceMock = new Mock<IBlackoutPeriodService>();
            blockedItemServiceMock = new Mock<IBlockedItemService>();
            blockedHistoryMock = new Mock<IBlockedHistoryQuery>();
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
            loggerMock = new Mock<ILogger<TeamMetricsController>>();
            blackoutPeriodServiceMock
                .Setup(s => s.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns([]);
        }

        [TestCase(typeof(TeamMetricsController))]
        [TestCase(typeof(TeamFeatureSizeMetricsController))]
        public void Controller_HasTeamReadRbacGuardAttribute(Type controller)
        {
            var attribute = controller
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
        public void GetThroughput_TeamExists_GetsThroughputFromTheLeafUnitsMetrics()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedThroughput = RunChartDataGenerator.GenerateThroughput([1, 88, 6]);
            unitThroughputMock.Setup(throughput => throughput.Of(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight)).Returns(expectedThroughput);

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
        public void GetThroughput_AskedForTheFilteredView_ShowsTheFilteredThroughputOfTheLeafUnit()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);
            unitThroughputMock.Setup(throughput => throughput.Of(team, TestToday.AmbientAsUtcMidnight.AddDays(-2), TestToday.AmbientAsUtcMidnight, ThroughputFilterMode.ApplyFilter))
                .Returns(RunChartDataGenerator.GenerateThroughput([2, 0, 5]));

            var response = CreateSubject().GetThroughput(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-2), TestToday.AmbientAsUtcMidnight, "filtered");

            var payload = (RunChartDataDto<RunChartWorkItemDto>)((OkObjectResult)response.Result!).Value!;
            Assert.That(payload.Total, Is.EqualTo(7));
        }

        [Test]
        public void GetThroughputPbc_AskedForTheFilteredView_ShowsTheFilteredChartOfTheLeafUnit()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);
            leafUnitThroughputMetricsMock.Setup(metrics => metrics.ProcessBehaviour(team, TestToday.AmbientAsUtcMidnight.AddDays(-2), TestToday.AmbientAsUtcMidnight, ThroughputFilterMode.ApplyFilter, (DateOnly?)null))
                .Returns(new ProcessBehaviourChart { Average = 7, DataPoints = [] });

            var response = CreateSubject().GetThroughputProcessBehaviourChart(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-2), TestToday.AmbientAsUtcMidnight, "filtered");

            var chart = (ProcessBehaviourChart)((OkObjectResult)response.Result!).Value!;
            Assert.That(chart.Average, Is.EqualTo(7));
        }

        [TestCase(nameof(TeamMetricsController.GetThroughput), "throughput")]
        [TestCase(nameof(TeamMetricsController.GetThroughputProcessBehaviourChart), "throughput/pbc")]
        public void TheThroughputRoutesTakeTheViewFromTheQueryUnderItsPublishedName(string action, string route)
        {
            var method = typeof(TeamMetricsController).GetMethod(action)!;
            var view = method.GetParameters().SingleOrDefault(parameter => parameter.Name == "view");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(method.GetCustomAttributes(typeof(HttpGetAttribute), false).Cast<HttpGetAttribute>().Single().Template, Is.EqualTo(route));
                Assert.That(view?.GetCustomAttributes(typeof(FromQueryAttribute), false).Cast<FromQueryAttribute>().Single().Name, Is.Null);
                Assert.That(view, Is.Not.Null);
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

            var expectedThroughput = RunChartDataGenerator.GenerateThroughput([1, 2, 3]);

            var dateOnlyStart = DateTime.Parse("2026-03-28");
            var dateOnlyEnd = DateTime.Parse("2026-03-29");

            unitThroughputMock.Setup(throughput =>
                throughput.Of(team, dateOnlyStart, dateOnlyEnd))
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
        public void GetArrivals_TeamExists_GetsArrivalsFromTheLeafUnitsMetrics()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedArrivals = new RunChartData(RunChartDataGenerator.GenerateRunChartData([1, 88, 6]));
            unitMetricsMock.Setup(service => service.StartedItems(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight)).Returns(expectedArrivals);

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
            unitMetricsMock.Setup(service => service.ArrivalsProcessBehaviour(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight)).Returns(expectedPbc);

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

        [TestCase(true, TestName = "The_size_of_a_Feature_in_progress_counts_only_the_Work_Items_of_the_Team_asked_about")]
        [TestCase(false, TestName = "The_size_of_a_Feature_on_the_size_chart_counts_only_the_Work_Items_of_the_Team_asked_about")]
        public async Task The_size_of_a_Feature_counts_only_the_Work_Items_of_the_Team_asked_about(bool inProgress)
        {
            var today = TestToday.Clock.TodayAsUtcMidnight;
            var team = new Team { Id = 1, Name = "Atlas", StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);
            var sharedWithAnotherTeam = new Feature { Id = 5, Name = "Checkout" };
            sharedWithAnotherTeam.FeatureWork.Add(new FeatureWork { TeamId = 1, TotalWorkItems = 3 });
            sharedWithAnotherTeam.FeatureWork.Add(new FeatureWork { TeamId = 2, TotalWorkItems = 4 });
            workOnFeaturesMock.Setup(service => service.InProgress(team, today)).Returns([sharedWithAnotherTeam]);
            sizeMetricsMock.Setup(service => service.ForSizeChart(team, today, today)).Returns([sharedWithAnotherTeam]);

            var response = inProgress
                ? await CreateSubject().GetFeaturesInProgress(1, today)
                : await CreateSizeChartSubject().GetAllFeaturesForSizeChart(1, today, today);

            var answer = (TeamFeaturesDto)((OkObjectResult)response.Result!).Value!;
            Assert.That(answer.Items.Select(item => item.Size), Is.EqualTo([3]));
        }

        [Test]
        public async Task The_size_answers_of_a_leaf_unit_refuse_a_period_that_ends_before_it_starts_and_a_unit_nobody_has()
        {
            var day = TestToday.Clock.TodayAsUtcMidnight;
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(new Team { Id = 1, Name = "Atlas", StoredOn = new WorkTrackingSystemConnection() });
            var subject = CreateSizeChartSubject();

            using (Assert.EnterMultipleScope())
            {
                Assert.That((await subject.GetAllFeaturesForSizeChart(1, day, day.AddDays(-1))).Result, Is.InstanceOf<BadRequestObjectResult>());
                Assert.That(subject.GetSizePercentiles(1, day, day.AddDays(-1)).Result, Is.InstanceOf<BadRequestObjectResult>());
                Assert.That(subject.GetFeatureSizePercentilesInfo(1, day, day.AddDays(-1)).Result, Is.InstanceOf<BadRequestObjectResult>());

                Assert.That((await subject.GetAllFeaturesForSizeChart(1337, day, day)).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(subject.GetSizePercentiles(1337, day, day).Result, Is.InstanceOf<NotFoundResult>());
                Assert.That(subject.GetFeatureSizePercentilesInfo(1337, day, day).Result, Is.InstanceOf<NotFoundResult>());

                Assert.That((await subject.GetAllFeaturesForSizeChart(1, day, day)).Result, Is.InstanceOf<OkObjectResult>(), "A single day is a valid range.");
                Assert.That(subject.GetSizePercentiles(1, day, day).Result, Is.InstanceOf<OkObjectResult>(), "A single day is a valid range.");
                Assert.That(subject.GetFeatureSizePercentilesInfo(1, day, day).Result, Is.InstanceOf<OkObjectResult>(), "A single day is a valid range.");
            }
        }

        [Test]
        public async Task GetFeaturesInProgress_TeamExists_GetsFeaturesFromTheLeafUnitsMetrics()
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
            workOnFeaturesMock.Setup(service => service.InProgress(team, asOfDate)).Returns(expectedFeatures);

            var subject = CreateSubject();

            var response = await subject.GetFeaturesInProgress(team.Id, asOfDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));

                var answer = (TeamFeaturesDto)result.Value;
                Assert.That(answer.Items.Select(item => item.Name), Is.EqualTo(["Vfl", "GCZ"]));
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
        public void GetWipForTeam_TeamExists_GetsItemsFromTheBlockedHistory()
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
            blockedHistoryMock.Setup(query => query.InProgressAsOf(team, asOfDate)).Returns([.. expectedItems.Select(item => new BlockedItemReading(item, false, null))]);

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
        public void GetCycleTimePercentilesForTeam_TeamExists_GetsPercentilesFromTheLeafUnitsMetrics()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedPercentiles = new List<PercentileValue>
            {
                new PercentileValue(50, 5),
                new PercentileValue (90, 10)
            };

            unitMetricsMock.Setup(service => service.CycleTimePercentiles(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight)).Returns(expectedPercentiles);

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
            leafUnitItemsMock.Setup(service => service.CycleTimeData(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight, It.IsAny<int?>())).Returns([]);
            leafUnitItemsMock.Setup(service => service.CycleTimeData(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight, 7)).Returns(namedItems);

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
            leafUnitItemsMock.Setup(service => service.CycleTimeData(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight, It.IsAny<int?>())).Returns([]);
            leafUnitItemsMock.Setup(service => service.CycleTimeData(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight, null)).Returns(closedItems);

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
        public void GetWorkInProgressOverTime_TeamExists_GetsWorkInProgressOverTimeFromTheLeafUnitsMetrics()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var expectedData = new RunChartData(RunChartDataGenerator.GenerateRunChartData([1, 2, 3]));
            unitMetricsMock.Setup(service => service.WorkInProgressOverTime(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight)).Returns(expectedData);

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
        public void GetMultiItemForecastPredictabilityScore_TeamExists_GetsPredictabilityScoreFromTheLeafUnitThroughputMetrics()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var howManyForecast = new HowManyForecast();
            var expectedScore = new ForecastPredictabilityScore(howManyForecast);
            leafUnitThroughputMetricsMock
                .Setup(metrics => metrics.PredictabilityScore(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight, ThroughputFilterMode.SkipFilter))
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
        public void GetTotalWorkItemAge_TeamExists_GetsTotalWorkItemAgeFromTheLeafUnitsMetrics()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            const int expectedTotalAge = 42;
            var asOfDate = new DateTime(2025, 6, 15, 0, 0, 0, DateTimeKind.Utc);
            unitMetricsMock.Setup(service => service.TotalWorkItemAge(team, asOfDate)).Returns(expectedTotalAge);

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
            unitMetricsMock.Setup(metrics => metrics.ThroughputProcessBehaviour(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight)).Returns(expectedPbc);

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
            unitMetricsMock.Setup(service => service.WipProcessBehaviour(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight)).Returns(expectedPbc);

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
            unitMetricsMock.Setup(service => service.TotalWorkItemAgeProcessBehaviour(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight)).Returns(expectedPbc);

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
            unitMetricsMock.Setup(service => service.CycleTimeProcessBehaviour(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight)).Returns(expectedPbc);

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

            unitMetricsMock.Setup(service => service.EstimationVsCycleTime(team.OnItsConnection(), TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight)).Returns(expectedResponse);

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
        public void GetMultiItemForecastPredictabilityScore_WithViewFiltered_AnswersTheFilteredScore()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);
            var filtered = new ForecastPredictabilityScore(new HowManyForecast());
            var unfiltered = new ForecastPredictabilityScore(new HowManyForecast());
            leafUnitThroughputMetricsMock.Setup(metrics => metrics.PredictabilityScore(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight, ThroughputFilterMode.ApplyFilter)).Returns(filtered);
            leafUnitThroughputMetricsMock.Setup(metrics => metrics.PredictabilityScore(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight, ThroughputFilterMode.SkipFilter)).Returns(unfiltered);

            var response = CreateSubject().GetMultiItemForecastPredictabilityScore(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight, "filtered");

            Assert.That((response.Result as OkObjectResult)?.Value, Is.SameAs(filtered));
        }

        [Test]
        public void GetMultiItemForecastPredictabilityScore_WithViewOmitted_AnswersTheScoreWithoutTheFilter()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);
            var filtered = new ForecastPredictabilityScore(new HowManyForecast());
            var unfiltered = new ForecastPredictabilityScore(new HowManyForecast());
            leafUnitThroughputMetricsMock.Setup(metrics => metrics.PredictabilityScore(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight, ThroughputFilterMode.ApplyFilter)).Returns(filtered);
            leafUnitThroughputMetricsMock.Setup(metrics => metrics.PredictabilityScore(team, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight, ThroughputFilterMode.SkipFilter)).Returns(unfiltered);

            var response = CreateSubject().GetMultiItemForecastPredictabilityScore(team.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            Assert.That((response.Result as OkObjectResult)?.Value, Is.SameAs(unfiltered));
        }

        [Test]
        public void GetThroughput_WithBlackoutPeriods_IncludesBlackoutDayIndices()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);

            var startDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2025, 1, 10, 0, 0, 0, DateTimeKind.Utc);

            var throughputData = RunChartDataGenerator.GenerateThroughput([1, 2, 3, 4, 5, 6, 7, 8, 9, 10]);
            unitThroughputMock.Setup(throughput => throughput.Of(team, startDate, endDate)).Returns(throughputData);

            blackoutPeriodServiceMock.Setup(s => s.GetEffectiveBlackoutDays(startDate, endDate))
                .Returns([new BlackoutPeriod(new DateOnly(2025, 1, 3), new DateOnly(2025, 1, 5), string.Empty)]);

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
            unitMetricsMock.Setup(metrics => metrics.ThroughputProcessBehaviour(team, startDate, endDate)).Returns(pbcChart);

            blackoutPeriodServiceMock.Setup(s => s.GetEffectiveBlackoutDays(startDate, endDate))
                .Returns([new BlackoutPeriod(new DateOnly(2025, 1, 2), new DateOnly(2025, 1, 2), string.Empty)]);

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
        public async Task GetForecastInputCandidates_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var response = await subject.GetForecastInputCandidates(1337);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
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
            unitMetricsMock.Setup(s => s.ThroughputComparison(team, startDate, endDate)).Returns(expectedInfo);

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
            unitMetricsMock.Setup(s => s.ArrivalsComparison(team, startDate, endDate)).Returns(expectedInfo);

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
            unitMetricsMock.Setup(s => s.WipComparison(team, startDate, endDate)).Returns(expectedInfo);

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
            workOnFeaturesMock.Setup(s => s.Comparison(team, startDate, endDate)).Returns(expectedInfo);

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
            unitMetricsMock.Setup(s => s.TotalWorkItemAgeComparison(team, startDate, endDate)).Returns(expectedInfo);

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
            unitMetricsMock.Setup(s => s.PredictabilityScoreComparison(team, startDate, endDate)).Returns(expectedInfo);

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
            unitMetricsMock.Setup(s => s.CycleTimePercentilesComparison(team, startDate, endDate)).Returns(expectedInfo);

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
        public void GetWipForTeam_ShowsEachItemWithTheBlockedFlagAndDateTheHistoryGave()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);
            var asOfDate = new DateTime(2025, 6, 15, 0, 0, 0, DateTimeKind.Utc);
            var blockedSince = new DateTime(2025, 6, 10, 9, 0, 0, DateTimeKind.Utc);
            var blocked = new WorkItem { Id = 11, Name = "Blocked", Team = team };
            var free = new WorkItem { Id = 12, Name = "Free", Team = team };
            blockedHistoryMock.Setup(query => query.InProgressAsOf(team, asOfDate)).Returns([new BlockedItemReading(blocked, true, blockedSince), new BlockedItemReading(free, false, null)]);

            var response = CreateSubject().GetCurrentWipForTeam(team.Id, asOfDate);

            var items = ((IEnumerable<WorkItemDto>)((OkObjectResult)response.Result!).Value!).ToList();
            var expectedBlockedSince = new DateTime?[] { blockedSince, null };

            var expectedBlockedFlags = new[] { true, false };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(items.Select(item => item.IsBlocked), Is.EqualTo(expectedBlockedFlags));
                Assert.That(items.Select(item => item.BlockedSince), Is.EqualTo(expectedBlockedSince));
            }
        }

        [Test]
        public void GetBlockedItemsAtDate_AsksTheHistoryAboutTheTeamAndTheRequestedDay()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(team);
            var blockedSince = new DateTime(2026, 7, 2, 9, 0, 0, DateTimeKind.Utc);
            const int estimationField = 42;
            team.OwningEstimation(new EstimationBundle(estimationField, "Points", false, []));
            var item = new WorkItem { Id = 21, Name = "Blocked", ReferenceId = "W-21", Team = team };
            item.AdditionalFieldValues[estimationField] = "5";
            blockedHistoryMock.Setup(query => query.BlockedItemsAt(team, new DateOnly(2026, 7, 3))).Returns([new BlockedItemReading(item, true, blockedSince)]);

            var response = CreateSubject().GetBlockedItemsAtDate(1, new DateTime(2026, 7, 3, 15, 30, 0));

            var items = ((IEnumerable<WorkItemDto>)((OkObjectResult)response.Result!).Value!).ToList();
            var expectedReferences = new[] { "W-21" };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(items.Select(dto => dto.ReferenceId), Is.EqualTo(expectedReferences));
                Assert.That(items.Single().IsBlocked, Is.True);
                Assert.That(items.Single().BlockedSince, Is.EqualTo(blockedSince));
                Assert.That(items.Single().Estimate, Is.EqualTo(new WorkItemEstimateDto(5, "5", "Points")));
                Assert.That(items.Single().IsStale, Is.Null, "The blocked list does not judge staleness: a 'false' would tell a client the item is not stale.");
            }
        }

        [Test]
        public void GetBlockedCountHistory_AsksTheHistoryAboutTheTeamAndTheRequestedDays()
        {
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(new Team { Id = 1 });
            blockedHistoryMock
                .Setup(query => query.CountHistory(UnitId.ForTeam(1), new DateOnly(2026, 7, 1), new DateOnly(2026, 7, 2)))
                .Returns([new BlockedCountPoint(new DateOnly(2026, 7, 1), 5), new BlockedCountPoint(new DateOnly(2026, 7, 2), 8)]);

            var response = CreateSubject().GetBlockedCountHistory(1, new DateTime(2026, 7, 1, 13, 0, 0), new DateTime(2026, 7, 2, 7, 0, 0));

            var dtos = ((IEnumerable<BlockedCountSnapshotDto>)((OkObjectResult)response.Result!).Value!).ToList();
            var expectedDays = new[] { "2026-07-01", "2026-07-02" };

            var expectedCounts = new[] { 5, 8 };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dtos.Select(dto => dto.RecordedAt), Is.EqualTo(expectedDays));
                Assert.That(dtos.Select(dto => dto.BlockedCount), Is.EqualTo(expectedCounts));
            }
        }

        [Test]
        public void A_horizon_other_than_30_60_or_90_days_is_refused()
        {
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(new Team { Id = 1, Name = "Team Orca" });

            var response = CreateSubject().GetWithinSleOverTime(1, horizon: 45);

            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>().With.Property(nameof(BadRequestObjectResult.Value)).EqualTo("Horizon must be one of 30, 60 or 90 days."));
        }

        [Test]
        public void A_horizon_of_30_days_is_answered()
        {
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(new Team { Id = 1, Name = "Team Orca" });

            var response = CreateSubject().GetWithinSleOverTime(1, 30);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                withinSleOverTimeSeriesQueryMock.Verify(q => q.GetSeries(1, OwnerType.Team, 30, null, null), Times.Once);
            }
        }

        [Test]
        public void TheCycleTimeOutliers_AreAnsweredForTheLeafUnitAndTheDatesOfTheRequest()
        {
            var leafUnit = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(leafUnit);
            var day = TestToday.AmbientAsUtcMidnight;
            unitMetricsMock.Setup(metrics => metrics.CycleTimeOutliers(leafUnit, day.AddDays(-9), day.AddDays(-8), null)).Returns(new OutlierVerdict.Limited(new UpperNaturalProcessLimit(12), [7]));

            var answer = CreateSubject().GetCycleTimeOutliers(1, day.AddDays(-9), day.AddDays(-8));

            Assert.That(((answer.Result as OkObjectResult)?.Value as CycleTimeOutliersDto)?.Status, Is.EqualTo(CycleTimeOutlierStatus.Ready));
        }

        [Test]
        public void TheSizeRoutes_AnswerForTheLeafUnitAndTheDatesOfTheRequest()
        {
            var leafUnit = new Team { Id = 1 };
            unitReaderMock.Setup(repo => repo.FindTeam(1)).Returns(leafUnit);
            var start = TestToday.AmbientAsUtcMidnight.AddDays(-9);
            var end = TestToday.AmbientAsUtcMidnight.AddDays(-8);
            PercentileValue[] percentiles = [new(50, 3)];
            var comparison = new FeatureSizePercentilesInfoDto([], null!);
            sizeMetricsMock.Setup(sizes => sizes.Percentiles(leafUnit, start, end)).Returns(percentiles);
            sizeMetricsMock.Setup(sizes => sizes.PercentilesComparison(leafUnit, start, end)).Returns(comparison);
            var subject = CreateSizeChartSubject();

            var sizePercentiles = subject.GetSizePercentiles(1, start, end);
            var sizeComparison = subject.GetFeatureSizePercentilesInfo(1, start, end);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((sizePercentiles.Result as OkObjectResult)?.Value, Is.SameAs(percentiles));
                Assert.That((sizeComparison.Result as OkObjectResult)?.Value, Is.SameAs(comparison));
            }
        }

        private TeamFeatureSizeMetricsController CreateSizeChartSubject()
            => new(unitReaderMock.Object, sizeMetricsMock.Object, blackoutPeriodServiceMock.Object, TestToday.Clock, new ForecastsArrangedForTheFeatures(), new FeatureSizeReader(sizeMetricsMock.Object, blockedItemServiceMock.Object, TestDoubles.ItemSizesWithoutLevels.Read(), OpenToTheReader.EveryUnitOf(unitReaderMock.Object)))
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
            };

        [Test]
        public void GetWorkInProgressOverTime_Rows_SayWhichIsBlockedAndAgeTheOpenOnesOnTheLastDayOfTheRange()
        {
            var team = new Team { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(reader => reader.FindTeam(1)).Returns(team);
            var startDate = new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2025, 6, 15, 0, 0, 0, DateTimeKind.Utc);
            var open = new WorkItem { Id = 1, ReferenceId = "OPEN", StateCategory = StateCategories.Doing, StartedDate = new DateTime(2025, 6, 4, 12, 0, 0, DateTimeKind.Utc) };
            var closed = new WorkItem { Id = 2, ReferenceId = "CLOSED", StateCategory = StateCategories.Done, StartedDate = new DateTime(2025, 6, 3, 12, 0, 0, DateTimeKind.Utc), ClosedDate = new DateTime(2025, 6, 7, 12, 0, 0, DateTimeKind.Utc) };
            blockedItemServiceMock.Setup(service => service.IsBlocked(open, team)).Returns(true);
            unitMetricsMock.Setup(service => service.WorkInProgressOverTime(team, startDate, endDate))
                .Returns(new RunChartData(new Dictionary<int, List<WorkItemBase>> { [0] = [open, closed] }));

            var response = CreateSubject().GetWorkInProgressOverTime(team.Id, startDate, endDate);

            var rows = ((RunChartDataDto<RunChartWorkItemDto>)((OkObjectResult)response.Result!).Value!).WorkItemsPerUnitOfTime[0];

            Assert.That(
                rows.Select(row => (row.ReferenceId, row.IsBlocked, row.WorkItemAge, row.CycleTime)),
                Is.EqualTo(new[] { ("OPEN", true, 12, 0), ("CLOSED", false, 0, 5) }));
        }

        private TeamMetricsController CreateSubject()
        {
            return new TeamMetricsController(unitReaderMock.Object, unitMetricsMock.Object, sleRiskMock.Object, workOnFeaturesMock.Object, new ProcessBehaviourReader(unitMetricsMock.Object, new ThroughputViewQuery(unitThroughputMock.Object, unitMetricsMock.Object, leafUnitThroughputMetricsMock.Object), Mock.Of<IUnitSizeMetrics>(), new ChartBlackoutDays(blackoutPeriodServiceMock.Object), new ItemListReader(new FlowItemReader(blockedItemServiceMock.Object, new Lighthouse.Backend.Tests.TestDoubles.FakeLighthouseClock(TestToday.FrozenNow)), blockedHistoryMock.Object, leafUnitItemsMock.Object, Mock.Of<IUpperUnitItems>()), new FlowItemReader(blockedItemServiceMock.Object, new Lighthouse.Backend.Tests.TestDoubles.FakeLighthouseClock(TestToday.FrozenNow)), TestDoubles.ItemSizesWithoutLevels.Read()), new ThroughputViewQuery(unitThroughputMock.Object, unitMetricsMock.Object, leafUnitThroughputMetricsMock.Object), blockedItemServiceMock.Object, blockedHistoryMock.Object, new OverTimeHistory(percentilesOverTimeSeriesQueryMock.Object, processBehaviorSeriesQueryMock.Object, withinSleOverTimeSeriesQueryMock.Object, unitReaderMock.Object), new Mock<IWithinSleInfoQuery>().Object, new Lighthouse.Backend.Tests.TestDoubles.FakeLighthouseClock(TestToday.FrozenNow), loggerMock.Object, new FeatureForecastContextReader(new ForecastsArrangedForTheFeatures(), blackoutPeriodServiceMock.Object, new Lighthouse.Backend.Tests.TestDoubles.FakeLighthouseClock(TestToday.FrozenNow)), TestDoubles.ConnectionsOfTheUnitsRead.Of(unitReaderMock), OpenToTheReader.EveryUnitOf(unitReaderMock.Object), new MeasuredUnits(unitReaderMock.Object, TestDoubles.ConnectionsOfTheUnitsRead.Of(unitReaderMock)), new ItemsPerDayReader(new ThroughputViewQuery(unitThroughputMock.Object, unitMetricsMock.Object, leafUnitThroughputMetricsMock.Object), unitThroughputMock.Object, unitMetricsMock.Object, new ChartBlackoutDays(blackoutPeriodServiceMock.Object), new FlowItemReader(blockedItemServiceMock.Object, new Lighthouse.Backend.Tests.TestDoubles.FakeLighthouseClock(TestToday.FrozenNow))), new ItemListReader(new FlowItemReader(blockedItemServiceMock.Object, new Lighthouse.Backend.Tests.TestDoubles.FakeLighthouseClock(TestToday.FrozenNow)), blockedHistoryMock.Object, leafUnitItemsMock.Object, Mock.Of<IUpperUnitItems>()))
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
            };
        }
    }
}
