using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    public class ForecastControllerTest
    {
        private Mock<IForecastUpdater> forecastUpdaterMock;
        private Mock<IForecastService> forecastServiceMock;
        private Mock<IHowManySimulation> howManySimulationMock;
        private Mock<IUnitReader> unitReaderMock;
        private Mock<IFeatureWorkReader> featureWorkMock;
        private Mock<IForecastInputFingerprintStore> fingerprintStoreMock = null!;

        private Mock<IUnitThroughput> unitThroughputMock;
        private Mock<IForecastThroughput> forecastThroughputMock;
        private Mock<IBlackoutPeriodService> blackoutPeriodServiceMock;

        [SetUp]
        public void Setup()
        {
            forecastUpdaterMock = new Mock<IForecastUpdater>();
            forecastServiceMock = new Mock<IForecastService>();
            howManySimulationMock = new Mock<IHowManySimulation>();

            unitReaderMock = new Mock<IUnitReader>();
            featureWorkMock = new Mock<IFeatureWorkReader>();
            fingerprintStoreMock = new Mock<IForecastInputFingerprintStore>();
            unitThroughputMock = new Mock<IUnitThroughput>();
            forecastThroughputMock = new Mock<IForecastThroughput>();
            blackoutPeriodServiceMock = new Mock<IBlackoutPeriodService>();
            blackoutPeriodServiceMock.Setup(s => s.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns([]);
        }

        [Test]
        public void UpdateForecastsForUpperUnitsOfLeafUnit_HasTeamWriteRbacGuardAttribute()
        {
            var method = typeof(ForecastController).GetMethod(nameof(ForecastController.UpdateForecastsForUpperUnitsOfLeafUnit));
            var attribute = method?
                .GetCustomAttributes(typeof(RbacGuardAttribute), inherit: true)
                .Cast<RbacGuardAttribute>()
                .SingleOrDefault();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(attribute, Is.Not.Null);
                Assert.That(attribute!.Requirement, Is.EqualTo(RbacGuardRequirement.TeamWrite));
                Assert.That(attribute.ScopeIdRouteKey, Is.EqualTo("teamId"));
            }
        }

        [Test]
        public void UpdateForecastForProject_HasPortfolioWriteRbacGuardAttributeScopedById()
        {
            var method = typeof(ForecastController).GetMethod(nameof(ForecastController.UpdateForecastForProject));
            var attribute = method?
                .GetCustomAttributes(typeof(RbacGuardAttribute), inherit: true)
                .Cast<RbacGuardAttribute>()
                .SingleOrDefault();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(attribute, Is.Not.Null);
                Assert.That(attribute!.Requirement, Is.EqualTo(RbacGuardRequirement.PortfolioWrite));
                Assert.That(attribute.ScopeIdRouteKey, Is.EqualTo("id"));
            }
        }

        [Test]
        public void RunManualForecastAsync_HasTeamReadRbacGuardAttribute()
        {
            var method = typeof(ForecastController).GetMethod(nameof(ForecastController.RunManualForecastAsync));
            var attribute = method?
                .GetCustomAttributes(typeof(RbacGuardAttribute), inherit: true)
                .Cast<RbacGuardAttribute>()
                .SingleOrDefault();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(attribute, Is.Not.Null);
                Assert.That(attribute!.Requirement, Is.EqualTo(RbacGuardRequirement.TeamRead));
                Assert.That(attribute.ScopeIdRouteKey, Is.EqualTo("id"));
            }
        }

        [Test]
        public async Task UpdateForecast_PortfolioExists_AsksForItAndPromisesOnlyThatItWasAccepted()
        {
            unitReaderMock.Setup(x => x.FindUpperUnit(12)).Returns(new Portfolio { Id = 12 });
            unitReaderMock.Setup(x => x.Exists(UnitId.ForPortfolio(12))).Returns(true);

            var subject = CreateSubject();

            var response = await subject.UpdateForecastForProject(12, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response, Is.InstanceOf<AcceptedResult>());

                var acceptedResult = response as AcceptedResult;
                Assert.That(acceptedResult.StatusCode, Is.EqualTo(202));
                Assert.That(acceptedResult.Value, Is.Null);

                forecastUpdaterMock.Verify(x => x.TriggerImmediateUpdate(12), Times.Once);
            }
        }

        [Test]
        public async Task UpdateForecast_PortfolioDoesNotExist_SaysSoInsteadOfClaimingAForecast()
        {
            unitReaderMock.Setup(x => x.FindUpperUnit(12)).Returns((Portfolio?)null);

            var subject = CreateSubject();

            var response = await subject.UpdateForecastForProject(12, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response, Is.InstanceOf<NotFoundResult>());

                fingerprintStoreMock.Verify(x => x.Invalidate(It.IsAny<IReadOnlyCollection<UnitId>>(), It.IsAny<CancellationToken>()), Times.Never);
                forecastUpdaterMock.Verify(x => x.TriggerImmediateUpdate(It.IsAny<int>()), Times.Never);
                forecastUpdaterMock.Verify(x => x.TriggerUpdate(It.IsAny<int>()), Times.Never);
            }
        }

        [Test]
        public async Task UpdateForecastsForUpperUnitsOfLeafUnit_TeamExists_SaysHowManyForecastsWereAccepted()
        {
            unitReaderMock.Setup(x => x.Exists(UnitId.ForTeam(12))).Returns(true);
            featureWorkMock.Setup(x => x.GetPortfolioIdsForTeam(12)).Returns([1, 2, 3]);

            var subject = CreateSubject();

            var response = await subject.UpdateForecastsForUpperUnitsOfLeafUnit(12, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<AcceptedResult>());

                var acceptedResult = response.Result as AcceptedResult;
                Assert.That(acceptedResult.StatusCode, Is.EqualTo(202));
                Assert.That(acceptedResult.Value, Is.EqualTo(3));
            }
        }

        [Test]
        public async Task UpdateForecastsForUpperUnitsOfLeafUnit_TeamDoesNotExist_ReturnsNotFound()
        {
            unitReaderMock.Setup(x => x.Exists(UnitId.ForTeam(12))).Returns(false);

            var subject = CreateSubject();

            var response = await subject.UpdateForecastsForUpperUnitsOfLeafUnit(12, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = response.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));

                fingerprintStoreMock.Verify(x => x.Invalidate(It.IsAny<IReadOnlyCollection<UnitId>>(), It.IsAny<CancellationToken>()), Times.Never);
                forecastUpdaterMock.Verify(x => x.TriggerImmediateUpdate(It.IsAny<int>()), Times.Never);
                forecastUpdaterMock.Verify(x => x.TriggerUpdate(It.IsAny<int>()), Times.Never);
            }
        }

        [Test]
        public async Task RunManualForecast_TeamExists_RepeatsTheQuestionBesideTheForecast()
        {
            var leafUnit = new Team();
            var target = TestToday.AmbientAsUtcMidnight.AddDays(3).AddHours(14);
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(leafUnit);
            forecastServiceMock.Setup(x => x.When(leafUnit, 42, It.IsAny<ThroughputFilterMode>())).ReturnsAsync(new WhenForecast());
            howManySimulationMock.Setup(x => x.HowMany(It.IsAny<Throughput>(), 3)).Returns(new HowManyForecast());
            forecastThroughputMock
                .Setup(x => x.StatusOf(leafUnit, It.IsAny<ThroughputFilterMode>()))
                .Returns(new ForecastThroughputStatus(new Throughput([]), false, null));

            var result = await CreateSubject().RunManualForecastAsync(12, new ForecastController.ManualForecastInputDto { RemainingItems = 42, TargetDate = target });

            var forecast = (result.Result as OkObjectResult)?.Value as ManualForecastDto;
            Assert.That((forecast?.RemainingItems, forecast?.TargetDate), Is.EqualTo(((int?)42, (DateTime?)target)));
        }

        [Test]
        public async Task RunManualForecast_TeamDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var result = await subject.RunManualForecastAsync(12, new ForecastController.ManualForecastInputDto());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = result.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void RunItemCreationPrediction_TeamExists_RepeatsTheTargetBesideTheForecast()
        {
            var leafUnit = new Team();
            var target = TestToday.AmbientAsUtcMidnight.AddDays(30).AddHours(14);
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(leafUnit);
            howManySimulationMock
                .Setup(x => x.PredictWorkItemCreation(leafUnit, It.IsAny<string[]>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), 30))
                .Returns(new HowManyForecast());

            var result = CreateSubject().RunItemCreationPrediction(12, new ForecastController.ItemCreationPredictionInputDto
            {
                WorkItemTypes = ["Bug", "Task"],
                StartDate = TestToday.AmbientAsUtcMidnight.AddDays(-30),
                EndDate = TestToday.AmbientAsUtcMidnight,
                TargetDate = target,
            });

            var forecast = (result.Result as OkObjectResult)?.Value as ManualForecastDto;
            Assert.That((forecast?.RemainingItems, forecast?.TargetDate), Is.EqualTo(((int?)0, (DateTime?)target)));
        }

        [Test]
        public void RunItemCreationPrediction_TeamDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var result = subject.RunItemCreationPrediction(12, new ForecastController.ItemCreationPredictionInputDto());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = result.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        #region Backtest Tests

        [Test]
        public void RunBacktest_TeamDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var input = new BacktestInputDto
            {
                StartDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-30)),
                EndDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-16)),
                HistoricalStartDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-60)),
                HistoricalEndDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-30)),
            };

            var result = subject.RunBacktest(12, input);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = result.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public void RunBacktest_StartDateNotFarEnoughInPast_ReturnsBadRequest()
        {
            var expectedTeam = new Team { Id = 12, Name = "Test Team" };
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(expectedTeam);

            var subject = CreateSubject();

            var input = new BacktestInputDto
            {
                StartDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-7)), // Only 7 days ago, needs 14
                EndDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight),
                HistoricalStartDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-37)),
                HistoricalEndDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-7)),
            };

            var result = subject.RunBacktest(12, input);

            Assert.That((result.Result as BadRequestObjectResult)?.Value, Is.EqualTo("StartDate must be at least 14 days in the past."));
        }

        [Test]
        public void RunBacktest_EndDateNotFarEnoughAfterStart_ReturnsBadRequest()
        {
            var expectedTeam = new Team { Id = 12, Name = "Test Team" };
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(expectedTeam);

            var subject = CreateSubject();

            var input = new BacktestInputDto
            {
                StartDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-30)),
                EndDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-23)), // Only 7 days after start, needs 14
                HistoricalStartDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-60)),
                HistoricalEndDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-30)),
            };

            var result = subject.RunBacktest(12, input);

            Assert.That((result.Result as BadRequestObjectResult)?.Value, Is.EqualTo("EndDate must be at least 14 days after StartDate."));
        }

        [Test]
        public void RunBacktest_HistoricalEndDateAfterStartDate_ReturnsBadRequest()
        {
            var expectedTeam = new Team { Id = 12, Name = "Test Team" };
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(expectedTeam);

            var subject = CreateSubject();

            var input = new BacktestInputDto
            {
                StartDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-30)),
                EndDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-16)),
                HistoricalStartDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-60)),
                HistoricalEndDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-20)), // After StartDate
            };

            var result = subject.RunBacktest(12, input);

            Assert.That((result.Result as BadRequestObjectResult)?.Value, Is.EqualTo("HistoricalEndDate must not be after StartDate."));
        }

        [Test]
        public void RunBacktest_HistoricalStartDateNotBeforeHistoricalEndDate_ReturnsBadRequest()
        {
            var expectedTeam = new Team { Id = 12, Name = "Test Team" };
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(expectedTeam);

            var subject = CreateSubject();

            var input = new BacktestInputDto
            {
                StartDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-30)),
                EndDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-16)),
                HistoricalStartDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-30)), // Same as HistoricalEndDate
                HistoricalEndDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-30)),
            };

            var result = subject.RunBacktest(12, input);

            Assert.That((result.Result as BadRequestObjectResult)?.Value, Is.EqualTo("HistoricalStartDate must be before HistoricalEndDate."));
        }

        #endregion

        private ForecastController CreateSubject()
        {
            return new ForecastController(
                new ForecastRequests(unitReaderMock.Object, featureWorkMock.Object, fingerprintStoreMock.Object, forecastUpdaterMock.Object),
                new ManualForecasts(forecastServiceMock.Object, howManySimulationMock.Object, forecastThroughputMock.Object, blackoutPeriodServiceMock.Object, TestToday.Clock),
                new NewItemForecasts(howManySimulationMock.Object, TestToday.Clock),
                new Backtests(unitThroughputMock.Object, howManySimulationMock.Object, blackoutPeriodServiceMock.Object, forecastThroughputMock.Object),
                unitReaderMock.Object,
                TestToday.Clock);
        }
    }
}
