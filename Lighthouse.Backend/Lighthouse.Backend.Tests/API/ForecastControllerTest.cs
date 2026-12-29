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
        public async Task UpdateForecast_PortfolioExists_ForgetsWhatWasConfirmedThenForecastsNowAndPromisesOnlyThatItWasAccepted()
        {
            unitReaderMock.Setup(x => x.FindUpperUnit(12)).Returns(new Portfolio { Id = 12 });
            var calls = new List<string>();
            fingerprintStoreMock
                .Setup(x => x.Invalidate(It.IsAny<IReadOnlyCollection<UnitId>>(), It.IsAny<CancellationToken>()))
                .Callback<IReadOnlyCollection<UnitId>, CancellationToken>((units, _) => calls.Add($"forget {string.Join(",", units.Select(unit => unit.Number).Order())}"))
                .Returns(Task.CompletedTask);
            forecastUpdaterMock.Setup(x => x.TriggerImmediateUpdate(It.IsAny<int>())).Callback<int>(id => calls.Add($"trigger {id}"));

            var subject = CreateSubject();

            var response = await subject.UpdateForecastForProject(12, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response, Is.InstanceOf<AcceptedResult>());

                var acceptedResult = response as AcceptedResult;
                Assert.That(acceptedResult.StatusCode, Is.EqualTo(202));

                Assert.That(calls, Is.EqualTo(new List<string> { "forget 12", "trigger 12" }));
                forecastUpdaterMock.Verify(x => x.TriggerUpdate(It.IsAny<int>()), Times.Never);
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
        public async Task UpdateForecastsForUpperUnitsOfLeafUnit_TeamWorksFeaturesOfPortfolios_ForgetsWhatWasConfirmedThenForecastsEachNowAndSaysHowMany()
        {
            unitReaderMock.Setup(x => x.Exists(UnitId.ForTeam(12))).Returns(true);
            featureWorkMock.Setup(x => x.GetPortfolioIdsForTeam(12)).Returns([1, 2, 3]);
            unitReaderMock.Setup(x => x.FindUpperUnit(It.IsIn(1, 2, 3))).Returns<int>(id => new Portfolio { Id = id });
            var calls = new List<string>();
            fingerprintStoreMock
                .Setup(x => x.Invalidate(It.IsAny<IReadOnlyCollection<UnitId>>(), It.IsAny<CancellationToken>()))
                .Callback<IReadOnlyCollection<UnitId>, CancellationToken>((units, _) => calls.Add($"forget {string.Join(",", units.Select(unit => unit.Number).Order())}"))
                .Returns(Task.CompletedTask);
            forecastUpdaterMock.Setup(x => x.TriggerImmediateUpdate(It.IsAny<int>())).Callback<int>(id => calls.Add($"trigger {id}"));

            var subject = CreateSubject();

            var response = await subject.UpdateForecastsForUpperUnitsOfLeafUnit(12, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<AcceptedResult>());

                var acceptedResult = response.Result as AcceptedResult;
                Assert.That(acceptedResult.StatusCode, Is.EqualTo(202));
                Assert.That(acceptedResult.Value, Is.EqualTo(3));

                Assert.That(calls, Is.EqualTo(new List<string> { "forget 1,2,3", "trigger 1", "trigger 2", "trigger 3" }));
                forecastUpdaterMock.Verify(x => x.TriggerUpdate(It.IsAny<int>()), Times.Never);
            }
        }

        [Test]
        public async Task UpdateForecastsForUpperUnitsOfLeafUnit_UpperUnitSitsOnAHigherLevel_ForgetsWhatWasConfirmedForThatUnitOnItsOwnLevel()
        {
            var upperUnit = new Portfolio { Id = 5 };
            upperUnit.PlaceOnUpperLevel(LevelId.FromNumber(3));
            unitReaderMock.Setup(x => x.Exists(UnitId.ForTeam(12))).Returns(true);
            unitReaderMock.Setup(x => x.FindUpperUnit(5)).Returns(upperUnit);
            unitReaderMock.Setup(x => x.FindUpperUnit(6)).Returns((Portfolio?)null);
            featureWorkMock.Setup(x => x.GetPortfolioIdsForTeam(12)).Returns([5, 6]);
            IReadOnlyCollection<UnitId> forgotten = [];
            fingerprintStoreMock
                .Setup(x => x.Invalidate(It.IsAny<IReadOnlyCollection<UnitId>>(), It.IsAny<CancellationToken>()))
                .Callback<IReadOnlyCollection<UnitId>, CancellationToken>((units, _) => forgotten = units)
                .Returns(Task.CompletedTask);

            var subject = CreateSubject();

            await subject.UpdateForecastsForUpperUnitsOfLeafUnit(12, CancellationToken.None);

            Assert.That(forgotten, Is.EqualTo(new[] { new UnitId(LevelId.FromNumber(3), 5) }));
        }

        [Test]
        public async Task UpdateForecastsForUpperUnitsOfLeafUnit_TeamWorksNoFeatureOfAnyPortfolio_SaysNoForecastWasQueued()
        {
            unitReaderMock.Setup(x => x.Exists(UnitId.ForTeam(12))).Returns(true);
            featureWorkMock.Setup(x => x.GetPortfolioIdsForTeam(12)).Returns([]);

            var subject = CreateSubject();

            var response = await subject.UpdateForecastsForUpperUnitsOfLeafUnit(12, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<AcceptedResult>());

                var acceptedResult = response.Result as AcceptedResult;
                Assert.That(acceptedResult.Value, Is.Zero);

                forecastUpdaterMock.Verify(x => x.TriggerImmediateUpdate(It.IsAny<int>()), Times.Never);
                forecastUpdaterMock.Verify(x => x.TriggerUpdate(It.IsAny<int>()), Times.Never);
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
        public async Task RunManualForecast_HasTargetDate_RunsHowManyForecast()
        {
            var expectedTeam = new Team();
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(expectedTeam);

            var forecast = new HowManyForecast();

            howManySimulationMock.Setup(x => x.HowMany(It.IsAny<Throughput>(), 3)).Returns(forecast);
            forecastThroughputMock
                .Setup(x => x.StatusOf(expectedTeam, It.IsAny<ThroughputFilterMode>()))
                .Returns(new ForecastThroughputStatus(new Throughput([]), false, null));

            var subject = CreateSubject();

            var manualForecastInput = new ForecastController.ManualForecastInputDto { TargetDate = TestToday.AmbientAsUtcMidnight.AddDays(3) };
            var result = await subject.RunManualForecastAsync(12, manualForecastInput);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = result.Result as OkObjectResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                var manualForecast = okResult.Value as ManualForecastDto;

                Assert.That(manualForecast.HowManyForecasts, Has.Count.EqualTo(4));
                Assert.That(manualForecast.WhenForecasts, Has.Count.EqualTo(0));
                Assert.That(manualForecast.Likelihood, Is.Null);

                forecastServiceMock.Verify(x => x.When(It.IsAny<Team>(), It.IsAny<int>(), It.IsAny<ThroughputFilterMode>()), Times.Never);
            }
        }

        [Test]
        public async Task RunManualForecast_HasRemainingItems_RunsWhenForecast()
        {
            var expectedTeam = new Team();
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(expectedTeam);
            var forecast = new WhenForecast();

            forecastServiceMock.Setup(x => x.When(expectedTeam, 42, It.IsAny<ThroughputFilterMode>())).Returns(Task.FromResult(forecast));

            var subject = CreateSubject();

            var manualForecastInput = new ForecastController.ManualForecastInputDto { RemainingItems = 42 };
            var result = await subject.RunManualForecastAsync(12, manualForecastInput);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = result.Result as OkObjectResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                var manualForecast = okResult.Value as ManualForecastDto;

                Assert.That(manualForecast.HowManyForecasts, Has.Count.EqualTo(0));
                Assert.That(manualForecast.WhenForecasts, Has.Count.EqualTo(4));
                Assert.That(manualForecast.Likelihood, Is.Null);
            }
        }

        [Test]
        public async Task RunManualForecast_HasRemainingItemsAndTargetDate_IncludesLikelihood()
        {
            var expectedTeam = new Team();
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(expectedTeam);

            var whenForecast = new WhenForecast(new Dictionary<int, int> { { 2, 30 }, { 5, 70 } });
            forecastServiceMock.Setup(x => x.When(expectedTeam, 42, It.IsAny<ThroughputFilterMode>())).Returns(Task.FromResult(whenForecast));
            howManySimulationMock.Setup(x => x.HowMany(It.IsAny<Throughput>(), 3)).Returns(new HowManyForecast());
            forecastThroughputMock
                .Setup(x => x.StatusOf(expectedTeam, It.IsAny<ThroughputFilterMode>()))
                .Returns(new ForecastThroughputStatus(new Throughput([]), false, null));

            var subject = CreateSubject();

            var manualForecastInput = new ForecastController.ManualForecastInputDto { RemainingItems = 42, TargetDate = TestToday.AmbientAsUtcMidnight.AddDays(3) };
            var result = await subject.RunManualForecastAsync(12, manualForecastInput);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = result.Result as OkObjectResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                var manualForecast = okResult.Value as ManualForecastDto;

                Assert.That(manualForecast.HowManyForecasts, Has.Count.EqualTo(4));
                Assert.That(manualForecast.WhenForecasts, Has.Count.EqualTo(4));
                Assert.That(manualForecast.Likelihood, Is.Not.Zero);
            }
        }

        [Test]
        public async Task RunManualForecast_WhenForecastHasNoTrials_ReportsNoLikelihood()
        {
            var expectedTeam = new Team();
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(expectedTeam);

            // A team with no usable throughput produces a forecast with no trials - there is no
            // distribution to read a likelihood off, so the honest answer is none.
            forecastServiceMock.Setup(x => x.When(expectedTeam, 42, It.IsAny<ThroughputFilterMode>())).Returns(Task.FromResult(new WhenForecast()));
            howManySimulationMock.Setup(x => x.HowMany(It.IsAny<Throughput>(), 3)).Returns(new HowManyForecast());
            forecastThroughputMock
                .Setup(x => x.StatusOf(expectedTeam, It.IsAny<ThroughputFilterMode>()))
                .Returns(new ForecastThroughputStatus(new Throughput([]), false, null));

            var subject = CreateSubject();

            var manualForecastInput = new ForecastController.ManualForecastInputDto { RemainingItems = 42, TargetDate = TestToday.AmbientAsUtcMidnight.AddDays(3) };
            var result = await subject.RunManualForecastAsync(12, manualForecastInput);

            var okResult = result.Result as OkObjectResult;
            var manualForecast = okResult.Value as ManualForecastDto;

            Assert.That(manualForecast.Likelihood, Is.Null);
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
        public async Task RunManualForecast_NoRemainingItemsAndNoTargetDate_ReturnsEmptyForecast()
        {
            var expectedTeam = new Team();
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(expectedTeam);

            var subject = CreateSubject();

            var result = await subject.RunManualForecastAsync(12, new ForecastController.ManualForecastInputDto());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = result.Result as OkObjectResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                var manualForecast = okResult.Value as ManualForecastDto;

                Assert.That(manualForecast.HowManyForecasts, Has.Count.EqualTo(0));
                Assert.That(manualForecast.WhenForecasts, Has.Count.EqualTo(0));
                Assert.That(manualForecast.Likelihood, Is.Null);

                forecastServiceMock.Verify(x => x.When(It.IsAny<Team>(), It.IsAny<int>()), Times.Never);
                howManySimulationMock.Verify(x => x.HowMany(It.IsAny<Throughput>(), It.IsAny<int>()), Times.Never);
            }
        }

        [Test]
        public void RunItemCreationPrediction_TeamExists_ReturnsPredictionForecast()
        {
            var subject = CreateSubject();

            var expectedTeam = new Team();
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(expectedTeam);

            var itemCreationPredictionInput = new ForecastController.ItemCreationPredictionInputDto
            {
                WorkItemTypes = ["Bug", "Task"],
                StartDate = TestToday.AmbientAsUtcMidnight.AddDays(-1),
                EndDate = TestToday.AmbientAsUtcMidnight.AddDays(30),
                TargetDate = TestToday.AmbientAsUtcMidnight.AddDays(30),
            };

            var simulationResult = new Dictionary<int, int>
            {
                {9, 1 },
                {3, 1 },
                {7, 2 },
                {5, 4 },
                {4, 2 },
                {6, 4 },
                {2, 1 },
                {8, 2 },
                {0, 17 },
                {1, 5 },
            };

            var expectedForecast = new HowManyForecast(simulationResult, 1, TestToday.FrozenNow.UtcDateTime);

            howManySimulationMock.Setup(x => x.PredictWorkItemCreation(expectedTeam, itemCreationPredictionInput.WorkItemTypes, itemCreationPredictionInput.StartDate, itemCreationPredictionInput.EndDate, 30))
                .Returns(expectedForecast);

            var result = subject.RunItemCreationPrediction(12, itemCreationPredictionInput);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = result.Result as OkObjectResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                var prediction = okResult.Value as ManualForecastDto;

                Assert.That(prediction.WhenForecasts, Has.Count.EqualTo(0));
                Assert.That(prediction.Likelihood, Is.Null);

                var forecasts = prediction.HowManyForecasts;
                Assert.That(forecasts, Has.Count.EqualTo(4));
                Assert.That(forecasts[0].Value, Is.GreaterThan(forecasts[1].Value));
                Assert.That(forecasts[1].Value, Is.GreaterThan(forecasts[2].Value));
                Assert.That(forecasts[2].Value, Is.GreaterThan(forecasts[3].Value));

                Assert.That(forecasts[0].Probability, Is.EqualTo(95));
                Assert.That(forecasts[1].Probability, Is.EqualTo(85));
                Assert.That(forecasts[2].Probability, Is.EqualTo(70));
                Assert.That(forecasts[3].Probability, Is.EqualTo(50));
            }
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

            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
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

            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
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

            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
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

            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [TestCase(null, ThroughputFilterMode.RespectTeamSetting)]
        [TestCase(true, ThroughputFilterMode.ApplyFilter)]
        [TestCase(false, ThroughputFilterMode.SkipFilter)]
        public void RunBacktest_ReadsTheHistoryAndTheScoredPeriodWithTheModeTheRequestLeadsTo(bool? applyFilterOverride, ThroughputFilterMode expected)
        {
            var leafUnit = new Team { Id = 12, Name = "Test Team" };
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(leafUnit);
            var finished = RunChartDataGenerator.GenerateThroughput([2, 1, 3]);
            unitThroughputMock.Setup(x => x.WithoutBlackoutDays(leafUnit, It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<ThroughputFilterMode>())).Returns(finished);
            unitThroughputMock.Setup(x => x.Of(leafUnit, It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<ThroughputFilterMode>())).Returns(finished);
            forecastThroughputMock.Setup(x => x.StatusOf(leafUnit, expected)).Returns(new ForecastThroughputStatus(finished, false, null));
            howManySimulationMock.Setup(x => x.HowMany(finished, It.IsAny<int>())).Returns(new HowManyForecast());
            var startDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-60));

            CreateSubject().RunBacktest(12, new BacktestInputDto
            {
                StartDate = startDate,
                EndDate = startDate.AddDays(30),
                HistoricalStartDate = startDate.AddDays(-30),
                HistoricalEndDate = startDate,
                ApplyFilterOverride = applyFilterOverride,
            });

            var reads = unitThroughputMock.Invocations.Select(read => (read.Method.Name, Mode: (ThroughputFilterMode)read.Arguments[3]!));
            Assert.That(reads, Is.EquivalentTo(new[] { (nameof(IUnitThroughput.WithoutBlackoutDays), expected), (nameof(IUnitThroughput.Of), expected) }));
        }

        [Test]
        public void RunBacktest_ValidInput_ReturnsBacktestResult()
        {
            var expectedTeam = new Team { Id = 12, Name = "Test Team" };
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(expectedTeam);

            var startDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-60));
            var endDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-30));
            var historicalStartDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-90));
            var historicalEndDate = startDate;
            var forecastDays = endDate.DayNumber - startDate.DayNumber;

            var historicalThroughput = RunChartDataGenerator.GenerateThroughput([2, 1, 3]);
            unitThroughputMock.Setup(x => x.WithoutBlackoutDays(
                expectedTeam,
                historicalStartDate.ToDateTime(TimeOnly.MinValue),
                historicalEndDate.ToDateTime(TimeOnly.MinValue),
                ThroughputFilterMode.RespectTeamSetting))
                .Returns(historicalThroughput);

            forecastThroughputMock
                .Setup(x => x.StatusOf(expectedTeam, ThroughputFilterMode.RespectTeamSetting))
                .Returns(new ForecastThroughputStatus(historicalThroughput, false, null));

            var actualThroughput = RunChartDataGenerator.GenerateThroughput([2, 3, 1]);
            unitThroughputMock.Setup(x => x.Of(
                expectedTeam,
                startDate.ToDateTime(TimeOnly.MinValue),
                endDate.ToDateTime(TimeOnly.MinValue),
                ThroughputFilterMode.RespectTeamSetting))
                .Returns(actualThroughput);

            var howManyForecast = new HowManyForecast();
            howManySimulationMock.Setup(x => x.HowMany(historicalThroughput, forecastDays))
                .Returns(howManyForecast);

            var subject = CreateSubject();

            var input = new BacktestInputDto
            {
                StartDate = startDate,
                EndDate = endDate,
                HistoricalStartDate = historicalStartDate,
                HistoricalEndDate = historicalEndDate,
            };

            var result = subject.RunBacktest(12, input);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = result.Result as OkObjectResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                var backtestResult = okResult.Value as BacktestResultDto;
                Assert.That(backtestResult, Is.Not.Null);
                Assert.That(backtestResult.StartDate, Is.EqualTo(startDate));
                Assert.That(backtestResult.EndDate, Is.EqualTo(endDate));
                Assert.That(backtestResult.HistoricalStartDate, Is.EqualTo(historicalStartDate));
                Assert.That(backtestResult.HistoricalEndDate, Is.EqualTo(historicalEndDate));
                Assert.That(backtestResult.Percentiles, Has.Count.EqualTo(4));
                Assert.That(backtestResult.ActualThroughput, Is.EqualTo(actualThroughput.Total));
            }
        }

        [Test]
        public void RunBacktest_RecurringRuleDayInForecastWindow_ReducesForecastDaysIdenticallyToOneOffPeriod()
        {
            var expectedTeam = new Team { Id = 12, Name = "Test Team" };
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(expectedTeam);

            var startDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-60));
            var endDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-30));
            var historicalStartDate = DateOnly.FromDateTime(TestToday.AmbientAsUtcMidnight.AddDays(-90));
            var historicalEndDate = startDate;
            var calendarSpan = endDate.DayNumber - startDate.DayNumber;

            var historicalThroughput = RunChartDataGenerator.GenerateThroughput([2, 1, 3]);
            unitThroughputMock.Setup(x => x.WithoutBlackoutDays(
                expectedTeam,
                historicalStartDate.ToDateTime(TimeOnly.MinValue),
                historicalEndDate.ToDateTime(TimeOnly.MinValue),
                ThroughputFilterMode.RespectTeamSetting))
                .Returns(historicalThroughput);
            forecastThroughputMock
                .Setup(x => x.StatusOf(expectedTeam, ThroughputFilterMode.RespectTeamSetting))
                .Returns(new ForecastThroughputStatus(historicalThroughput, false, null));
            unitThroughputMock.Setup(x => x.Of(
                expectedTeam,
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                ThroughputFilterMode.RespectTeamSetting))
                .Returns(RunChartDataGenerator.GenerateThroughput([2, 3, 1]));

            var recurringDay = startDate.AddDays(5);
            var materializedRecurringDay = new BlackoutPeriod(recurringDay, recurringDay, string.Empty) { Id = 0 };
            blackoutPeriodServiceMock.Setup(s => s.GetEffectiveBlackoutDays(
                startDate.ToDateTime(TimeOnly.MinValue),
                endDate.ToDateTime(TimeOnly.MinValue)))
                .Returns(new[] { materializedRecurringDay });

            int? forecastDaysSeen = null;
            howManySimulationMock.Setup(x => x.HowMany(historicalThroughput, It.IsAny<int>()))
                .Callback((Throughput _, int days) => forecastDaysSeen = days)
                .Returns(new HowManyForecast());

            var subject = CreateSubject();

            var input = new BacktestInputDto
            {
                StartDate = startDate,
                EndDate = endDate,
                HistoricalStartDate = historicalStartDate,
                HistoricalEndDate = historicalEndDate,
            };

            var result = subject.RunBacktest(12, input);

            var equivalentOneOff = new[] { materializedRecurringDay }.ToList().CountWorkingDays(
                startDate.ToDateTime(TimeOnly.MinValue),
                endDate.ToDateTime(TimeOnly.MinValue));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                Assert.That(forecastDaysSeen, Is.EqualTo(calendarSpan - 1), "the recurring-rule day must be excluded from the backtest forecast window");
                Assert.That(forecastDaysSeen, Is.EqualTo(equivalentOneOff), "a recurring-rule day must reduce the forecast window identically to an equivalent one-off period");
            }
        }

        #endregion

        [Test]
        public async Task RunManualForecast_TeamHasInsufficientData_DtoFlagsInsufficientData()
        {
            var expectedTeam = new Team();
            unitReaderMock.Setup(x => x.FindTeam(12)).Returns(expectedTeam);

            howManySimulationMock.Setup(x => x.HowMany(It.IsAny<Throughput>(), It.IsAny<int>()))
                .Returns(new HowManyForecast());
            forecastThroughputMock
                .Setup(x => x.StatusOf(expectedTeam, It.IsAny<ThroughputFilterMode>()))
                .Returns(new ForecastThroughputStatus(new Throughput([]), false, null, HasSufficientData: false));

            var subject = CreateSubject();

            var input = new ForecastController.ManualForecastInputDto { TargetDate = TestToday.AmbientAsUtcMidnight.AddDays(3) };
            var result = await subject.RunManualForecastAsync(12, input);

            var okResult = result.Result as OkObjectResult;
            var manualForecast = okResult?.Value as ManualForecastDto;
            Assert.That(manualForecast?.HasSufficientData, Is.False);
        }

        private ForecastController CreateSubject()
        {
            return new ForecastController(
                forecastUpdaterMock.Object,
                new ManualForecasts(forecastServiceMock.Object, howManySimulationMock.Object, forecastThroughputMock.Object, blackoutPeriodServiceMock.Object, TestToday.Clock),
                new NewItemForecasts(howManySimulationMock.Object, TestToday.Clock),
                howManySimulationMock.Object,
                unitReaderMock.Object,
                featureWorkMock.Object,
                unitThroughputMock.Object,
                blackoutPeriodServiceMock.Object,
                TestToday.Clock,
                fingerprintStoreMock.Object,
                forecastThroughputMock.Object);
        }
    }
}
