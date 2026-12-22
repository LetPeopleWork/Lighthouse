using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Security.Claims;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;

namespace Lighthouse.Backend.Tests.API
{
    public class TeamsControllerTest
    {
        private readonly List<Feature> arrangedFeatures = [];

        private void Hold(Portfolio portfolio, Feature feature)
        {
            feature.IsHeldBy(portfolio);
            arrangedFeatures.Add(feature);
        }

        private List<Feature> FeaturesHeldBy(int portfolioId) => [.. arrangedFeatures.Where(feature => feature.UpperUnits.Exists(owner => owner.Id == portfolioId))];

        private Mock<IUnitReader> unitReaderMock;
        private Mock<IPortfolioRepository> portfolioRepositoryMock;

        private Mock<IFeatureWorkReader> featureWorkMock;
        private Mock<IForecastInputFingerprintStore> fingerprintStoreMock = null!;

        private Mock<IConnectionReader> connectionReaderMock;
        private Mock<ITerminologyService> terminologyServiceMock;

        private Mock<IUnitRefresh> unitRefreshMock;
        private Mock<IWorkTrackingConnectorFactory> workTrackingConnectorFactoryMock;

        private Mock<ILicenseService> licenseServiceMock;
        private Mock<IBlackoutPeriodService> blackoutPeriodServiceMock;
        private Mock<IRbacAdministrationService> rbacAdministrationServiceMock;
        private Mock<IForecastFilterRuleService> forecastFilterRuleServiceMock;
        private Mock<IBlockedItemService> blockedItemServiceMock;
        private Mock<IUnitLifecycle> unitLifecycleMock;

