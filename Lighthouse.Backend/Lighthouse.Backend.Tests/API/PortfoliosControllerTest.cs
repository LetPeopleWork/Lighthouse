using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Security.Claims;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.Tests.API
{
    public class PortfoliosControllerTest
    {
        private readonly List<Feature> arrangedFeatures = [];

        // Each arranged Feature gets an id of its own, as a stored one has, so the walk below items reads each once.
        private void Hold(Portfolio portfolio, Feature feature)
        {
            if (feature.Id == 0)
            {
                feature.Id = arrangedFeatures.Count + 1000;
            }

            feature.IsHeldBy(portfolio);
            arrangedFeatures.Add(feature);
        }

        private List<Feature> FeaturesHeldBy(int portfolioId) => [.. arrangedFeatures.Where(feature => feature.UpperUnits.Exists(owner => owner.Id == portfolioId))];

        private Mock<IPortfolioRepository> portfolioRepoMock;
        private Mock<IUnitReader> unitReaderMock;

        private Mock<IUnitRefresh> unitRefreshMock;

        private Mock<IWorkTrackingConnectorFactory> workTrackingConnectorFactoryMock;

        private Mock<IConnectionReader> connectionReaderMock;
        private Mock<ITerminologyService> terminologyServiceMock;
        private Mock<IBlockedItemService> blockedItemServiceMock;
        private Mock<IRbacAdministrationService> rbacAdministrationServiceMock;
        private Mock<IUnitLifecycle> unitLifecycleMock;
        private Mock<IForecastInputFingerprintStore> fingerprintStoreMock = null!;
        private Mock<IDefaultSizeGuessStore> defaultSizeGuessStoreMock = null!;


        [SetUp]
        public void Setup()
        {
            arrangedFeatures.Clear();

            fingerprintStoreMock = new Mock<IForecastInputFingerprintStore>();
            defaultSizeGuessStoreMock = new Mock<IDefaultSizeGuessStore>();
            defaultSizeGuessStoreMock.Setup(x => x.All(It.IsAny<CancellationToken>())).ReturnsAsync(new Lighthouse.Backend.Tests.TestDoubles.EveryPortfolioHoldsTheDefaults());
            defaultSizeGuessStoreMock.Setup(x => x.For(It.IsAny<UnitId>(), It.IsAny<CancellationToken>())).ReturnsAsync(Lighthouse.Backend.Tests.TestDoubles.SizeGuessFromTheColumns.ColumnsOf(new Portfolio()));
            portfolioRepoMock = new Mock<IPortfolioRepository>();
            unitReaderMock = new Mock<IUnitReader>();
            unitReaderMock.Setup(reader => reader.NamesOf(It.IsAny<IReadOnlyCollection<int>>())).Returns(UnitNames.None);
            unitRefreshMock = new Mock<IUnitRefresh>();
            workTrackingConnectorFactoryMock = new Mock<IWorkTrackingConnectorFactory>();
            connectionReaderMock = new Mock<IConnectionReader>();
            terminologyServiceMock = new Mock<ITerminologyService>();
            blockedItemServiceMock = new Mock<IBlockedItemService>();
            blockedItemServiceMock
                .Setup(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<Unit>(), It.IsAny<WorkTrackingSystemConnection>()))
                .Returns(true);
            rbacAdministrationServiceMock = new Mock<IRbacAdministrationService>();
            unitLifecycleMock = new Mock<IUnitLifecycle>();
            unitLifecycleMock
                .Setup(x => x.CreateUpperUnit(LevelId.Portfolio, It.IsAny<Unit>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((LevelId _, Unit upperUnit, CancellationToken _) => new UnitSaveOutcome.UnitSaved(UnitId.ForPortfolio(upperUnit.Id)));
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => ids.Distinct().ToArray());
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => ids.Distinct().ToArray());
        }

        [Test]
        public async Task GetPortfolios_ReturnsAllPortfoliosFromRepository()
        {
            var testPortfolios = GetTestPortfolios();
            portfolioRepoMock.Setup(x => x.AllWithoutForecasts()).Returns(testPortfolios);

            var subject = CreateSubject();

            var result = (await subject.GetPortfolios()).ToList();

            Assert.That(result, Has.Count.EqualTo(testPortfolios.Count));
        }

        [Test]
        public async Task UpdateAllPortfolioData_ForgetsWhatWasConfirmedForEveryPortfolioThenTriggersUpdateOfAllPortfolios()
        {
            var testPortfolios = GetTestPortfolios();

            unitReaderMock.Setup(x => x.AllPortfolios()).Returns(testPortfolios);
            foreach (var portfolio in testPortfolios)
            {
                unitReaderMock.Setup(x => x.FindUpperUnit(portfolio.Id)).Returns(portfolio);
            }

            var calls = new List<string>();
            fingerprintStoreMock
                .Setup(x => x.Invalidate(It.IsAny<IReadOnlyCollection<UnitId>>(), It.IsAny<CancellationToken>()))
                .Callback<IReadOnlyCollection<UnitId>, CancellationToken>((units, _) => calls.Add($"forget {string.Join(",", units.Select(unit => unit.Number).Order())}"))
                .Returns(Task.CompletedTask);
            unitRefreshMock.Setup(x => x.TriggerUpdate(It.IsAny<UnitId>())).Callback<UnitId>(unit => calls.Add($"trigger {unit.Number}"));

            var subject = CreateSubject();

            var response = await subject.UpdateAllPortfolios(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response, Is.InstanceOf<OkResult>());
                var okResult = response as OkResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                var expectedCalls = new[] { $"forget {string.Join(",", testPortfolios.Select(p => p.Id).Order())}" }
                    .Concat(testPortfolios.Select(p => $"trigger {p.Id}"));
                Assert.That(calls, Is.EqualTo(expectedCalls));
            }
        }

        [Test]
        public async Task CreatePortfolio_GivenNewPortfolioSettings_CreatesPortfolioAsync()
        {
            var newPortfolioSetting = new PortfolioSettingDto
            {
                Name = "New Portfolio",
                WorkItemTypes = ["Bug", "Feature"],
                DataRetrievalValue = "SELECT * FROM WorkItems",
                DefaultAmountOfWorkItemsPerFeature = 5,
                WorkTrackingSystemConnectionId = 101,
                ToDoStates = ["To Do "],
                DoingStates = [" In Progress"],
                DoneStates = ["Done"],
                ServiceLevelExpectationProbability = 90,
                ServiceLevelExpectationRange = 10,
                SystemWIPLimit = 7,
                BlockedRuleSetJson = "{\"version\":1,\"mode\":\"or\",\"conditions\":[{\"fieldKey\":\"feature.state\",\"operator\":\"equals\",\"value\":\"Blocked\"},{\"fieldKey\":\"feature.tags\",\"operator\":\"contains\",\"value\":\"Waiting\"},{\"fieldKey\":\"feature.tags\",\"operator\":\"contains\",\"value\":\"Customer Input\"}]}",
            };

            var subject = CreateSubject();

            var result = await subject.CreatePortfolio(newPortfolioSetting);

            unitLifecycleMock.Verify(x => x.CreateUpperUnit(LevelId.Portfolio, It.IsAny<Unit>(), It.IsAny<CancellationToken>()), Times.Once);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okObjectResult = result.Result as OkObjectResult;
                Assert.That(okObjectResult.StatusCode, Is.EqualTo(200));

                Assert.That(okObjectResult.Value, Is.InstanceOf<PortfolioSettingDto>());
                var portfolioSettingDto = okObjectResult.Value as PortfolioSettingDto;

                Assert.That(portfolioSettingDto.Name, Is.EqualTo(newPortfolioSetting.Name));
                Assert.That(portfolioSettingDto.WorkItemTypes, Is.EqualTo(newPortfolioSetting.WorkItemTypes));

                Assert.That(portfolioSettingDto.DataRetrievalValue, Is.EqualTo(newPortfolioSetting.DataRetrievalValue));
                Assert.That(portfolioSettingDto.DefaultAmountOfWorkItemsPerFeature, Is.EqualTo(newPortfolioSetting.DefaultAmountOfWorkItemsPerFeature));
                Assert.That(portfolioSettingDto.WorkTrackingSystemConnectionId, Is.EqualTo(newPortfolioSetting.WorkTrackingSystemConnectionId));

                Assert.That(portfolioSettingDto.ToDoStates, Contains.Item("To Do"));
                Assert.That(portfolioSettingDto.DoingStates, Contains.Item("In Progress"));
                Assert.That(portfolioSettingDto.DoneStates, Contains.Item("Done"));

                Assert.That(portfolioSettingDto.ServiceLevelExpectationProbability, Is.EqualTo(newPortfolioSetting.ServiceLevelExpectationProbability));
                Assert.That(portfolioSettingDto.ServiceLevelExpectationRange, Is.EqualTo(newPortfolioSetting.ServiceLevelExpectationRange));

                Assert.That(portfolioSettingDto.SystemWIPLimit, Is.EqualTo(newPortfolioSetting.SystemWIPLimit));

                Assert.That(portfolioSettingDto.BlockedRuleSetJson, Does.Contain("Blocked"));
                Assert.That(portfolioSettingDto.BlockedRuleSetJson, Does.Contain("Waiting"));
                Assert.That(portfolioSettingDto.BlockedRuleSetJson, Does.Contain("Customer Input"));
            }
        }

        [Test]
        public async Task CreatePortfolio_StagesTheRequestedSizeGuessForThePortfolioItCreates()
        {
            var request = new PortfolioSettingDto
            {
                Name = "New Portfolio",
                WorkTrackingSystemConnectionId = 101,
                DefaultAmountOfWorkItemsPerFeature = 6,
                UsePercentileToCalculateDefaultAmountOfWorkItems = true,
                PercentileHistoryInDays = 50,
                DefaultWorkItemPercentile = 85,
                OverrideRealChildCountStates = ["Ready"],
            };
            Portfolio? created = null;
            unitLifecycleMock
                .Setup(x => x.CreateUpperUnit(LevelId.Portfolio, It.IsAny<Unit>(), It.IsAny<CancellationToken>()))
                .Callback((LevelId _, Unit upperUnit, CancellationToken _) => created = (Portfolio)upperUnit)
                .ReturnsAsync((LevelId _, Unit upperUnit, CancellationToken _) => new UnitSaveOutcome.UnitSaved(UnitId.ForPortfolio(upperUnit.Id)));

            await CreateSubject().CreatePortfolio(request);

            defaultSizeGuessStoreMock.Verify(x => x.StageForNewPortfolio(
                It.Is<Portfolio>(portfolio => portfolio == created),
                It.Is<DefaultSizeGuessValues>(guess => guess.DefaultAmountOfWorkItemsPerFeature == 6
                    && guess.UsePercentileToCalculateDefaultAmountOfWorkItems
                    && guess.PercentileHistoryInDays == 50
                    && guess.DefaultWorkItemPercentile == 85
                    && guess.OverrideRealChildCountStates.Count == 1 && guess.OverrideRealChildCountStates[0] == "Ready"),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task CreatePortfolio_ASizeGuessThatIsSentWinsOverWhatTheConnectionStartsWith()
        {
            connectionReaderMock.Setup(x => x.Find(101)).Returns(new WorkTrackingSystemConnection { Id = 101, SizeEstimateFieldForPortfolios = 7 });
            var request = new PortfolioSettingDto { Name = "New Portfolio", WorkTrackingSystemConnectionId = 101, InfersDefaultFeatureSize = false };

            await CreateSubject().CreatePortfolio(request);

            defaultSizeGuessStoreMock.Verify(x => x.StageForNewPortfolio(
                It.IsAny<Portfolio>(),
                It.Is<DefaultSizeGuessValues>(guess => !guess.InfersDefaultFeatureSize),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task CreatePortfolio_MakesTheCreatorAnAdminOfTheNewPortfolio()
        {
            var newPortfolioSetting = new PortfolioSettingDto { Name = "New Portfolio", WorkTrackingSystemConnectionId = 101 };

            await CreateSubject().CreatePortfolio(newPortfolioSetting);

            rbacAdministrationServiceMock.Verify(
                service => service.EnsureCreatorPortfolioAdminAsync(It.IsAny<System.Security.Claims.ClaimsPrincipal>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
                Times.Once,
                "Whoever creates a Portfolio must become its admin, or they lose access to what they just made.");
        }

        [Test]
        public async Task CreatePortfolio_BaselineShorterThan14Days_ReturnsBadRequest()
        {
            var newPortfolioSetting = new PortfolioSettingDto
            {
                Name = "New Portfolio",
                ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-10),
                ProcessBehaviourChartBaselineEndDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-1),
                WorkTrackingSystemConnectionId = 1
            };

            var subject = CreateSubject();
            var result = await subject.CreatePortfolio(newPortfolioSetting);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                var badRequest = result.Result as BadRequestObjectResult;
                Assert.That(badRequest.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public async Task CreatePortfolio_BaselineEndInFuture_ReturnsBadRequest()
        {
            var newPortfolioSetting = new PortfolioSettingDto
            {
                Name = "New Portfolio",
                ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-30),
                ProcessBehaviourChartBaselineEndDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(5),
                WorkTrackingSystemConnectionId = 1
            };

            var subject = CreateSubject();
            var result = await subject.CreatePortfolio(newPortfolioSetting);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                var badRequest = result.Result as BadRequestObjectResult;
                Assert.That(badRequest.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public async Task CreatePortfolio_ValidBaseline_ReturnsOk()
        {
            var newPortfolioSetting = new PortfolioSettingDto
            {
                Name = "New Portfolio",
                ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-30),
                ProcessBehaviourChartBaselineEndDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-1),
                DoneItemsCutoffDays = 180,
                WorkTrackingSystemConnectionId = 1
            };

            var subject = CreateSubject();
            var result = await subject.CreatePortfolio(newPortfolioSetting);

            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        }

        [Test]
        public async Task ValidatePortfolioSettings_GivenValidPortfolioSettings_ReturnsOkResultFromWorkItemService()
        {
            var workTrackingSystemConnection = new WorkTrackingSystemConnection { Id = 1886, WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var portfolioSettingDto = new PortfolioSettingDto { WorkTrackingSystemConnectionId = 1886 };
            var expectedResult = ConnectionValidationResult.Success();

            var workTrackingConnectorServiceMock = new Mock<IWorkTrackingConnector>();
            connectionReaderMock.Setup(x => x.Find(1886)).Returns(workTrackingSystemConnection);
            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(workTrackingSystemConnection.WorkTrackingSystem)).Returns(workTrackingConnectorServiceMock.Object);
            workTrackingConnectorServiceMock.Setup(x => x.ValidatePortfolioSettings(It.IsAny<PortfolioOnItsConnection>())).ReturnsAsync(expectedResult);

            var subject = CreateSubject();

            var response = await subject.ValidatePortfolioSettings(portfolioSettingDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<OkObjectResult>());

                var okObjectResult = response.Result as OkObjectResult;
                Assert.That(okObjectResult.StatusCode, Is.EqualTo(200));

                var value = okObjectResult.Value as ConnectionValidationResult;
                Assert.That(value, Is.Not.Null);
                Assert.That(value!.IsValid, Is.True);
            }
        }

        [Test]
        public async Task ValidatePortfolioSettings_GivenInvalidPortfolioSettings_ReturnsBadRequestResultFromWorkItemService()
        {
            var workTrackingSystemConnection = new WorkTrackingSystemConnection { Id = 1886, WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var portfolioSettingDto = new PortfolioSettingDto { WorkTrackingSystemConnectionId = 1886 };
            var expectedResult = ConnectionValidationResult.Failure("no_features_found", "No features found.", "Check query.");

            var workTrackingConnectorServiceMock = new Mock<IWorkTrackingConnector>();
            connectionReaderMock.Setup(x => x.Find(1886)).Returns(workTrackingSystemConnection);
            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(workTrackingSystemConnection.WorkTrackingSystem)).Returns(workTrackingConnectorServiceMock.Object);
            workTrackingConnectorServiceMock.Setup(x => x.ValidatePortfolioSettings(It.IsAny<PortfolioOnItsConnection>())).ReturnsAsync(expectedResult);

            var subject = CreateSubject();

            var response = await subject.ValidatePortfolioSettings(portfolioSettingDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestObjectResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestObjectResult!.StatusCode, Is.EqualTo(400));

                var value = badRequestObjectResult.Value as ConnectionValidationResult;
                Assert.That(value, Is.Not.Null);
                Assert.That(value!.IsValid, Is.False);
                Assert.That(value.Code, Is.EqualTo("no_features_found"));
            }
        }

        [Test]
        public async Task ValidatePortfolioSettings_AsksTheTrackerToValidateAPortfolioCarryingThePostedSettings()
        {
            var workTrackingSystemConnection = new WorkTrackingSystemConnection { Id = 1886, WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var portfolioSettingDto = new PortfolioSettingDto
            {
                WorkTrackingSystemConnectionId = 1886,
                Name = "Posted Portfolio",
                WorkItemTypes = ["Epic"],
                DataRetrievalValue = "SELECT 1"
            };

            var connectorMock = new Mock<IWorkTrackingConnector>();
            Portfolio? validated = null;
            connectionReaderMock.Setup(x => x.Find(1886)).Returns(workTrackingSystemConnection);
            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(workTrackingSystemConnection.WorkTrackingSystem)).Returns(connectorMock.Object);
            connectorMock
                .Setup(x => x.ValidatePortfolioSettings(It.IsAny<PortfolioOnItsConnection>()))
                .Callback((PortfolioOnItsConnection portfolio) => validated = portfolio.Portfolio)
                .ReturnsAsync(ConnectionValidationResult.Success());

            await CreateSubject().ValidatePortfolioSettings(portfolioSettingDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(validated!.Name, Is.EqualTo("Posted Portfolio"));
                Assert.That(validated.WorkItemTypes, Is.EqualTo(portfolioSettingDto.WorkItemTypes));
                Assert.That(validated.DataRetrievalValue, Is.EqualTo("SELECT 1"));
            }
        }

        [Test]
        public async Task ValidatePortfolioSettings_NamingASourceThisVersionDoesNotKnow_IsRefusedWithoutAskingTheTracker()
        {
            var workTrackingSystemConnection = new WorkTrackingSystemConnection { Id = 1886, WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var portfolioSettingDto = new PortfolioSettingDto { WorkTrackingSystemConnectionId = 1886, SizeEstimateSource = (SettingSource)99 };
            var workTrackingConnectorServiceMock = new Mock<IWorkTrackingConnector>();
            connectionReaderMock.Setup(x => x.Find(1886)).Returns(workTrackingSystemConnection);
            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(workTrackingSystemConnection.WorkTrackingSystem)).Returns(workTrackingConnectorServiceMock.Object);

            var response = await CreateSubject().AnsweringWithProblemDetails().ValidatePortfolioSettings(portfolioSettingDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((response.Result as ObjectResult)?.StatusCode, Is.EqualTo(400));
                Assert.That(response.Result.TheProblem()?.Extensions["code"], Is.EqualTo("portfolio-setting-source-unknown"));
            }

            workTrackingConnectorServiceMock.Verify(x => x.ValidatePortfolioSettings(It.IsAny<PortfolioOnItsConnection>()), Times.Never);
        }

        [Test]
        public async Task ValidatePortfolioSettings_WorkTrackingSystemNotFound_ReturnsNotFound()
        {
            var portfolioSettingDto = new PortfolioSettingDto { WorkTrackingSystemConnectionId = 1886 };

            connectionReaderMock.Setup(x => x.Find(1886)).Returns((WorkTrackingSystemConnection)null);

            var subject = CreateSubject();

            var response = await subject.ValidatePortfolioSettings(portfolioSettingDto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundObjectResult = response.Result as NotFoundResult;
                Assert.That(notFoundObjectResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public async Task CreatePortfolio_InvalidStateMappings_ReturnsBadRequest()
        {
            var dto = new PortfolioSettingDto
            {
                WorkTrackingSystemConnectionId = 1,
                StateMappings =
                [
                    new StateMappingDto { Name = "", States = ["Active"] }
                ]
            };

            var subject = CreateSubject();
            var result = await RefusalFilterTestHelper.AnsweredThroughTheRefusalFilter(() => subject.CreatePortfolio(dto));

            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public async Task GetPortfolios_WhenRbacIsEnabled_FiltersToReadablePortfolios()
        {
            var firstPortfolio = new Portfolio { Id = 12, Name = "Visible" };
            var secondPortfolio = new Portfolio { Id = 42, Name = "Hidden" };

            portfolioRepoMock.Setup(x => x.AllWithoutForecasts()).Returns([firstPortfolio, secondPortfolio]);

            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([firstPortfolio.Id]);

            var subject = CreateSubject();

            var result = (await subject.GetPortfolios()).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Has.Count.EqualTo(1));
                Assert.That(result[0].Id, Is.EqualTo(firstPortfolio.Id));
                Assert.That(result[0].Name, Is.EqualTo(firstPortfolio.Name));
            }
        }

        [Test]
        public async Task GetPortfolios_WhenSomeLinkedTeamsAreUnreadable_FiltersInvolvedTeams()
        {
            var visibleTeam = new Team { Id = 1, Name = "Visible Team" };
            var hiddenTeam = new Team { Id = 2, Name = "Hidden Team" };
            var portfolio = new Portfolio { Id = 42, Name = "Portfolio" };
            Hold(portfolio, new Feature(visibleTeam, 3));
            Hold(portfolio, new Feature(hiddenTeam, 5));

            unitReaderMock.Setup(reader => reader.NamesOf(It.IsAny<IReadOnlyCollection<int>>())).Returns((IReadOnlyCollection<int> ids) => NamesOfTheTeams.Of(new[] { visibleTeam, hiddenTeam }.Where(team => ids.Contains(team.Id))));
            portfolioRepoMock.Setup(x => x.AllWithoutForecasts()).Returns([portfolio]);
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([visibleTeam.Id]);

            var subject = CreateSubject();
            var result = (await subject.GetPortfolios()).Single();

            Assert.That(result.InvolvedTeams.Select(t => t.Id), Is.EqualTo(new[] { visibleTeam.Id }));
        }

        [Test]
        public void UpdateAllPortfolios_HasSystemAdminRbacGuardAttribute()
        {
            var method = typeof(PortfoliosController).GetMethod(nameof(PortfoliosController.UpdateAllPortfolios));
            var attribute = method?
                .GetCustomAttributes(typeof(RbacGuardAttribute), inherit: true)
                .Cast<RbacGuardAttribute>()
                .SingleOrDefault();

            Assert.That(attribute, Is.Not.Null);
            Assert.That(attribute!.Requirement, Is.EqualTo(RbacGuardRequirement.SystemAdmin));
        }

        [Test]
        public async Task CreatePortfolio_OwningAParentOverrideFieldItsConnectionDoesNotHave_IsRefusedAndNothingIsCreated()
        {
            var connection = new WorkTrackingSystemConnection { Id = 1, Name = "Jira" };
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 5, DisplayName = "Caused by", Reference = "customfield_10500" });
            connectionReaderMock.Setup(x => x.Find(1)).Returns(connection);
            var dto = new PortfolioSettingDto { Name = "New Portfolio", DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = 1, ParentOverrideAdditionalFieldDefinitionId = 9 };

            var result = await CreateSubject().AnsweringWithProblemDetails().CreatePortfolio(dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((result.Result as ObjectResult)?.StatusCode, Is.EqualTo(400));
                Assert.That(result.Result.TheProblem()?.Extensions["code"], Is.EqualTo("portfolio-field-not-on-connection"));
            }

            unitLifecycleMock.Verify(x => x.CreateUpperUnit(LevelId.Portfolio, It.IsAny<Unit>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task CreatePortfolio_NamingAParentOverrideSourceThisVersionDoesNotKnow_IsRefusedAndNothingIsCreated()
        {
            var dto = new PortfolioSettingDto { Name = "New Portfolio", DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = 1, ParentOverrideSource = (SettingSource)7 };

            var result = await CreateSubject().AnsweringWithProblemDetails().CreatePortfolio(dto);

            Assert.That(result.Result.TheProblem()?.Extensions["code"], Is.EqualTo("portfolio-setting-source-unknown"));
            unitLifecycleMock.Verify(x => x.CreateUpperUnit(LevelId.Portfolio, It.IsAny<Unit>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task CreatePortfolio_CopiedFromAFollowerWithoutItsSource_FollowsTheDefault()
        {
            connectionReaderMock.Setup(x => x.Find(1)).Returns(new WorkTrackingSystemConnection { Id = 1, Name = "Jira", ParentOverrideForPortfolios = 5 });
            var dto = new PortfolioSettingDto { Name = "New Portfolio", DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = 1, ParentOverrideAdditionalFieldDefinitionId = 5 };

            var result = await CreateSubject().CreatePortfolio(dto);

            var created = (result.Result as OkObjectResult)?.Value as PortfolioSettingDto;
            Assert.That(created?.ParentOverrideSource, Is.EqualTo(SettingSource.ConnectionDefault));
        }

        private PortfoliosController CreateSubject()
        {
            return new PortfoliosController(new UnitsController(null!, new UpperUnitCollectionEndpoints(
                portfolioRepoMock.Object,
                unitReaderMock.Object,
                unitRefreshMock.Object,
                workTrackingConnectorFactoryMock.Object,
                connectionReaderMock.Object,
                rbacAdministrationServiceMock.Object,
                FeatureOrderingTestHelper.FollowingTheTracker(),
                unitLifecycleMock.Object,
                Mock.Of<IUnitItemTypes>(),
                TestToday.Clock,
                new OwnerSettingRefusals(connectionReaderMock.Object, terminologyServiceMock.Object),
                blockedItemServiceMock.Object,
                fingerprintStoreMock.Object,
                defaultSizeGuessStoreMock.Object,
                new Lighthouse.Backend.Tests.TestDoubles.FeaturesHeldByTheUpperUnits(id => FeaturesHeldBy(id)),
                Lighthouse.Backend.Tests.TestDoubles.ItemsBelowTheArrangedFeatures.Over(() => arrangedFeatures),
                new UnitsOpenToReaderLookup(rbacAdministrationServiceMock.Object, unitReaderMock.Object)
            ), null!));
        }

        private static List<Portfolio> GetTestPortfolios()
        {
            return
            [
                new Portfolio { Id = 12, Name = "Foo" },
                new Portfolio { Id = 42, Name = "Bar" }
            ];
        }

    }
}
