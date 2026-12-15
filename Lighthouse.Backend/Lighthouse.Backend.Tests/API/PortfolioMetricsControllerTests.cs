using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API;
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
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class PortfolioMetricsControllerTests
    {
        private Mock<IUnitReader> unitReader;
        private Mock<IPortfolioMetricsService> projectMetricsService;
        private Mock<IBlackoutPeriodService> blackoutPeriodServiceMock;
        private Mock<IBlockedCountSnapshotRepository> blockedCountSnapshotRepositoryMock;
        private Mock<IBlockedItemService> blockedItemServiceMock;
        private Mock<IFeatureBlockedTransitionRepository> featureBlockedTransitionRepositoryMock;
        private Mock<IPercentilesOverTimeSeriesQuery> percentilesOverTimeSeriesQueryMock;
        private Mock<IProcessBehaviorSeriesQuery> processBehaviorSeriesQueryMock;
        private Mock<IWithinSleOverTimeSeriesQuery> withinSleOverTimeSeriesQueryMock;
        private Mock<ILogger<PortfolioMetricsController>> loggerMock;
        private PortfolioMetricsController subject;
        private Portfolio project;

        [SetUp]
        public void Setup()
        {
            unitReader = new Mock<IUnitReader>();
            unitReader.Setup(reader => reader.NamesOf(It.IsAny<IReadOnlyCollection<int>>())).Returns(UnitNames.None);
            projectMetricsService = new Mock<IPortfolioMetricsService>();
            projectMetricsService
                .Setup(x => x.GetFeatureStatesAsOf(It.IsAny<Portfolio>(), It.IsAny<IReadOnlyCollection<Feature>>(), It.IsAny<DateTime>()))
                .Returns(new Dictionary<int, StateAsOf>());
            blackoutPeriodServiceMock = new Mock<IBlackoutPeriodService>();
            blackoutPeriodServiceMock.Setup(s => s.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);
            blockedCountSnapshotRepositoryMock = new Mock<IBlockedCountSnapshotRepository>();
            blockedItemServiceMock = new Mock<IBlockedItemService>();
            featureBlockedTransitionRepositoryMock = new Mock<IFeatureBlockedTransitionRepository>();
            featureBlockedTransitionRepositoryMock
                .Setup(repo => repo.GetOpenSpellsForPortfolio(It.IsAny<int>()))
                .Returns(new Dictionary<int, FeatureBlockedTransition>());
            featureBlockedTransitionRepositoryMock
                .Setup(repo => repo.GetBlockedTransitionsAt(It.IsAny<int>(), It.IsAny<DateOnly>()))
                .Returns([]);
            featureBlockedTransitionRepositoryMock
                .Setup(repo => repo.GetFeatureIdsWithBlockedHistory(It.IsAny<int>(), It.IsAny<IReadOnlyCollection<int>>()))
                .Returns([]);
            percentilesOverTimeSeriesQueryMock = new Mock<IPercentilesOverTimeSeriesQuery>();
            percentilesOverTimeSeriesQueryMock
                .Setup(q => q.GetSeries(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<MetricType>(), It.IsAny<int?>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>()))
                .Returns([]);
            processBehaviorSeriesQueryMock = new Mock<IProcessBehaviorSeriesQuery>();
            processBehaviorSeriesQueryMock
                .Setup(q => q.GetSeries(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<ProcessBehaviorMetricType>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>()))
                .Returns([]);
            withinSleOverTimeSeriesQueryMock = new Mock<IWithinSleOverTimeSeriesQuery>();
            withinSleOverTimeSeriesQueryMock
                .Setup(q => q.GetSeries(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<int>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>()))
                .Returns(new WithinSleOverTimeDto(70, 10, [], 5));
            loggerMock = new Mock<ILogger<PortfolioMetricsController>>();
            subject = new PortfolioMetricsController(unitReader.Object, projectMetricsService.Object, blackoutPeriodServiceMock.Object, new ChartBlackoutDays(blackoutPeriodServiceMock.Object), blockedCountSnapshotRepositoryMock.Object, blockedItemServiceMock.Object, featureBlockedTransitionRepositoryMock.Object, percentilesOverTimeSeriesQueryMock.Object, processBehaviorSeriesQueryMock.Object, new Mock<IWithinSleInfoQuery>().Object, withinSleOverTimeSeriesQueryMock.Object, new Lighthouse.Backend.Tests.TestDoubles.FakeLighthouseClock(TestToday.FrozenNow), loggerMock.Object, new ForecastsArrangedForTheFeatures(), TestDoubles.ConnectionsOfTheUnitsRead.Of(unitReader));

            project = new Portfolio
            {
                StoredOn = new WorkTrackingSystemConnection(),
                Id = 1,
                Name = "Test Project"
            };

            unitReader.Setup(x => x.FindPortfolio(1)).Returns(project);
            unitReader.Setup(x => x.FindPortfolio(999)).Returns((Portfolio)null);
        }

        [Test]
        public void Controller_HasPortfolioReadRbacGuardAttribute()
        {
            var attribute = typeof(PortfolioMetricsController)
                .GetCustomAttributes(typeof(RbacGuardAttribute), inherit: true)
                .Cast<RbacGuardAttribute>()
                .SingleOrDefault();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(attribute, Is.Not.Null);
                Assert.That(attribute!.Requirement, Is.EqualTo(RbacGuardRequirement.PortfolioRead));
                Assert.That(attribute.ScopeIdRouteKey, Is.EqualTo("portfolioId"));
            }
        }

        [Test]
        public void GetThroughput_WithValidInput_ReturnsOk()
        {
            var startDate = new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2023, 1, 10, 0, 0, 0, DateTimeKind.Utc);
            var expectedResult = RunChartDataGenerator.GenerateThroughput([1, 0, 0, 1, 0, 0, 0, 0, 0, 0]);

            projectMetricsService.Setup(x => x.GetThroughputForPortfolio(project, startDate, endDate))
                .Returns(expectedResult);

            var result = subject.GetThroughput(1, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var okResult = result.Result as OkObjectResult;

                var payload = okResult?.Value as RunChartDataDto<PortfolioRunChartWorkItemDto>;
                Assert.That(payload, Is.Not.Null);
                Assert.That(payload.History, Is.EqualTo(expectedResult.History));
                Assert.That(payload.Total, Is.EqualTo(expectedResult.Total));
            }
        }

        private static readonly int[] ChristmasBreakIndices = [23, 24, 25];

        [Test]
        public void GetThroughput_WithAChristmasBreakInDecember_MarksDecember24To26OnTheRunChart()
        {
            var startDate = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc);
            projectMetricsService.Setup(x => x.GetThroughputForPortfolio(project, startDate, endDate))
                .Returns(RunChartDataGenerator.GenerateThroughput(new int[31]));
            blackoutPeriodServiceMock.Setup(s => s.GetEffectiveBlackoutDays(startDate, endDate))
                .Returns([new BlackoutPeriod(new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 26), "Christmas break")]);

            var result = subject.GetThroughput(1, startDate, endDate);

            var payload = (result.Result as OkObjectResult)?.Value as RunChartDataDto<PortfolioRunChartWorkItemDto>;
            Assert.That(payload?.BlackoutDayIndices, Is.EqualTo(ChristmasBreakIndices));
        }

        [Test]
        public void GetThroughputProcessBehaviourChart_WithAChristmasBreakInDecember_MarksDecember24To26OnTheChart()
        {
            var startDate = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc);
            var points = Enumerable.Range(0, 31)
                .Select(day => new ProcessBehaviourChartDataPoint(startDate.AddDays(day).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), 2, [], []))
                .ToArray();
            projectMetricsService.Setup(x => x.GetThroughputProcessBehaviourChart(project, startDate, endDate))
                .Returns(new ProcessBehaviourChart { Status = BaselineStatus.Ready, XAxisKind = XAxisKind.Date, Average = 2, DataPoints = points });
            blackoutPeriodServiceMock.Setup(s => s.GetEffectiveBlackoutDays(startDate, endDate))
                .Returns([new BlackoutPeriod(new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 26), "Christmas break")]);

            var result = subject.GetThroughputProcessBehaviourChart(1, startDate, endDate);

            var chart = (result.Result as OkObjectResult)?.Value as ProcessBehaviourChart;
            var marked = chart!.DataPoints.Select((point, index) => (point, index)).Where(entry => entry.point.IsBlackout).Select(entry => entry.index);
            Assert.That(marked, Is.EqualTo(ChristmasBreakIndices));
        }

        [Test]
        public void GetThroughput_WithInvalidDateRange_ReturnsBadRequest()
        {
            var startDate = new DateTime(2023, 1, 10, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);  // End date before start date

            var result = subject.GetThroughput(1, startDate, endDate);

            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetThroughput_WithInvalidProjectId_ReturnsNotFound()
        {
            var startDate = new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2023, 1, 10, 0, 0, 0, DateTimeKind.Utc);

            var result = subject.GetThroughput(999, startDate, endDate);

            Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetStartedItems_TeamIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetStartedItems(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetStartedItems_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var response = subject.GetStartedItems(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetStartedItems_TeamExists_GetsStartedItemsFromTeamMetricsService()
        {
            var portfolio = new Portfolio { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReader.Setup(repo => repo.FindPortfolio(1)).Returns(portfolio);

            var expectedStartedItems = new RunChartData(RunChartDataGenerator.GenerateRunChartData([1, 88, 6]));
            projectMetricsService.Setup(service => service.GetStartedItemsForPortfolio(portfolio, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedStartedItems);

            var response = subject.GetStartedItems(portfolio.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));

                var payload = result.Value as RunChartDataDto<PortfolioRunChartWorkItemDto>;
                Assert.That(payload, Is.Not.Null);
                Assert.That(payload.History, Is.EqualTo(expectedStartedItems.History));
                Assert.That(payload.Total, Is.EqualTo(expectedStartedItems.Total));
            }
        }

        [Test]
        public void GetArrivals_PortfolioIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetArrivals(999, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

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
            var response = subject.GetArrivals(1, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetArrivals_PortfolioExists_GetsArrivalsFromService()
        {
            var portfolio = new Portfolio { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReader.Setup(repo => repo.FindPortfolio(1)).Returns(portfolio);

            var expectedArrivals = new RunChartData(RunChartDataGenerator.GenerateRunChartData([1, 88, 6]));
            projectMetricsService.Setup(service => service.GetArrivalsForPortfolio(portfolio, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedArrivals);

            var response = subject.GetArrivals(portfolio.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));

                var payload = result.Value as RunChartDataDto<PortfolioRunChartWorkItemDto>;
                Assert.That(payload, Is.Not.Null);
                Assert.That(payload.History, Is.EqualTo(expectedArrivals.History));
                Assert.That(payload.Total, Is.EqualTo(expectedArrivals.Total));
            }
        }

        [Test]
        public void GetArrivalsPbc_PortfolioIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetArrivalsProcessBehaviourChart(999, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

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
            var response = subject.GetArrivalsProcessBehaviourChart(1, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetArrivalsPbc_PortfolioExists_ReturnsPbcFromService()
        {
            var portfolio = new Portfolio { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReader.Setup(repo => repo.FindPortfolio(1)).Returns(portfolio);

            var expectedPbc = new ProcessBehaviourChart
            {
                Status = BaselineStatus.Ready,
                XAxisKind = XAxisKind.Date,
                Average = 5,
                UpperNaturalProcessLimit = 10,
                LowerNaturalProcessLimit = 0,
                DataPoints = [new ProcessBehaviourChartDataPoint("2025-01-01", 3, [], [1, 2])],
            };
            projectMetricsService.Setup(service => service.GetArrivalsProcessBehaviourChart(portfolio, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedPbc);

            var response = subject.GetArrivalsProcessBehaviourChart(portfolio.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedPbc));
            }
        }

        [Test]
        public void GetFeaturesInProgressOverTime_WithValidInput_ReturnsOk()
        {
            var startDate = new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2023, 1, 5, 0, 0, 0, DateTimeKind.Utc);
            var expectedResult = new RunChartData(RunChartDataGenerator.GenerateRunChartData([1, 2, 2, 1, 1]));

            projectMetricsService.Setup(x => x.GetFeaturesInProgressOverTimeForPortfolio(project, startDate, endDate))
                .Returns(expectedResult);

            var result = subject.GetFeaturesInProgressOverTime(1, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var okResult = result.Result as OkObjectResult;

                var payload = okResult?.Value as RunChartDataDto<PortfolioRunChartWorkItemDto>;
                Assert.That(payload, Is.Not.Null);
                Assert.That(payload.History, Is.EqualTo(expectedResult.History));
                Assert.That(payload.Total, Is.EqualTo(expectedResult.Total));
            }
        }

        [Test]
        public async Task GetInProgressFeatures_WithValidInput_ReturnsOk()
        {
            var features = new List<Feature>
            {
                new Feature { Id = 1, Name = "Feature 1", ReferenceId = "F1" }
            };

            var asOfDate = new DateTime(2025, 6, 15, 0, 0, 0, DateTimeKind.Utc);
            projectMetricsService.Setup(x => x.GetInProgressFeaturesForPortfolio(project, asOfDate))
                .Returns(features);

            var result = await subject.GetInProgressFeatures(1, asOfDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = result.Result as OkObjectResult;
                var featureDtos = okResult?.Value as IEnumerable<FeatureDto>;

                Assert.That(featureDtos?.Count(), Is.EqualTo(1));
                Assert.That(featureDtos?.First().Id, Is.EqualTo(1));
            }
        }

        [Test]
        public async Task GetInProgressFeatures_HistoricRange_ReportsStateTheFeatureHadThen()
        {
            // UPSTREAM-7: the feature has since closed, so its current state would drop it out of the
            // aging chart's state buckets entirely while WIP-over-time still counts it.
            var enteredAt = new DateTime(2025, 6, 12, 9, 0, 0, DateTimeKind.Utc);
            var features = new List<Feature>
            {
                new Feature { Id = 1, Name = "Feature 1", ReferenceId = "F1", State = "Closed", StateCategory = StateCategories.Done }
            };

            var asOfDate = new DateTime(2025, 6, 15, 0, 0, 0, DateTimeKind.Utc);
            projectMetricsService.Setup(x => x.GetInProgressFeaturesForPortfolio(project, asOfDate))
                .Returns(features);
            projectMetricsService
                .Setup(x => x.GetFeatureStatesAsOf(It.IsAny<Portfolio>(), It.IsAny<IReadOnlyCollection<Feature>>(), asOfDate))
                .Returns(new Dictionary<int, StateAsOf>
                {
                    [1] = new StateAsOf("Active", StateCategories.Doing, enteredAt),
                });

            var result = await subject.GetInProgressFeatures(1, asOfDate);

            var featureDto = ((IEnumerable<FeatureDto>)((OkObjectResult)result.Result!).Value!).Single();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(featureDto.State, Is.EqualTo("Active"));
                Assert.That(featureDto.StateCategory, Is.EqualTo(StateCategories.Doing));
                Assert.That(featureDto.CurrentStateEnteredAt, Is.EqualTo(enteredAt));
            }
        }

        [Test]
        public async Task GetInProgressFeatures_NoStateHistory_KeepsCurrentState()
        {
            var features = new List<Feature>
            {
                new Feature { Id = 1, Name = "Feature 1", ReferenceId = "F1", State = "In Progress", StateCategory = StateCategories.Doing }
            };

            var asOfDate = new DateTime(2025, 6, 15, 0, 0, 0, DateTimeKind.Utc);
            projectMetricsService.Setup(x => x.GetInProgressFeaturesForPortfolio(project, asOfDate))
                .Returns(features);

            var result = await subject.GetInProgressFeatures(1, asOfDate);

            var featureDto = ((IEnumerable<FeatureDto>)((OkObjectResult)result.Result!).Value!).Single();

            Assert.That(featureDto.State, Is.EqualTo("In Progress"));
        }

        [Test]
        public void GetCycleTimePercentiles_WithValidInput_ReturnsOk()
        {
            var startDate = new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2023, 1, 31, 0, 0, 0, DateTimeKind.Utc);
            var percentiles = new List<PercentileValue>
            {
                new PercentileValue(50, 3),
                new PercentileValue(70, 4),
                new PercentileValue(85, 5),
                new PercentileValue(95, 6)
            };

            projectMetricsService.Setup(x => x.GetCycleTimePercentilesForPortfolio(project, startDate, endDate))
                .Returns(percentiles);

            var result = subject.GetCycleTimePercentiles(1, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = result.Result as OkObjectResult;
                var returnedPercentiles = okResult?.Value as IEnumerable<PercentileValue>;

                Assert.That(returnedPercentiles?.Count(), Is.EqualTo(4));
            }
        }

        [Test]
        public async Task GetCycleTimeData_NamedDefinition_ReturnsTheDefinitionsFeaturesWithTheirEndDates()
        {
            var startDate = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc);
            var reachedReadyForRelease = new DateTime(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc);
            var data = new List<CycleTimeFeature>
            {
                new(new Feature { Id = 2, Name = "Feature 2", ReferenceId = "F2", StartedDate = startDate }, [new NamedCycleTimeValue(7, 5, reachedReadyForRelease)]),
            };
            projectMetricsService.Setup(x => x.GetNamedCycleTimeDataForPortfolio(project, startDate, endDate, It.IsAny<int?>())).Returns([]);
            projectMetricsService.Setup(x => x.GetNamedCycleTimeDataForPortfolio(project, startDate, endDate, 7)).Returns(data);

            var result = await subject.GetCycleTimeData(1, startDate, endDate, 7);

            var features = ((IEnumerable<FeatureDto>)((OkObjectResult)result.Result!).Value!).ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(features.Select(feature => feature.Id), Is.EqualTo([2]), "The named Cycle Time must list the Features the service answers for definition 7; the controller has to pass the definition id on.");
                Assert.That(features.SelectMany(feature => feature.NamedCycleTimes), Is.EqualTo(new[] { new NamedCycleTimeValue(7, 5, reachedReadyForRelease) }), "Each Feature must carry its named value with the day it reached the end state, so the chart can place it.");
            }
        }

        [TestCase(null)]
        [TestCase(0)]
        public async Task GetCycleTimeData_NoNamedDefinition_AsksForTheDefaultCycleTime(int? definitionId)
        {
            var startDate = new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2023, 1, 31, 0, 0, 0, DateTimeKind.Utc);
            var data = new List<CycleTimeFeature>
            {
                new(new Feature { Id = 1, Name = "Feature 1", ReferenceId = "F1", StartedDate = startDate.AddDays(2), ClosedDate = startDate.AddDays(4) }, []),
                new(new Feature { Id = 2, Name = "Feature 2", ReferenceId = "F2", StartedDate = startDate.AddDays(1), ClosedDate = startDate.AddDays(6) }, []),
            };
            projectMetricsService.Setup(x => x.GetNamedCycleTimeDataForPortfolio(project, startDate, endDate, It.IsAny<int?>())).Returns([]);
            projectMetricsService.Setup(x => x.GetNamedCycleTimeDataForPortfolio(project, startDate, endDate, null)).Returns(data);

            var result = await subject.GetCycleTimeData(1, startDate, endDate, definitionId);

            var features = (IEnumerable<FeatureDto>)((OkObjectResult)result.Result!).Value!;
            Assert.That(features.Select(feature => feature.Id), Is.EqualTo([1, 2]), "Without a definition (or with 0) the default Cycle Time must be asked for, so the service has to be called without a definition id.");
        }

        [Test]
        public void GetSizePercentiles_WithValidInput_ReturnsOk()
        {
            var startDate = new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2023, 1, 31, 0, 0, 0, DateTimeKind.Utc);

            var percentiles = new List<PercentileValue>
            {
                new PercentileValue(50, 3),
                new PercentileValue(70, 4),
                new PercentileValue(85, 5),
                new PercentileValue(95, 6)
            };

            projectMetricsService.Setup(x => x.GetSizePercentilesForPortfolio(project, startDate, endDate))
                .Returns(percentiles);

            var result = subject.GetSizePercentiles(1, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = result.Result as OkObjectResult;
                var returnedPercentiles = okResult?.Value as IEnumerable<PercentileValue>;

                Assert.That(returnedPercentiles?.Count(), Is.EqualTo(4));
            }
        }

        [Test]
        public void GetMultiItemForecastPredictabilityScore_ProjectIdDoesNotExist_ReturnsNotFound()
        {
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
            var response = subject.GetMultiItemForecastPredictabilityScore(1337, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetMultiItemForecastPredictabilityScore_ProjectExists_GetsPredictabilityScoreFromTeamMetricsService()
        {
            var portfolio = new Portfolio { Id = 1, StoredOn = new WorkTrackingSystemConnection() };
            unitReader.Setup(repo => repo.FindPortfolio(1)).Returns(portfolio);

            var howManyForecast = new HowManyForecast();
            var expectedScore = new ForecastPredictabilityScore(howManyForecast);
            projectMetricsService.Setup(service => service.GetMultiItemForecastPredictabilityScoreForPortfolio(portfolio, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedScore);

            var response = subject.GetMultiItemForecastPredictabilityScore(portfolio.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedScore));
            }
        }

        [Test]
        public void GetTotalWorkItemAge_ProjectIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetTotalWorkItemAge(1337, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetTotalWorkItemAge_ProjectExists_GetsTotalWorkItemAgeFromProjectMetricsService()
        {
            const int expectedTotalAge = 56;
            var asOfDate = new DateTime(2025, 6, 15, 0, 0, 0, DateTimeKind.Utc);
            projectMetricsService.Setup(service => service.GetTotalWorkItemAge(project, asOfDate)).Returns(expectedTotalAge);

            var response = subject.GetTotalWorkItemAge(project.Id, asOfDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedTotalAge));
            }
        }

        [Test]
        public async Task GetAllFeaturesForSizeChart_WithValidInput_ReturnsOk()
        {
            var startDate = new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2023, 1, 31, 0, 0, 0, DateTimeKind.Utc);
            var features = new List<Feature>
            {
                new Feature { Id = 1, Name = "Feature 1", ReferenceId = "F1", StateCategory = StateCategories.Done, StartedDate = TestToday.AmbientAsUtcMidnight.AddDays(-5), ClosedDate = new DateTime(2023, 1, 10, 0, 0, 0, DateTimeKind.Utc) },
                new Feature { Id = 2, Name = "Feature 2", ReferenceId = "F2", StateCategory = StateCategories.Doing, StartedDate = TestToday.AmbientAsUtcMidnight.AddDays(-3) },
                new Feature { Id = 3, Name = "Feature 3", ReferenceId = "F3", StateCategory = StateCategories.ToDo }
            };

            projectMetricsService.Setup(x => x.GetAllFeaturesForSizeChart(project, startDate, endDate))
                .Returns(features);

            var result = await subject.GetAllFeaturesForSizeChart(1, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var okResult = result.Result as OkObjectResult;
                var featureDtos = okResult?.Value as IEnumerable<FeatureDto>;
                Assert.That(featureDtos?.Count(), Is.EqualTo(3));
            }
        }

        [Test]
        public void GetBlockedItemsAtDate_LatestDate_ReturnsBlockedEligibleFeaturesFilteredByIsBlocked()
        {
            var blockedFeature = new Feature { Id = 1, Name = "Blocked", ReferenceId = "F1", StateCategory = StateCategories.ToDo };
            var notBlockedFeature = new Feature { Id = 2, Name = "Open", ReferenceId = "F2", StateCategory = StateCategories.Doing };

            projectMetricsService
                .Setup(x => x.GetBlockedEligibleFeaturesForPortfolio(project))
                .Returns([blockedFeature, notBlockedFeature]);
            blockedItemServiceMock
                .Setup(x => x.IsBlocked(It.IsAny<Feature>(), project))
                .Returns((Feature f, Portfolio _) => f.Id == 1);

            var result = subject.GetBlockedItemsAtDate(1, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var items = ((result.Result as OkObjectResult)?.Value as IEnumerable<WorkItemDto>)?.ToList();
                string[] expectedRefs = ["F1"];
                Assert.That(items?.Select(i => i.ReferenceId), Is.EqualTo(expectedRefs));
                Assert.That(items?.All(i => i.IsBlocked), Is.True, "drilled features must carry the blocked flag");
            }
        }

        [Test]
        public void GetBlockedItemsAtDate_PastDate_ReturnsEmpty_FeaturesHaveNoTransitionHistory()
        {
            // Features never emit WorkItemBlocked, so there is no per-feature transition history to
            // reconstruct — a past date must return empty rather than a bogus WorkItem-id join.
            var pastDate = TestToday.AmbientAsUtcMidnight.AddDays(-30);

            var result = subject.GetBlockedItemsAtDate(1, pastDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var items = (result.Result as OkObjectResult)?.Value as IEnumerable<WorkItemDto>;
                Assert.That(items, Is.Empty);
            }
        }

        [Test]
        public void GetBlockedItemsAtDate_PastDateWithCapturedSnapshot_LogsCaptureGapWarning()
        {
            // The past-date reconstruction is empty for a Portfolio, but a captured snapshot for THIS
            // owner/type/date records blocked features — that divergence is a capture gap and must never be
            // silent. The guard's snapshot lookup must be scoped to the requested owner/type/date.
            var pastDate = TestToday.AmbientAsUtcMidnight.AddDays(-30);
            var targetDate = DateOnly.FromDateTime(pastDate);
            var snapshots = new List<BlockedCountSnapshot>
            {
                new() { OwnerId = 1, OwnerType = OwnerType.Portfolio, RecordedAt = targetDate, BlockedCount = 2 },
            };
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetOnDate(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>()))
                .Returns((int ownerId, OwnerType ownerType, DateOnly date) => snapshots.FirstOrDefault(s => s.OwnerId == ownerId && s.OwnerType == ownerType && s.RecordedAt == date));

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
        public async Task GetAllFeaturesForSizeChart_WithInvalidDateRange_ReturnsBadRequest()
        {
            var startDate = new DateTime(2023, 1, 31, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);  // End date before start date

            var result = await subject.GetAllFeaturesForSizeChart(1, startDate, endDate);

            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public async Task GetAllFeaturesForSizeChart_WithInvalidProjectId_ReturnsNotFound()
        {
            var startDate = new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2023, 1, 31, 0, 0, 0, DateTimeKind.Utc);

            var result = await subject.GetAllFeaturesForSizeChart(999, startDate, endDate);

            Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task GetAllFeaturesForSizeChart_EmptyResult_ReturnsOkWithEmptyList()
        {
            var startDate = new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var endDate = new DateTime(2023, 1, 31, 0, 0, 0, DateTimeKind.Utc);
            var emptyFeatures = new List<Feature>();

            projectMetricsService.Setup(x => x.GetAllFeaturesForSizeChart(project, startDate, endDate))
                .Returns(emptyFeatures);

            var result = await subject.GetAllFeaturesForSizeChart(1, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                var okResult = result.Result as OkObjectResult;
                var featureDtos = okResult?.Value as IEnumerable<FeatureDto>;
                Assert.That(featureDtos, Is.Empty);
            }
        }

        [Test]
        public void GetThroughputPbc_PortfolioIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetThroughputProcessBehaviourChart(999, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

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
            var response = subject.GetThroughputProcessBehaviourChart(1, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetThroughputPbc_PortfolioExists_ReturnsPbcFromService()
        {
            var expectedPbc = new ProcessBehaviourChart
            {
                Status = BaselineStatus.Ready,
                XAxisKind = XAxisKind.Date,
                Average = 2,
                UpperNaturalProcessLimit = 5,
                LowerNaturalProcessLimit = 0,
                DataPoints = [new ProcessBehaviourChartDataPoint("2025-01-01", 3, [], [1, 2])],
            };
            projectMetricsService.Setup(service => service.GetThroughputProcessBehaviourChart(project, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedPbc);

            var response = subject.GetThroughputProcessBehaviourChart(project.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedPbc));
            }
        }

        [Test]
        public void GetWipPbc_PortfolioIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetWipProcessBehaviourChart(999, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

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
            var response = subject.GetWipProcessBehaviourChart(1, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetWipPbc_PortfolioExists_ReturnsPbcFromService()
        {
            var expectedPbc = new ProcessBehaviourChart { Status = BaselineStatus.Ready };
            projectMetricsService.Setup(service => service.GetWipProcessBehaviourChart(project, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedPbc);

            var response = subject.GetWipProcessBehaviourChart(project.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedPbc));
            }
        }

        [Test]
        public void GetTotalWorkItemAgePbc_PortfolioIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetTotalWorkItemAgeProcessBehaviourChart(999, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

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
            var response = subject.GetTotalWorkItemAgeProcessBehaviourChart(1, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetTotalWorkItemAgePbc_PortfolioExists_ReturnsPbcFromService()
        {
            var expectedPbc = new ProcessBehaviourChart { Status = BaselineStatus.Ready };
            projectMetricsService.Setup(service => service.GetTotalWorkItemAgeProcessBehaviourChart(project, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedPbc);

            var response = subject.GetTotalWorkItemAgeProcessBehaviourChart(project.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedPbc));
            }
        }

        [Test]
        public void GetCycleTimePbc_PortfolioIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetCycleTimeProcessBehaviourChart(999, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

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
            var response = subject.GetCycleTimeProcessBehaviourChart(1, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetCycleTimePbc_PortfolioExists_ReturnsPbcFromService()
        {
            var expectedPbc = new ProcessBehaviourChart { Status = BaselineStatus.Ready, XAxisKind = XAxisKind.DateTime };
            projectMetricsService.Setup(service => service.GetCycleTimeProcessBehaviourChart(project, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedPbc);

            var response = subject.GetCycleTimeProcessBehaviourChart(project.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedPbc));
            }
        }

        [Test]
        public void GetFeatureSizePbc_PortfolioIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetFeatureSizeProcessBehaviourChart(999, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetFeatureSizePbc_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var response = subject.GetFeatureSizeProcessBehaviourChart(1, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetFeatureSizePbc_PortfolioExists_ReturnsPbcFromService()
        {
            var expectedPbc = new ProcessBehaviourChart { Status = BaselineStatus.Ready, XAxisKind = XAxisKind.DateTime };
            projectMetricsService.Setup(service => service.GetFeatureSizeProcessBehaviourChart(project, It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedPbc);

            var response = subject.GetFeatureSizeProcessBehaviourChart(project.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedPbc));
            }
        }

        [Test]
        public void GetEstimationVsCycleTimeData_PortfolioIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetEstimationVsCycleTimeData(999, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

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
            var response = subject.GetEstimationVsCycleTimeData(1, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetEstimationVsCycleTimeData_PortfolioExists_ReturnsDataFromService()
        {
            var expectedResponse = new EstimationVsCycleTimeResponse(
                EstimationVsCycleTimeStatus.Ready,
                new EstimationVsCycleTimeDiagnostics(2, 2, 0, 0),
                "Points",
                false,
                [],
                [new EstimationVsCycleTimeDataPoint([1, 2], 3.0, "3", 5)]);

            projectMetricsService.Setup(service => service.GetEstimationVsCycleTimeData(project.OnItsConnection(), It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedResponse);

            var response = subject.GetEstimationVsCycleTimeData(project.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedResponse));
            }
        }

        [Test]
        public void GetFeatureSizeEstimationData_PortfolioIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetFeatureSizeEstimationData(999, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void GetFeatureSizeEstimationData_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var response = subject.GetFeatureSizeEstimationData(1, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestResult.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public void GetFeatureSizeEstimationData_PortfolioExists_ReturnsDataFromService()
        {
            var expectedResponse = new FeatureSizeEstimationResponse(
                EstimationVsCycleTimeStatus.Ready,
                "Points",
                false,
                [],
                [new FeatureEstimationDataPoint(1, 5.0, "5"), new FeatureEstimationDataPoint(2, 3.0, "3")]);

            projectMetricsService.Setup(service => service.GetFeatureSizeEstimationData(project.OnItsConnection(), It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(expectedResponse);

            var response = subject.GetFeatureSizeEstimationData(project.Id, TestToday.AmbientAsUtcMidnight.AddDays(-1), TestToday.AmbientAsUtcMidnight);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var result = response.Result as OkObjectResult;
                Assert.That(result.StatusCode, Is.EqualTo(200));
                Assert.That(result.Value, Is.EqualTo(expectedResponse));
            }
        }

        // ── ThroughputInfo ──────────────────────────────────────────────────────

        [Test]
        public void GetThroughputInfo_PortfolioIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetThroughputInfo(999, TestToday.AmbientAsUtcMidnight.AddDays(-10), TestToday.AmbientAsUtcMidnight);

            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetThroughputInfo_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var response = subject.GetThroughputInfo(project.Id, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetThroughputInfo_PortfolioExists_ReturnsInfoFromService()
        {
            var startDate = TestToday.AmbientAsUtcMidnight.AddDays(-10);
            var endDate = TestToday.AmbientAsUtcMidnight;
            var expectedInfo = new ThroughputInfoDto(7, 0.7, new InfoWidgetComparisonDto("up", "Total Throughput", "curr", "7", "prev", "4", "+75.0%", null));
            projectMetricsService.Setup(s => s.GetThroughputInfoForPortfolio(project, startDate, endDate)).Returns(expectedInfo);

            var response = subject.GetThroughputInfo(project.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var result = response.Result as OkObjectResult;
                Assert.That(result!.Value, Is.EqualTo(expectedInfo));
            }
        }

        // ── ArrivalsInfo ────────────────────────────────────────────────────────

        [Test]
        public void GetArrivalsInfo_PortfolioIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetArrivalsInfo(999, TestToday.AmbientAsUtcMidnight.AddDays(-10), TestToday.AmbientAsUtcMidnight);

            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetArrivalsInfo_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var response = subject.GetArrivalsInfo(project.Id, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetArrivalsInfo_PortfolioExists_ReturnsInfoFromService()
        {
            var startDate = TestToday.AmbientAsUtcMidnight.AddDays(-10);
            var endDate = TestToday.AmbientAsUtcMidnight;
            var expectedInfo = new ArrivalsInfoDto(2, 0.2, new InfoWidgetComparisonDto("flat", "Total Arrivals", "curr", "2", "prev", "2", "+0.0%", null));
            projectMetricsService.Setup(s => s.GetArrivalsInfoForPortfolio(project, startDate, endDate)).Returns(expectedInfo);

            var response = subject.GetArrivalsInfo(project.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var result = response.Result as OkObjectResult;
                Assert.That(result!.Value, Is.EqualTo(expectedInfo));
            }
        }

        // ── FeatureSizePercentilesInfo ───────────────────────────────────────────

        [Test]
        public void GetFeatureSizePercentilesInfo_PortfolioIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetFeatureSizePercentilesInfo(999, TestToday.AmbientAsUtcMidnight.AddDays(-10), TestToday.AmbientAsUtcMidnight);

            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetFeatureSizePercentilesInfo_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var response = subject.GetFeatureSizePercentilesInfo(project.Id, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));

            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetFeatureSizePercentilesInfo_PortfolioExists_ReturnsInfoFromService()
        {
            var startDate = TestToday.AmbientAsUtcMidnight.AddDays(-10);
            var endDate = TestToday.AmbientAsUtcMidnight;
            var expectedInfo = new FeatureSizePercentilesInfoDto(
                [new PercentileValueDto(50, 5), new PercentileValueDto(85, 12)],
                new InfoWidgetComparisonDto("up", "Feature Size Percentiles", "curr", null, "prev", null, null,
                    [new TrendDetailRowDto("50th", "5", "3"), new TrendDetailRowDto("85th", "12", "10")]));
            projectMetricsService.Setup(s => s.GetFeatureSizePercentilesInfoForPortfolio(project, startDate, endDate)).Returns(expectedInfo);

            var response = subject.GetFeatureSizePercentilesInfo(project.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var result = response.Result as OkObjectResult;
                Assert.That(result!.Value, Is.EqualTo(expectedInfo));
            }
        }

        // ── WipOverviewInfo ─────────────────────────────────────────────────────

        [Test]
        public void GetWipOverviewInfo_PortfolioIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetWipOverviewInfo(999, TestToday.AmbientAsUtcMidnight.AddDays(-10), TestToday.AmbientAsUtcMidnight);
            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetWipOverviewInfo_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var response = subject.GetWipOverviewInfo(project.Id, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));
            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetWipOverviewInfo_PortfolioExists_ReturnsInfoFromService()
        {
            var startDate = TestToday.AmbientAsUtcMidnight.AddDays(-10);
            var endDate = TestToday.AmbientAsUtcMidnight;
            var expectedInfo = new WipOverviewInfoDto(4, new InfoWidgetComparisonDto("up", "WIP", "2026-01-10", "4", "2026-01-01", "2", "+100.0%", null));
            projectMetricsService.Setup(s => s.GetWipOverviewInfoForPortfolio(project, startDate, endDate)).Returns(expectedInfo);

            var response = subject.GetWipOverviewInfo(project.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var result = response.Result as OkObjectResult;
                Assert.That(result!.Value, Is.EqualTo(expectedInfo));
            }
        }

        // ── TotalWorkItemAgeInfo ────────────────────────────────────────────────

        [Test]
        public void GetTotalWorkItemAgeInfo_PortfolioIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetTotalWorkItemAgeInfo(999, TestToday.AmbientAsUtcMidnight.AddDays(-10), TestToday.AmbientAsUtcMidnight);
            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetTotalWorkItemAgeInfo_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var response = subject.GetTotalWorkItemAgeInfo(project.Id, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));
            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetTotalWorkItemAgeInfo_PortfolioExists_ReturnsInfoFromService()
        {
            var startDate = TestToday.AmbientAsUtcMidnight.AddDays(-10);
            var endDate = TestToday.AmbientAsUtcMidnight;
            var expectedInfo = new TotalWorkItemAgeInfoDto(55, new InfoWidgetComparisonDto("down", "Total Work Item Age", "2026-01-10", "55", "2026-01-01", "70", "-21.4%", null));
            projectMetricsService.Setup(s => s.GetTotalWorkItemAgeInfoForPortfolio(project, startDate, endDate)).Returns(expectedInfo);

            var response = subject.GetTotalWorkItemAgeInfo(project.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var result = response.Result as OkObjectResult;
                Assert.That(result!.Value, Is.EqualTo(expectedInfo));
            }
        }

        // ── PredictabilityScoreInfo ─────────────────────────────────────────────

        [Test]
        public void GetPredictabilityScoreInfo_PortfolioIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetPredictabilityScoreInfo(999, TestToday.AmbientAsUtcMidnight.AddDays(-10), TestToday.AmbientAsUtcMidnight);
            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetPredictabilityScoreInfo_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var response = subject.GetPredictabilityScoreInfo(project.Id, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));
            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetPredictabilityScoreInfo_PortfolioExists_ReturnsInfoFromService()
        {
            var startDate = TestToday.AmbientAsUtcMidnight.AddDays(-10);
            var endDate = TestToday.AmbientAsUtcMidnight;
            var expectedInfo = new PredictabilityScoreInfoDto(0.85, new InfoWidgetComparisonDto("flat", "Predictability Score", "curr", "85%", "prev", "82%", "+3pp", null));
            projectMetricsService.Setup(s => s.GetPredictabilityScoreInfoForPortfolio(project, startDate, endDate)).Returns(expectedInfo);

            var response = subject.GetPredictabilityScoreInfo(project.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var result = response.Result as OkObjectResult;
                Assert.That(result!.Value, Is.EqualTo(expectedInfo));
            }
        }

        // ── CycleTimePercentilesInfo ────────────────────────────────────────────

        [Test]
        public void GetCycleTimePercentilesInfo_PortfolioIdDoesNotExist_ReturnsNotFound()
        {
            var response = subject.GetCycleTimePercentilesInfo(999, TestToday.AmbientAsUtcMidnight.AddDays(-10), TestToday.AmbientAsUtcMidnight);
            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetCycleTimePercentilesInfo_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var response = subject.GetCycleTimePercentilesInfo(project.Id, TestToday.AmbientAsUtcMidnight, TestToday.AmbientAsUtcMidnight.AddDays(-1));
            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetCycleTimePercentilesInfo_PortfolioExists_ReturnsInfoFromService()
        {
            var startDate = TestToday.AmbientAsUtcMidnight.AddDays(-10);
            var endDate = TestToday.AmbientAsUtcMidnight;
            var expectedInfo = new CycleTimePercentilesInfoDto(
                [new PercentileValueDto(50, 8), new PercentileValueDto(85, 15)],
                new InfoWidgetComparisonDto("down", "Cycle Time Percentiles", "curr", null, "prev", null, null,
                    [new TrendDetailRowDto("50th", "8", "10"), new TrendDetailRowDto("85th", "15", "20")]));
            projectMetricsService.Setup(s => s.GetCycleTimePercentilesInfoForPortfolio(project, startDate, endDate)).Returns(expectedInfo);

            var response = subject.GetCycleTimePercentilesInfo(project.Id, startDate, endDate);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                var result = response.Result as OkObjectResult;
                Assert.That(result!.Value, Is.EqualTo(expectedInfo));
            }
        }

        [Test]
        public void GetBlockedCountHistory_PortfolioExists_ReturnsSnapshots()
        {
            unitReader.Setup(x => x.FindPortfolio(1)).Returns(project);
            var snapshots = new List<BlockedCountSnapshot>
            {
                new() { Id = 1, OwnerId = 1, OwnerType = OwnerType.Portfolio, RecordedAt = new DateOnly(2026, 7, 1), BlockedCount = 5 },
                new() { Id = 2, OwnerId = 1, OwnerType = OwnerType.Portfolio, RecordedAt = new DateOnly(2026, 7, 2), BlockedCount = 8 },
            };
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetBetween(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
                .Returns(snapshots);

            var response = subject.GetBlockedCountHistory(1, new DateTime(2026, 7, 1), new DateTime(2026, 7, 5));

            Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
            var result = (response.Result as OkObjectResult)!;
            // Bug 5522: the endpoint now serves the continuous daily series — the two recorded rows
            // plus the unrecorded days carrying the last known count forward (7/3–7/5 = 8).
            var dtos = (result.Value as IEnumerable<BlockedCountSnapshotDto>)!.ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(dtos, Has.Count.EqualTo(5));
                Assert.That(dtos[0].RecordedAt, Is.EqualTo("2026-07-01"));
                Assert.That(dtos[0].BlockedCount, Is.EqualTo(5));
                Assert.That(dtos[1].RecordedAt, Is.EqualTo("2026-07-02"));
                Assert.That(dtos[1].BlockedCount, Is.EqualTo(8));
                Assert.That(dtos[4].RecordedAt, Is.EqualTo("2026-07-05"));
                Assert.That(dtos[4].BlockedCount, Is.EqualTo(8));
            }
        }

        [Test]
        public void GetBlockedCountHistory_PortfolioNotFound_ReturnsNotFound()
        {
            var response = subject.GetBlockedCountHistory(999, new DateTime(2026, 7, 1), new DateTime(2026, 7, 5));

            Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public void GetBlockedCountHistory_StartDateAfterEndDate_ReturnsBadRequest()
        {
            var response = subject.GetBlockedCountHistory(1, new DateTime(2026, 7, 5), new DateTime(2026, 7, 1));

            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public void GetBlockedCountHistory_SameStartAndEndDate_ReturnsOk()
        {
            unitReader.Setup(x => x.FindPortfolio(1)).Returns(project);
            var sameDate = new DateTime(2026, 7, 1);
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetBetween(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
                .Returns(new List<BlockedCountSnapshot>());

            var response = subject.GetBlockedCountHistory(1, sameDate, sameDate);

            Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
        }

        [Test]
        public void GetBlockedCountHistory_NoSnapshots_ReturnsEmptyArray()
        {
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetBetween(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
                .Returns(new List<BlockedCountSnapshot>());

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
            unitReader.Setup(x => x.FindPortfolio(1)).Returns(project);
            var snapshots = new List<BlockedCountSnapshot>
            {
                new() { Id = 1, OwnerId = 1, OwnerType = OwnerType.Portfolio, RecordedAt = new DateOnly(2026, 7, 3), BlockedCount = 3 },
                new() { Id = 2, OwnerId = 1, OwnerType = OwnerType.Portfolio, RecordedAt = new DateOnly(2026, 7, 6), BlockedCount = 5 },
            };
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetBetween(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
                .Returns(snapshots);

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
            unitReader.Setup(x => x.FindPortfolio(1)).Returns(project);
            var inRangeSnapshots = new List<BlockedCountSnapshot>
            {
                new() { Id = 2, OwnerId = 1, OwnerType = OwnerType.Portfolio, RecordedAt = new DateOnly(2026, 7, 6), BlockedCount = 5 },
            };
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetBetween(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
                .Returns(inRangeSnapshots);
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetLatestAtOrBefore(1, OwnerType.Portfolio, new DateOnly(2026, 7, 2)))
                .Returns(new BlockedCountSnapshot { Id = 1, OwnerId = 1, OwnerType = OwnerType.Portfolio, RecordedAt = new DateOnly(2026, 7, 1), BlockedCount = 2 });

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
            unitReader.Setup(x => x.FindPortfolio(1)).Returns(project);
            var snapshots = new List<BlockedCountSnapshot>
            {
                new() { Id = 1, OwnerId = 1, OwnerType = OwnerType.Portfolio, RecordedAt = new DateOnly(2026, 7, 5), BlockedCount = 4 },
                new() { Id = 2, OwnerId = 1, OwnerType = OwnerType.Portfolio, RecordedAt = new DateOnly(2026, 7, 6), BlockedCount = 5 },
            };
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetBetween(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
                .Returns(snapshots);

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
            unitReader.Setup(x => x.FindPortfolio(1)).Returns(project);
            var snapshots = new List<BlockedCountSnapshot>
            {
                new() { Id = 1, OwnerId = 1, OwnerType = OwnerType.Portfolio, RecordedAt = new DateOnly(2026, 7, 3), BlockedCount = 3 },
            };
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetBetween(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
                .Returns(snapshots);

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
            unitReader.Setup(x => x.FindPortfolio(1)).Returns(project);
            var snapshots = new List<BlockedCountSnapshot>
            {
                new() { Id = 1, OwnerId = 1, OwnerType = OwnerType.Portfolio, RecordedAt = new DateOnly(2026, 7, 6), BlockedCount = 5 },
            };
            blockedCountSnapshotRepositoryMock
                .Setup(x => x.GetBetween(It.IsAny<int>(), It.IsAny<OwnerType>(), It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
                .Returns(snapshots);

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
        public void A_horizon_other_than_30_60_or_90_days_is_refused()
        {
            var response = subject.GetWithinSleOverTime(1, horizon: 45);

            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>().With.Property(nameof(BadRequestObjectResult.Value)).EqualTo("Horizon must be one of 30, 60 or 90 days."));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(90)]
        public void A_horizon_of_30_60_or_90_days_is_answered(int horizon)
        {
            var response = subject.GetWithinSleOverTime(1, horizon);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());
                withinSleOverTimeSeriesQueryMock.Verify(q => q.GetSeries(1, OwnerType.Portfolio, horizon, null, null), Times.Once);
            }
        }
    }
}