        [SetUp]
        public void Setup()
        {
            arrangedFeatures.Clear();

            unitReaderMock = new Mock<IUnitReader>();
            portfolioRepositoryMock = new Mock<IPortfolioRepository>();
            featureWorkMock = new Mock<IFeatureWorkReader>();
            fingerprintStoreMock = new Mock<IForecastInputFingerprintStore>();
            connectionReaderMock = new Mock<IConnectionReader>();
            connectionReaderMock.Setup(x => x.All()).Returns([]);
            terminologyServiceMock = new Mock<ITerminologyService>();
            licenseServiceMock = new Mock<ILicenseService>();
            unitRefreshMock = new Mock<IUnitRefresh>();
            workTrackingConnectorFactoryMock = new Mock<IWorkTrackingConnectorFactory>();
            blackoutPeriodServiceMock = new Mock<IBlackoutPeriodService>();
            blackoutPeriodServiceMock.Setup(x => x.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);
            rbacAdministrationServiceMock = new Mock<IRbacAdministrationService>();
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> upperUnitIds, CancellationToken _) => [.. upperUnitIds]);
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => ids.Distinct().ToArray());
            forecastFilterRuleServiceMock = new Mock<IForecastFilterRuleService>();
            blockedItemServiceMock = new Mock<IBlockedItemService>();
            blockedItemServiceMock
                .Setup(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<Unit>(), It.IsAny<WorkTrackingSystemConnection>()))
                .Returns(true);
            unitLifecycleMock = new Mock<IUnitLifecycle>();
            unitLifecycleMock
                .Setup(x => x.CreateTeam(It.IsAny<Team>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Team team, CancellationToken _) => new UnitSaveOutcome.UnitSaved(UnitId.ForTeam(team.Id)));
        }

        [Test]
        public async Task GetTeams_SingleTeam_NoPortfolios()
        {
            var team = CreateTeam(1, "Numero Uno");

            var subject = CreateSubject([team]);

            var results = (await subject.GetTeams()).ToList();

            var result = results.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Id, Is.EqualTo(1));
                Assert.That(result.Name, Is.EqualTo("Numero Uno"));
                Assert.That(result.Portfolios, Has.Count.EqualTo(0));
                Assert.That(result.Features, Has.Count.EqualTo(0));
            }
        }

        [Test]
        public async Task GetTeams_SingleTeam_SinglePortfolio_SingleFeature()
        {
            var team = CreateTeam(1, "Numero Uno");
            var portfolio = CreatePortfolio(42, "My Portfolio");

            CreateFeature(portfolio, team, 12);

            var subject = CreateSubject([team], [portfolio]);

            var results = (await subject.GetTeams()).ToList();

            var result = results.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Id, Is.EqualTo(1));
                Assert.That(result.Name, Is.EqualTo("Numero Uno"));
                Assert.That(result.Portfolios, Has.Count.EqualTo(1));
                Assert.That(result.Features, Has.Count.EqualTo(1));
            }
        }

        [Test]
        public async Task GetTeams_SingleTeam_SinglePortfolio_MultipleFeatures()
        {
            var team = CreateTeam(1, "Numero Uno");
            var portfolio = CreatePortfolio(42, "My Portfolio");

            CreateFeature(portfolio, team, 12);
            CreateFeature(portfolio, team, 42);

            var subject = CreateSubject([team], [portfolio]);

            var results = (await subject.GetTeams()).ToList();

            var result = results.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Id, Is.EqualTo(1));
                Assert.That(result.Name, Is.EqualTo("Numero Uno"));
                Assert.That(result.Portfolios, Has.Count.EqualTo(1));
                Assert.That(result.Features, Has.Count.EqualTo(2));
            }
        }

        [Test]
        public async Task GetTeams_SingleTeam_MultiplePortfolios_MultipleFeatures()
        {
            var team = CreateTeam(1, "Numero Uno");
            var portfolio1 = CreatePortfolio(42, "My Portfolio");

            CreateFeature(portfolio1, team, 12);
            CreateFeature(portfolio1, team, 42);

            var portfolio2 = CreatePortfolio(13, "My Other Portfolio");

            CreateFeature(portfolio2, team, 5);

            var subject = CreateSubject([team], [portfolio1, portfolio2]);

            var results = (await subject.GetTeams()).ToList();

            var result = results.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Id, Is.EqualTo(1));
                Assert.That(result.Name, Is.EqualTo("Numero Uno"));
                Assert.That(result.Portfolios, Has.Count.EqualTo(2));
                Assert.That(result.Features, Has.Count.EqualTo(3));
            }
        }

        [Test]
        public async Task GetTeams_WhenLinkedPortfoliosAreUnreadable_FiltersPortfoliosAndFeatures()
        {
            var team = CreateTeam(1, "Numero Uno");
            var visiblePortfolio = CreatePortfolio(42, "Visible Portfolio");
            var hiddenPortfolio = CreatePortfolio(13, "Hidden Portfolio");

            CreateFeature(visiblePortfolio, team, 12);
            CreateFeature(hiddenPortfolio, team, 5);

            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([visiblePortfolio.Id]);

            var subject = CreateSubject([team], [visiblePortfolio, hiddenPortfolio]);

            var result = (await subject.GetTeams()).Single();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Portfolios.Select(p => p.Id), Is.EqualTo(new[] { visiblePortfolio.Id }));
                Assert.That(result.Features, Has.Count.EqualTo(1));
            }
        }

        [Test]
        public async Task GetTeams_MultipleTeams_MultiplePortfolios_MultipleFeatures()
        {
            var team1 = CreateTeam(1, "Numero Uno");
            var portfolio1 = CreatePortfolio(42, "My Portfolio");

            CreateFeature(portfolio1, team1, 12);
            CreateFeature(portfolio1, team1, 42);

            var team2 = CreateTeam(2, "Una Mas");
            var portfolio2 = CreatePortfolio(13, "My Other Portfolio");

            CreateFeature(portfolio2, team2, 5);

            var subject = CreateSubject([team1, team2], [portfolio1, portfolio2]);

            var results = (await subject.GetTeams()).ToList();

            var team1Results = results[0];
            var team2Results = results[^1];
            using (Assert.EnterMultipleScope())
            {
                Assert.That(team1Results.Id, Is.EqualTo(1));
                Assert.That(team2Results.Id, Is.EqualTo(2));

                Assert.That(team1Results.Name, Is.EqualTo("Numero Uno"));
                Assert.That(team2Results.Name, Is.EqualTo("Una Mas"));

                Assert.That(team1Results.Portfolios, Has.Count.EqualTo(1));
                Assert.That(team2Results.Portfolios, Has.Count.EqualTo(1));

                Assert.That(team1Results.Features, Has.Count.EqualTo(2));
                Assert.That(team2Results.Features, Has.Count.EqualTo(1));
            }
        }

        [Test]
        public async Task CreateTeam_GivenNewTeamSettings_CreatesTeamAsync()
        {
            var newTeamSettings = new TeamSettingDto
            {
                Name = "New Team",
                FeatureWIP = 12,
                ThroughputHistory = 30,
                DataRetrievalValue = "project = MyProject",
                WorkItemTypes = ["User Story", "Bug"],
                WorkTrackingSystemConnectionId = 2,
                ParentOverrideAdditionalFieldDefinitionId = 7,
                ToDoStates = [" To Do"],
                DoingStates = ["Doing"],
                DoneStates = ["Done "],
                ServiceLevelExpectationProbability = 50,
                ServiceLevelExpectationRange = 2,
                SystemWIPLimit = 3,
                BlockedRuleSetJson = "{\"version\":1,\"mode\":\"or\",\"conditions\":[{\"fieldKey\":\"workitem.state\",\"operator\":\"equals\",\"value\":\"Blocked\"},{\"fieldKey\":\"workitem.tags\",\"operator\":\"contains\",\"value\":\"Waiting\"},{\"fieldKey\":\"workitem.tags\",\"operator\":\"contains\",\"value\":\"Customer Input Needed\"}]}",
            };

            var subject = CreateSubject();

            var result = await subject.CreateTeam(newTeamSettings);

            unitLifecycleMock.Verify(x => x.CreateTeam(It.IsAny<Team>(), It.IsAny<CancellationToken>()), Times.Once);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okObjectResult = result.Result as OkObjectResult;
                Assert.That(okObjectResult.StatusCode, Is.EqualTo(200));

                Assert.That(okObjectResult.Value, Is.InstanceOf<TeamSettingDto>());
                var teamSettingDto = okObjectResult.Value as TeamSettingDto;

                Assert.That(teamSettingDto.Name, Is.EqualTo(newTeamSettings.Name));
                Assert.That(teamSettingDto.ThroughputHistory, Is.EqualTo(newTeamSettings.ThroughputHistory));
                Assert.That(teamSettingDto.FeatureWIP, Is.EqualTo(newTeamSettings.FeatureWIP));
                Assert.That(teamSettingDto.DataRetrievalValue, Is.EqualTo(newTeamSettings.DataRetrievalValue));
                Assert.That(teamSettingDto.WorkItemTypes, Is.EqualTo(newTeamSettings.WorkItemTypes));
                Assert.That(teamSettingDto.WorkTrackingSystemConnectionId, Is.EqualTo(newTeamSettings.WorkTrackingSystemConnectionId));
                Assert.That(teamSettingDto.ParentOverrideAdditionalFieldDefinitionId, Is.EqualTo(newTeamSettings.ParentOverrideAdditionalFieldDefinitionId));

                Assert.That(teamSettingDto.ToDoStates, Contains.Item("To Do"));
                Assert.That(teamSettingDto.DoingStates, Contains.Item("Doing"));
                Assert.That(teamSettingDto.DoneStates, Contains.Item("Done"));

                Assert.That(teamSettingDto.ServiceLevelExpectationProbability, Is.EqualTo(newTeamSettings.ServiceLevelExpectationProbability));
                Assert.That(teamSettingDto.ServiceLevelExpectationRange, Is.EqualTo(newTeamSettings.ServiceLevelExpectationRange));

                Assert.That(teamSettingDto.SystemWIPLimit, Is.EqualTo(newTeamSettings.SystemWIPLimit));

                Assert.That(teamSettingDto.BlockedRuleSetJson, Does.Contain("Blocked"));
                Assert.That(teamSettingDto.BlockedRuleSetJson, Does.Contain("Waiting"));
                Assert.That(teamSettingDto.BlockedRuleSetJson, Does.Contain("Customer Input Needed"));
            }
        }

        [Test]
        public async Task CreateTeam_BaselineShorterThan14Days_ReturnsBadRequest()
        {
            var newTeamSettings = new TeamSettingDto
            {
                Name = "New Team",
                ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-10),
                ProcessBehaviourChartBaselineEndDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-1),
                WorkTrackingSystemConnectionId = 1
            };

            var subject = CreateSubject();
            var result = await subject.CreateTeam(newTeamSettings);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                var badRequest = result.Result as BadRequestObjectResult;
                Assert.That(badRequest.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public async Task CreateTeam_BaselineEndInFuture_ReturnsBadRequest()
        {
            var newTeamSettings = new TeamSettingDto
            {
                Name = "New Team",
                ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-30),
                ProcessBehaviourChartBaselineEndDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(5),
                WorkTrackingSystemConnectionId = 1
            };

            var subject = CreateSubject();
            var result = await subject.CreateTeam(newTeamSettings);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                var badRequest = result.Result as BadRequestObjectResult;
                Assert.That(badRequest.StatusCode, Is.EqualTo(400));
            }
        }

        [TestCase(0)]
        [TestCase(-1)]
        public async Task CreateTeam_ThroughputHistoryNotPositiveWithoutFixedDates_ReturnsBadRequestAndSavesNothing(int throughputHistory)
        {
            var newTeamSettings = new TeamSettingDto
            {
                Name = "New Team",
                ThroughputHistory = throughputHistory,
                UseFixedDatesForThroughput = false,
                WorkTrackingSystemConnectionId = 1
            };

            var subject = CreateSubject();
            var result = await subject.CreateTeam(newTeamSettings);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                var badRequest = result.Result as BadRequestObjectResult;
                Assert.That(badRequest?.Value, Is.EqualTo("Throughput history must be at least 1 day."));
                unitLifecycleMock.Verify(x => x.CreateTeam(It.IsAny<Team>(), It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        [Test]
        public async Task CreateTeam_ValidBaseline_ReturnsOk()
        {
            var newTeamSettings = new TeamSettingDto
            {
                Name = "New Team",
                ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-30),
                ProcessBehaviourChartBaselineEndDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-1),
                DoneItemsCutoffDays = 180,
                ThroughputHistory = 30,
                WorkTrackingSystemConnectionId = 1
            };

            var subject = CreateSubject();
            var result = await subject.CreateTeam(newTeamSettings);

            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public async Task CreateTeam_GivenExistingTeamWithCSVWorkTrackingConnector_CanOnlyAddWithPremiumLicense(bool hasPremium)
        {
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(hasPremium);

            var csvWorkTrackingConnection = new WorkTrackingSystemConnection
            {
                Id = 1,
                WorkTrackingSystem = WorkTrackingSystems.Csv,
            };

            connectionReaderMock.Setup(x => x.All()).Returns([csvWorkTrackingConnection]);

            var existingTeam = new Team
            {
                Id = 1,
                Name = "CSV",
                WorkTrackingSystemConnectionId = csvWorkTrackingConnection.Id,
                StoredOn = csvWorkTrackingConnection
            };

            var newTeamSettings = new TeamSettingDto
            {
                Name = "New Team",
                ThroughputHistory = 30,
                WorkTrackingSystemConnectionId = 1,
            };

            var subject = CreateSubject([existingTeam]);

            var response = await subject.CreateTeam(newTeamSettings);

            var expectedResponseType = hasPremium ? typeof(OkObjectResult) : typeof(ObjectResult);
            var expectedStatusCode = hasPremium ? 200 : 403;
            var expectedTimes = hasPremium ? Times.Once() : Times.Never();

            unitLifecycleMock.Verify(x => x.CreateTeam(It.IsAny<Team>(), It.IsAny<CancellationToken>()), expectedTimes);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf(expectedResponseType));

                var result = (ObjectResult)response.Result;
                Assert.That(result.StatusCode, Is.EqualTo(expectedStatusCode));
            }
        }

        [Test]
        public async Task CreateTeam_WithoutPremiumLicenseOnACsvConnectionWhileACsvTeamExistsAmongOthers_IsRefused()
        {
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(false);

            var csvConnection = new WorkTrackingSystemConnection { Id = 1, WorkTrackingSystem = WorkTrackingSystems.Csv };
            var jiraConnection = new WorkTrackingSystemConnection { Id = 2, WorkTrackingSystem = WorkTrackingSystems.Jira };
            connectionReaderMock.Setup(x => x.All()).Returns([csvConnection, jiraConnection]);

            var csvTeam = new Team { Id = 1, Name = "CSV", StoredOn = csvConnection, WorkTrackingSystemConnectionId = csvConnection.Id };
            var jiraTeam = new Team { Id = 2, Name = "Jira", StoredOn = jiraConnection, WorkTrackingSystemConnectionId = jiraConnection.Id };
            var newTeamSettings = new TeamSettingDto { Name = "New Team", ThroughputHistory = 30, WorkTrackingSystemConnectionId = 1 };

            var response = await CreateSubject([jiraTeam, csvTeam]).CreateTeam(newTeamSettings);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((response.Result as ObjectResult)?.StatusCode, Is.EqualTo(403));
                unitLifecycleMock.Verify(x => x.CreateTeam(It.IsAny<Team>(), It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        [Test]
        public async Task CreateTeam_RefusedForASecondCsvTeam_ReadsTheConnectionsAndTheTeamsOnceEach()
        {
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(false);

            var csvConnection = new WorkTrackingSystemConnection { Id = 1, WorkTrackingSystem = WorkTrackingSystems.Csv };
            var jiraConnection = new WorkTrackingSystemConnection { Id = 2, WorkTrackingSystem = WorkTrackingSystems.Jira };
            connectionReaderMock.Setup(x => x.All()).Returns([csvConnection, jiraConnection]);

            var csvTeam = new Team { Id = 1, Name = "CSV", StoredOn = csvConnection, WorkTrackingSystemConnectionId = csvConnection.Id };
            var jiraTeam = new Team { Id = 2, Name = "Jira", StoredOn = jiraConnection, WorkTrackingSystemConnectionId = jiraConnection.Id };
            var newTeamSettings = new TeamSettingDto { Name = "New Team", ThroughputHistory = 30, WorkTrackingSystemConnectionId = 1 };

            var response = await CreateSubject([jiraTeam, csvTeam]).CreateTeam(newTeamSettings);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((response.Result as ObjectResult)?.StatusCode, Is.EqualTo(403), "WHAT: the second CSV Team was not refused. WHY: the counts below only mean something on the refusal path. HOW: refuse it without a premium licence.");
                connectionReaderMock.Verify(x => x.All(), Times.Once, "WHAT: the CSV check read the connections other than once. WHY: each extra read is a database read per create. HOW: read the connections once and compare ids.");
                unitReaderMock.Verify(x => x.AllTeams(), Times.Once, "WHAT: the CSV check read the Teams other than once. WHY: each extra read loads every Team again. HOW: read the Teams once.");
            }
        }

        [Test]
        public async Task CreateTeam_WithoutPremiumLicenseOnANonCsvConnection_DoesNotReadTheTeams()
        {
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(false);

            var jiraConnection = new WorkTrackingSystemConnection
            {
                Id = 1,
                WorkTrackingSystem = WorkTrackingSystems.Jira,
            };

            connectionReaderMock.Setup(x => x.All()).Returns([jiraConnection]);

            var newTeamSettings = new TeamSettingDto
            {
                Name = "New Team",
                ThroughputHistory = 30,
                WorkTrackingSystemConnectionId = 1,
            };

            var subject = CreateSubject();

            await subject.CreateTeam(newTeamSettings);

            unitReaderMock.Verify(x => x.AllTeams(), Times.Never);
        }

        private static readonly int[] TheTeamsToUpdate = [12, 13, 14];

        [Test]
        public async Task UpdateAllTeamData_ForgetsWhatWasConfirmedForEveryPortfolioOfTheTeamsThenTriggersUpdateOfAllTeams()
        {
            var teams = new[] { new Team { Id = 12 }, new Team { Id = 13 }, new Team { Id = 14 } };
            featureWorkMock
                .Setup(x => x.GetPortfolioIdsForTeams(It.Is<IReadOnlyCollection<int>>(ids => ids.Order().SequenceEqual(TheTeamsToUpdate))))
                .Returns([6, 4, 5]);
            var calls = new List<string>();
            fingerprintStoreMock
                .Setup(x => x.Invalidate(It.IsAny<IReadOnlyCollection<UnitId>>(), It.IsAny<CancellationToken>()))
                .Callback<IReadOnlyCollection<UnitId>, CancellationToken>((units, _) => calls.Add($"forget {string.Join(",", units.Select(unit => unit.Number).Order())}"))
                .Returns(Task.CompletedTask);
            unitRefreshMock.Setup(x => x.TriggerUpdate(It.IsAny<UnitId>())).Callback<UnitId>(unit => calls.Add($"trigger {unit.Number}"));

            var subject = CreateSubject(teams);

            var response = await subject.UpdateAllTeams(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(calls, Is.EqualTo(new List<string> { "forget 4,5,6", "trigger 12", "trigger 13", "trigger 14" }));
                Assert.That(response, Is.InstanceOf<OkResult>());
                var okResult = response as OkResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));
            }
        }

        [Test]
        public async Task ValidateTeamSettings_GivenValidTeamSettings_ReturnsOkResultFromWorkItemService()
        {
            var workTrackingSystemConnection = new WorkTrackingSystemConnection { Id = 1886, WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var teamSettings = new TeamSettingDto { WorkTrackingSystemConnectionId = 1886 };
            var expectedResult = ConnectionValidationResult.Success();

            var workTrackingConnectorServiceMock = new Mock<IWorkTrackingConnector>();
            connectionReaderMock.Setup(x => x.Find(1886)).Returns(workTrackingSystemConnection);
            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(workTrackingSystemConnection.WorkTrackingSystem)).Returns(workTrackingConnectorServiceMock.Object);
            workTrackingConnectorServiceMock.Setup(x => x.ValidateTeamSettings(It.IsAny<TeamOnItsConnection>())).ReturnsAsync(expectedResult);

            var subject = CreateSubject();

            var response = await subject.ValidateTeamSettings(teamSettings);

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
        public async Task ValidateTeamSettings_GivenInvalidTeamSettings_ReturnsBadRequestResultFromWorkItemService()
        {
            var workTrackingSystemConnection = new WorkTrackingSystemConnection { Id = 1886, WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var teamSettings = new TeamSettingDto { WorkTrackingSystemConnectionId = 1886 };
            var expectedResult = ConnectionValidationResult.Failure("no_work_items_found", "No work items found.", "Check query.");

            var workTrackingConnectorServiceMock = new Mock<IWorkTrackingConnector>();
            connectionReaderMock.Setup(x => x.Find(1886)).Returns(workTrackingSystemConnection);
            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(workTrackingSystemConnection.WorkTrackingSystem)).Returns(workTrackingConnectorServiceMock.Object);
            workTrackingConnectorServiceMock.Setup(x => x.ValidateTeamSettings(It.IsAny<TeamOnItsConnection>())).ReturnsAsync(expectedResult);

            var subject = CreateSubject();

            var response = await subject.ValidateTeamSettings(teamSettings);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());

                var badRequestObjectResult = response.Result as BadRequestObjectResult;
                Assert.That(badRequestObjectResult!.StatusCode, Is.EqualTo(400));

                var value = badRequestObjectResult.Value as ConnectionValidationResult;
                Assert.That(value, Is.Not.Null);
                Assert.That(value!.IsValid, Is.False);
                Assert.That(value.Code, Is.EqualTo("no_work_items_found"));
            }
        }

        [Test]
        public async Task ValidateTeamSettings_NamingASourceThisVersionDoesNotKnow_IsRefusedWithoutAskingTheTracker()
        {
            var workTrackingSystemConnection = new WorkTrackingSystemConnection { Id = 1886, WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var teamSettings = new TeamSettingDto { WorkTrackingSystemConnectionId = 1886, ParentOverrideSource = (SettingSource)99 };
            var workTrackingConnectorServiceMock = new Mock<IWorkTrackingConnector>();
            connectionReaderMock.Setup(x => x.Find(1886)).Returns(workTrackingSystemConnection);
            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(workTrackingSystemConnection.WorkTrackingSystem)).Returns(workTrackingConnectorServiceMock.Object);

            var response = await CreateSubject().AnsweringWithProblemDetails().ValidateTeamSettings(teamSettings);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((response.Result as ObjectResult)?.StatusCode, Is.EqualTo(400));
                Assert.That(response.Result.TheProblem()?.Extensions["code"], Is.EqualTo("team-setting-source-unknown"));
            }

            workTrackingConnectorServiceMock.Verify(x => x.ValidateTeamSettings(It.IsAny<TeamOnItsConnection>()), Times.Never);
        }

        [Test]
        public async Task ValidateTeamSettings_WorkTrackingSystemNotFound_ReturnsNotFound()
        {
            var teamSettings = new TeamSettingDto { WorkTrackingSystemConnectionId = 1886 };

            connectionReaderMock.Setup(x => x.Find(1886)).Returns((WorkTrackingSystemConnection)null);

            var subject = CreateSubject();

            var response = await subject.ValidateTeamSettings(teamSettings);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundObjectResult = response.Result as NotFoundResult;
                Assert.That(notFoundObjectResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public async Task GetTeams_WithBlackoutOverlap_SetsHasThroughputBlackoutOverlapTrue()
        {
            var team = CreateTeam(1, "Team 1");
            team.ThroughputHistory = 30;

            var throughputSettings = team.GetThroughputSettings(TestToday.Ambient);
            var midPoint = throughputSettings.StartDate.AddDays(10);

            blackoutPeriodServiceMock.Setup(x => x.GetEffectiveBlackoutDays(throughputSettings.StartDate, throughputSettings.EndDate)).Returns([
                new BlackoutPeriod(DateOnly.FromDateTime(midPoint), DateOnly.FromDateTime(midPoint.AddDays(2)), string.Empty)
            ]);

            var subject = CreateSubject([team]);
            var results = (await subject.GetTeams()).ToList();

            Assert.That(results.Single().HasThroughputBlackoutOverlap, Is.True);
        }

        [Test]
        public async Task GetTeams_WithoutBlackoutOverlap_SetsHasThroughputBlackoutOverlapFalse()
        {
            var team = CreateTeam(1, "Team 1");
            team.ThroughputHistory = 30;

            blackoutPeriodServiceMock.Setup(x => x.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([
                new BlackoutPeriod(new DateOnly(2020, 1, 1), new DateOnly(2020, 1, 5), string.Empty)
            ]);

            var subject = CreateSubject([team]);
            var results = (await subject.GetTeams()).ToList();

            Assert.That(results.Single().HasThroughputBlackoutOverlap, Is.False);
        }

        [Test]
        public async Task GetTeams_WithEffectiveForecastFilter_SetsHasForecastFilterTrue()
        {
            var team = CreateTeam(1, "Team 1");
            forecastFilterRuleServiceMock
                .Setup(x => x.GetEffectiveRuleSet(team.ForecastFilterRuleSetJson))
                .Returns(new WorkItemRuleSet());

            var subject = CreateSubject([team]);
            var results = (await subject.GetTeams()).ToList();

            Assert.That(results.Single().HasForecastFilter, Is.True);
        }

        [Test]
        public async Task GetTeams_WithoutEffectiveForecastFilter_SetsHasForecastFilterFalse()
        {
            var team = CreateTeam(1, "Team 1");
            forecastFilterRuleServiceMock
                .Setup(x => x.GetEffectiveRuleSet(team.ForecastFilterRuleSetJson))
                .Returns((WorkItemRuleSet?)null);

            var subject = CreateSubject([team]);
            var results = (await subject.GetTeams()).ToList();

            Assert.That(results.Single().HasForecastFilter, Is.False);
        }

        [Test]
        public async Task GetTeams_WhenRbacIsEnabled_FiltersToReadableTeams()
        {
            var firstTeam = CreateTeam(1, "Visible Team");
            var secondTeam = CreateTeam(2, "Hidden Team");

            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([firstTeam.Id]);

            var subject = CreateSubject([firstTeam, secondTeam]);

            var results = (await subject.GetTeams()).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(results, Has.Count.EqualTo(1));
                Assert.That(results[0].Id, Is.EqualTo(firstTeam.Id));
                Assert.That(results[0].Name, Is.EqualTo(firstTeam.Name));
            }
        }

        [Test]
        public void UpdateAllTeams_HasSystemAdminRbacGuardAttribute()
        {
            var method = typeof(TeamsController).GetMethod(nameof(TeamsController.UpdateAllTeams));
            var attribute = method?
                .GetCustomAttributes(typeof(RbacGuardAttribute), inherit: true)
                .Cast<RbacGuardAttribute>()
                .SingleOrDefault();

            Assert.That(attribute, Is.Not.Null);
            Assert.That(attribute!.Requirement, Is.EqualTo(RbacGuardRequirement.SystemAdmin));
        }

        private static Team CreateTeam(int id, string name)
        {
            return new Team { Id = id, Name = name };
        }

        [Test]
        public async Task CreateTeam_MakesTheCreatorAnAdminOfTheNewLeafUnit()
        {
            var subject = CreateSubject();

            await subject.CreateTeam(new TeamSettingDto { Name = "New", ThroughputHistory = 30, WorkTrackingSystemConnectionId = 2 });

            rbacAdministrationServiceMock.Verify(x => x.EnsureCreatorTeamAdminAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task CreateTeam_ASecondCsvLeafUnitWithoutPremium_SaysThatOnlyOneIsAllowed()
        {
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(false);
            var csvConnection = new WorkTrackingSystemConnection { Id = 1, WorkTrackingSystem = WorkTrackingSystems.Csv };
            connectionReaderMock.Setup(x => x.All()).Returns([csvConnection]);
            var existing = new Team { Id = 1, Name = "CSV", WorkTrackingSystemConnectionId = 1, StoredOn = csvConnection };

            var subject = CreateSubject([existing]);

            var response = await subject.CreateTeam(new TeamSettingDto { Name = "Second", ThroughputHistory = 30, WorkTrackingSystemConnectionId = 1 });

            Assert.That(((ObjectResult)response.Result!).Value!.ToString(), Does.Contain("Only 1 Team with the CSV Provider is allowed"));
        }

        [Test]
        public async Task ValidateTeamSettings_AsksTheTrackerToValidateALeafUnitCarryingThePostedSettings()
        {
            var connection = new WorkTrackingSystemConnection { Id = 1886, WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            var connector = new Mock<IWorkTrackingConnector>();
            TeamOnItsConnection? asked = null;
            connectionReaderMock.Setup(x => x.Find(1886)).Returns(connection);
            workTrackingConnectorFactoryMock.Setup(x => x.GetWorkTrackingConnector(connection.WorkTrackingSystem)).Returns(connector.Object);
            connector.Setup(x => x.ValidateTeamSettings(It.IsAny<TeamOnItsConnection>()))
                .Callback<TeamOnItsConnection>(team => asked = team)
                .ReturnsAsync(ConnectionValidationResult.Success());

            await CreateSubject().ValidateTeamSettings(new TeamSettingDto { Name = "Posted", WorkTrackingSystemConnectionId = 1886 });

            Assert.That(asked?.Team.Name, Is.EqualTo("Posted"));
        }

        [Test]
        public async Task ValidateTeamSettings_ARefinementCadenceOfZeroWeeks_IsRefusedWithoutAskingTheTracker()
        {
            var connection = new WorkTrackingSystemConnection { Id = 1886, WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            connectionReaderMock.Setup(x => x.Find(1886)).Returns(connection);
            var settings = new TeamSettingDto
            {
                WorkTrackingSystemConnectionId = 1886,
                Refinement = new RefinementSettingsDto { Cadence = new RefinementCadenceDto { Weekdays = ["Monday"], IntervalWeeks = 0 } },
            };

            var response = await CreateSubject().ValidateTeamSettings(settings);

            Assert.That(response.Result, Is.InstanceOf<BadRequestObjectResult>());
            workTrackingConnectorFactoryMock.VerifyNoOtherCalls();
        }

        [Test]
        public async Task CreateTeam_InvalidStateMappings_ReturnsBadRequest()
        {
            var dto = new TeamSettingDto
            {
                WorkTrackingSystemConnectionId = 1,
                StateMappings =
                [
                    new StateMappingDto { Name = "", States = ["Active"] }
                ]
            };

            var subject = CreateSubject();
            var result = await RefusalFilterTestHelper.AnsweredThroughTheRefusalFilter(() => subject.CreateTeam(dto));

            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        private static Portfolio CreatePortfolio(int id, string name)
        {
            return new Portfolio { Id = id, Name = name };
        }

        private void CreateFeature(Portfolio portfolio, Team team, int remainingWork)
        {
            var feature = new Feature(team, remainingWork);
            Hold(portfolio, feature);
        }

        private TeamsController CreateSubject(Team[]? teams = null, Portfolio[]? portfolios = null)
        {
            teams ??= [];
            portfolios ??= [];

            unitReaderMock.Setup(x => x.AllTeams()).Returns(teams);
            portfolioRepositoryMock.Setup(x => x.AllWithoutForecasts()).Returns(portfolios);

            return new TeamsController(new UnitsController(new LeafUnitCollectionEndpoints(
                unitReaderMock.Object,
                portfolioRepositoryMock.Object,
                connectionReaderMock.Object,
                unitRefreshMock.Object,
                workTrackingConnectorFactoryMock.Object,
                licenseServiceMock.Object,
                blackoutPeriodServiceMock.Object,
                rbacAdministrationServiceMock.Object,
                forecastFilterRuleServiceMock.Object,
                blockedItemServiceMock.Object,
                unitLifecycleMock.Object,
                Mock.Of<IUnitItemTypes>(),
                new Lighthouse.Backend.Tests.TestDoubles.FakeLighthouseClock(TestToday.FrozenNow),
                new OwnerSettingRefusals(connectionReaderMock.Object, terminologyServiceMock.Object),
                new Lighthouse.Backend.Tests.TestDoubles.LeafCapacityFromTheTeam(id => Task.FromResult<Team?>(unitReaderMock.Object.AllTeams().FirstOrDefault(candidate => candidate.Id == id))),
                fingerprintStoreMock.Object,
                new Lighthouse.Backend.Tests.TestDoubles.FeaturesHeldByTheUpperUnits(id => FeaturesHeldBy(id)),
                featureWorkMock.Object,
                new Lighthouse.Backend.Tests.TestDoubles.RefinementSettingsHeldInMemory()), null!, null!));
        }
    }
}
