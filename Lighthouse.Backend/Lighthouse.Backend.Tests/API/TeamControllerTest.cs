using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Security.Claims;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;

namespace Lighthouse.Backend.Tests.API
{
    public class TeamControllerTest
    {
        private readonly List<Feature> arrangedFeatures = [];

        private void Hold(Portfolio portfolio, Feature feature)
        {
            feature.IsHeldBy(portfolio);
            arrangedFeatures.Add(feature);
        }

        private List<Feature> FeaturesHeldBy(int portfolioId) => [.. arrangedFeatures.Where(feature => feature.UpperUnits.Exists(owner => owner.Id == portfolioId))];

        private Mock<IUnitReader> unitReaderMock;
        private Mock<IUnitStore> unitStoreMock;
        private Mock<IPortfolioRepository> portfolioRepositoryMock;

        private Lighthouse.Backend.Tests.TestDoubles.RefinementSettingsHeldInMemory refinementSettings = new();
        private Mock<IWorkItemRepository> workItemRepoMock;

        private Mock<IUnitSettings> unitSettingsMock;
        private Mock<IBlackoutPeriodService> blackoutPeriodServiceMock;
        private Mock<IUnitLifecycle> unitLifecycleMock;
        private Mock<IRbacAdministrationService> rbacAdministrationServiceMock;
        private Mock<IForecastFilterRuleService> forecastFilterRuleServiceMock;
        private Mock<IBlockedItemService> blockedItemServiceMock;
        private Mock<ILicenseService> licenseServiceMock;
        private Mock<IConnectionReader> connectionReaderMock;
        private Mock<ITerminologyService> terminologyServiceMock;

        [SetUp]
        public void Setup()
        {
            arrangedFeatures.Clear();

            unitReaderMock = new Mock<IUnitReader>();
            unitStoreMock = new Mock<IUnitStore>();
            connectionReaderMock = new Mock<IConnectionReader>();
            connectionReaderMock.Setup(x => x.Find(It.IsAny<int>())).Returns((int id) => TestDoubles.ConnectionsOfTheUnitsRead.Of(unitReaderMock).Find(id) ?? new WorkTrackingSystemConnection { Id = id });
            terminologyServiceMock = new Mock<ITerminologyService>();
            portfolioRepositoryMock = new Mock<IPortfolioRepository>();
            workItemRepoMock = new Mock<IWorkItemRepository>();
            unitSettingsMock = new Mock<IUnitSettings>();
            unitSettingsMock
                .Setup(x => x.SaveTeam(It.IsAny<int>(), It.IsAny<Action<Team>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((int teamId, Action<Team> applyRequestedSettings, CancellationToken _) => SavedWith(teamId, applyRequestedSettings));
            unitSettingsMock
                .Setup(x => x.RequestRefresh(It.IsAny<UnitId>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((UnitId unit, CancellationToken _) => new RefreshRequest.RefreshQueued(unit));
            blackoutPeriodServiceMock = new Mock<IBlackoutPeriodService>();
            blackoutPeriodServiceMock.Setup(x => x.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);
            rbacAdministrationServiceMock = new Mock<IRbacAdministrationService>();
            forecastFilterRuleServiceMock = new Mock<IForecastFilterRuleService>();
            forecastFilterRuleServiceMock
                .Setup(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<WorkTrackingSystemConnection>()))
                .Returns(true);
            blockedItemServiceMock = new Mock<IBlockedItemService>();
            blockedItemServiceMock
                .Setup(x => x.GetEffectiveRuleSet(It.IsAny<Unit>()))
                .Returns(new WorkItemRuleSet());
            blockedItemServiceMock
                .Setup(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<Unit>(), It.IsAny<WorkTrackingSystemConnection>()))
                .Returns(true);
            licenseServiceMock = new Mock<ILicenseService>();
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => ids.Distinct().ToArray());

            unitLifecycleMock = new Mock<IUnitLifecycle>();
            unitLifecycleMock
                .Setup(x => x.Delete(It.IsAny<UnitId>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((UnitId unit, CancellationToken _) => new DeletionOutcome.Deleted(unit, []));
        }

        [Test]
        public async Task Delete_AsksForTheTeamsUnitToBeDeletedUnderTheCallersToken_AndAnswersNoContent()
        {
            const int teamId = 12;
            using var aborted = new CancellationTokenSource();

            var result = await CreateSubject().DeleteTeam(teamId, aborted.Token);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<NoContentResult>());
                unitLifecycleMock.Verify(x => x.Delete(UnitId.ForTeam(teamId), aborted.Token), Times.Once);
            }
        }

        [Test]
        public async Task GetTeam_TeamExists_ReturnsTeam()
        {
            var team = CreateTeam(1, "Numero Uno");

            var portfolio1 = CreatePortfolio(42, "My Portfolio");

            CreateFeature(portfolio1, team, 12);
            CreateFeature(portfolio1, team, 42);

            var portfolio2 = CreatePortfolio(13, "My Other Portfolio");

            CreateFeature(portfolio2, team, 5);

            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var subject = CreateSubject([team], [portfolio1, portfolio2]);

            var result = await subject.GetTeam(1);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okResult = result.Result as OkObjectResult;
                Assert.That(okResult.StatusCode, Is.EqualTo(200));

                var returnedTeamDto = okResult.Value as TeamDto;

                Assert.That(returnedTeamDto.Id, Is.EqualTo(1));
                Assert.That(returnedTeamDto.Name, Is.EqualTo("Numero Uno"));
                Assert.That(returnedTeamDto.Portfolios, Has.Count.EqualTo(2));
                Assert.That(returnedTeamDto.Features, Has.Count.EqualTo(3));
            }
        }

        [Test]
        public async Task GetTeam_WhenSomeLinkedPortfoliosAreUnreadable_FiltersPortfoliosAndFeatures()
        {
            var team = CreateTeam(1, "Numero Uno");
            var visiblePortfolio = CreatePortfolio(42, "Visible Portfolio");
            var hiddenPortfolio = CreatePortfolio(13, "Hidden Portfolio");

            CreateFeature(visiblePortfolio, team, 12);
            CreateFeature(hiddenPortfolio, team, 5);

            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);
            rbacAdministrationServiceMock
                .Setup(x => x.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([visiblePortfolio.Id]);

            var subject = CreateSubject([team], [visiblePortfolio, hiddenPortfolio]);

            var result = await subject.GetTeam(1);

            using (Assert.EnterMultipleScope())
            {
                var okResult = result.Result as OkObjectResult;
                var returnedTeamDto = okResult!.Value as TeamDto;

                Assert.That(returnedTeamDto!.Portfolios.Select(p => p.Id), Is.EqualTo(new[] { visiblePortfolio.Id }));
                Assert.That(returnedTeamDto.Features, Has.Count.EqualTo(1));
            }
        }

        [Test]
        public async Task GetTeam_TeamDoesNotExist_ReturnsNotFound()
        {
            var subject = CreateSubject();

            var result = await subject.GetTeam(1);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = result.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public async Task GetTeamSettings_TeamExists_ReturnsSettings()
        {
            var team = CreateTeam(12, "El Teamo");
            team.ThroughputHistory = 42;
            team.FeatureWIP = 3;
            team.DataRetrievalValue = "SELECT * FROM *";
            team.StoredOn = new WorkTrackingSystemConnection { Id = 37 };
            team.OwnParentOverride(5);
            team.ServiceLevelExpectationProbability = 75;
            team.ServiceLevelExpectationRange = 10;
            team.SystemWIPLimit = 5;

            unitSettingsMock.Setup(x => x.ReadTeamSettings(12, It.IsAny<CancellationToken>())).ReturnsAsync(new TeamSettingsView.Found(team));

            var subject = CreateSubject();

            var result = await subject.GetTeamSettings(12);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okObjectResult = result.Result as OkObjectResult;
                Assert.That(okObjectResult.StatusCode, Is.EqualTo(200));

                Assert.That(okObjectResult.Value, Is.InstanceOf<TeamSettingDto>());
                var teamSettingDto = okObjectResult.Value as TeamSettingDto;

                Assert.That(teamSettingDto.Id, Is.EqualTo(team.Id));
                Assert.That(teamSettingDto.Name, Is.EqualTo(team.Name));
                Assert.That(teamSettingDto.ThroughputHistory, Is.EqualTo(team.ThroughputHistory));
                Assert.That(teamSettingDto.FeatureWIP, Is.EqualTo(team.FeatureWIP));
                Assert.That(teamSettingDto.DataRetrievalValue, Is.EqualTo(team.DataRetrievalValue));
                Assert.That(teamSettingDto.WorkItemTypes, Is.EqualTo(team.WorkItemTypes));
                Assert.That(teamSettingDto.WorkTrackingSystemConnectionId, Is.EqualTo(team.WorkTrackingSystemConnectionId));
                Assert.That(teamSettingDto.ParentOverrideAdditionalFieldDefinitionId, Is.EqualTo(team.OnItsConnection().ParentOverrideAdditionalFieldDefinitionId));
                Assert.That(teamSettingDto.ServiceLevelExpectationProbability, Is.EqualTo(team.ServiceLevelExpectationProbability));
                Assert.That(teamSettingDto.ServiceLevelExpectationRange, Is.EqualTo(team.ServiceLevelExpectationRange));
                Assert.That(teamSettingDto.SystemWIPLimit, Is.EqualTo(team.SystemWIPLimit));
            }
        }

        [Test]
        public async Task GetTeamSettings_TeamNotFound_ReturnsNotFoundResult()
        {
            unitSettingsMock.Setup(x => x.ReadTeamSettings(1, It.IsAny<CancellationToken>())).ReturnsAsync(new TeamSettingsView.TeamNotFound(1));

            var subject = CreateSubject();

            var result = await subject.GetTeamSettings(1);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = result.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        public async Task UpdateTeam_GivenNewTeamSettings_UpdatesTeamAsync()
        {
            var existingTeam = new Team { Id = 132, StoredOn = new WorkTrackingSystemConnection() };
            connectionReaderMock.Setup(x => x.Find(2)).Returns(new WorkTrackingSystemConnection { Id = 2, AdditionalFieldDefinitions = { new AdditionalFieldDefinition { Id = 7 } } });

            unitReaderMock.Setup(x => x.FindTeam(132)).Returns(existingTeam);

            var updatedTeamSettings = new TeamSettingDto
            {
                Id = 132,
                Name = "Updated Team",
                FeatureWIP = 12,
                ThroughputHistory = 30,
                DataRetrievalValue = "project = MyProject",
                WorkItemTypes = ["User Story", "Bug"],
                WorkTrackingSystemConnectionId = 2,
                ParentOverrideAdditionalFieldDefinitionId = 7,
                AutomaticallyAdjustFeatureWIP = true,
                ServiceLevelExpectationRange = 18,
                ServiceLevelExpectationProbability = 86,
                BlockedRuleSetJson = "{\"version\":1,\"mode\":\"or\",\"conditions\":[{\"fieldKey\":\"workitem.state\",\"operator\":\"equals\",\"value\":\"Waiting for Peter\"},{\"fieldKey\":\"workitem.tags\",\"operator\":\"contains\",\"value\":\"Customer Input Needed\"}]}",
            };

            var subject = CreateSubject();

            var result = await subject.UpdateTeam(132, updatedTeamSettings);

            VerifyTeamSaved(Times.Once());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());

                var okObjectResult = result.Result as OkObjectResult;
                Assert.That(okObjectResult.StatusCode, Is.EqualTo(200));

                Assert.That(okObjectResult.Value, Is.InstanceOf<TeamSettingDto>());
                var teamSettingDto = okObjectResult.Value as TeamSettingDto;

                Assert.That(teamSettingDto.Name, Is.EqualTo(updatedTeamSettings.Name));
                Assert.That(teamSettingDto.ThroughputHistory, Is.EqualTo(updatedTeamSettings.ThroughputHistory));
                Assert.That(teamSettingDto.FeatureWIP, Is.EqualTo(updatedTeamSettings.FeatureWIP));
                Assert.That(teamSettingDto.DataRetrievalValue, Is.EqualTo(updatedTeamSettings.DataRetrievalValue));
                Assert.That(teamSettingDto.WorkItemTypes, Is.EqualTo(updatedTeamSettings.WorkItemTypes));
                Assert.That(teamSettingDto.WorkTrackingSystemConnectionId, Is.EqualTo(updatedTeamSettings.WorkTrackingSystemConnectionId));
                Assert.That(teamSettingDto.ParentOverrideAdditionalFieldDefinitionId, Is.EqualTo(updatedTeamSettings.ParentOverrideAdditionalFieldDefinitionId));
                Assert.That(teamSettingDto.AutomaticallyAdjustFeatureWIP, Is.False, "The auto-adjust is gone, so the answer to a save that still sends it reads false.");
                Assert.That(teamSettingDto.ServiceLevelExpectationProbability, Is.EqualTo(updatedTeamSettings.ServiceLevelExpectationProbability));
                Assert.That(teamSettingDto.ServiceLevelExpectationRange, Is.EqualTo(updatedTeamSettings.ServiceLevelExpectationRange));
                Assert.That(teamSettingDto.BlockedRuleSetJson, Does.Contain("Waiting for Peter"));
                Assert.That(teamSettingDto.BlockedRuleSetJson, Does.Contain("Customer Input Needed"));
            }
        }

        /// <summary>
        /// A2: a query edit no longer costs the team its stored work. removed = stored - fetched
        /// reconciles it on the next full cycle, so purging only spends transition history.
        /// </summary>
        [Test]
        [TestCase("New Query")]
        [TestCase("Existing Query")]
        public async Task UpdateTeam_GivenNewQuery_KeepsExistingWorkItems(string workItemQuery)
        {
            var existingTeam = new Team { Id = 132, DataRetrievalValue = "Existing Query", WorkItemTypes = ["User Story", "Bug"], UpdateTime = TestToday.FrozenNow.UtcDateTime, StoredOn = new WorkTrackingSystemConnection { Id = 2 } };

            unitReaderMock.Setup(x => x.FindTeam(132)).Returns(existingTeam);

            var updatedTeamSettings = new TeamSettingDto
            {
                Id = 132,
                Name = "Updated Team",
                FeatureWIP = 12,
                ThroughputHistory = 30,
                DataRetrievalValue = workItemQuery,
                ToDoStates = existingTeam.ToDoStates,
                DoingStates = existingTeam.DoingStates,
                DoneStates = existingTeam.DoneStates,
                WorkItemTypes = ["User Story", "Bug"],
                WorkTrackingSystemConnectionId = 2,
            };

            var subject = CreateSubject();

            _ = await subject.UpdateTeam(132, updatedTeamSettings);

            workItemRepoMock.Verify(x => x.RemoveWorkItemsForTeam(existingTeam.Id), Times.Never);
        }

        /// <summary>A2: which kinds of work count is reconciled by the next full cycle, not by a purge.</summary>
        [Test]
        [TestCase("User Story", "Bug")]
        [TestCase("Bug", "User Story")]
        [TestCase("Story", "Bug")]
        [TestCase("User Story")]
        [TestCase("All New Type")]
        [TestCase("User Story", "Bug", "Task")]
        public async Task UpdateTeam_GivenWorkItemTypes_KeepsExistingWorkItems(params string[] workItemTypes)
        {
            var existingTeam = new Team { Id = 132, DataRetrievalValue = "Existing Query", WorkItemTypes = ["User Story", "Bug"], UpdateTime = TestToday.FrozenNow.UtcDateTime, StoredOn = new WorkTrackingSystemConnection { Id = 2 } };

            unitReaderMock.Setup(x => x.FindTeam(132)).Returns(existingTeam);

            var updatedTeamSettings = new TeamSettingDto
            {
                Id = 132,
                Name = "Updated Team",
                FeatureWIP = 12,
                ThroughputHistory = 30,
                DataRetrievalValue = "Existing Query",
                ToDoStates = existingTeam.ToDoStates,
                DoingStates = existingTeam.DoingStates,
                DoneStates = existingTeam.DoneStates,
                WorkItemTypes = [.. workItemTypes],
                WorkTrackingSystemConnectionId = 2,
            };

            var subject = CreateSubject();

            _ = await subject.UpdateTeam(132, updatedTeamSettings);

            workItemRepoMock.Verify(x => x.RemoveWorkItemsForTeam(existingTeam.Id), Times.Never);
        }

        /// <summary>A2: a state edit re-derives on the next full cycle; the recorded history it would cost is not recoverable.</summary>
        [Test]
        [TestCase(new[] { "To Do" }, new[] { "Doing" }, new[] { "Done" })]
        [TestCase(new[] { "ToDo" }, new[] { "Doing" }, new[] { "Done" })]
        [TestCase(new[] { "To Do" }, new[] { "Boing" }, new[] { "Done" })]
        [TestCase(new[] { "To Do" }, new[] { "Doing" }, new[] { "Donny" })]
        [TestCase(new[] { "To Do", "New" }, new[] { "Doing" }, new[] { "Done" })]
        [TestCase(new[] { "To Do" }, new[] { "Doing", "In Progress" }, new[] { "Done" })]
        [TestCase(new[] { "To Do" }, new[] { "Doing" }, new[] { "Done", "Closed" })]
        public async Task UpdateTeam_GivenChangedStates_KeepsExistingWorkItems(string[] toDoStates, string[] doingStates, string[] doneStates)
        {
            var existingTeam = new Team { Id = 132, DataRetrievalValue = "Existing Query", ToDoStates = ["To Do"], DoingStates = ["Doing"], DoneStates = ["Done"], WorkItemTypes = ["User Story", "Bug"], UpdateTime = TestToday.FrozenNow.UtcDateTime, StoredOn = new WorkTrackingSystemConnection { Id = 2 } };

            unitReaderMock.Setup(x => x.FindTeam(132)).Returns(existingTeam);

            var updatedTeamSettings = new TeamSettingDto
            {
                Id = 132,
                Name = "Updated Team",
                FeatureWIP = 12,
                ThroughputHistory = 30,
                DataRetrievalValue = "Existing Query",
                WorkItemTypes = ["User Story", "Bug"],
                ToDoStates = toDoStates.ToList(),
                DoingStates = doingStates.ToList(),
                DoneStates = doneStates.ToList(),
                WorkTrackingSystemConnectionId = 2,
            };

            var subject = CreateSubject();

            _ = await subject.UpdateTeam(132, updatedTeamSettings);

            workItemRepoMock.Verify(x => x.RemoveWorkItemsForTeam(existingTeam.Id), Times.Never);
        }

        /// <summary>
        /// The one purge A2 keeps, and the only unit coverage of it: the same reference id on a different
        /// tracker is a different item, and SyncWorkItem would merge it into the stored copy in place.
        /// </summary>
        [Test]
        [TestCase(2, false)]
        [TestCase(1, true)]
        public async Task UpdateTeam_GivenWorkTrackingSystemConnectionId_DeletesExistingWorkItems(int workTrackingSystemConnectionId, bool shouldDelete)
        {
            var existingTeam = new Team { Id = 132, DataRetrievalValue = "Existing Query", WorkItemTypes = ["User Story", "Bug"], UpdateTime = TestToday.FrozenNow.UtcDateTime, StoredOn = new WorkTrackingSystemConnection { Id = 2 } };

            unitReaderMock.Setup(x => x.FindTeam(132)).Returns(existingTeam);

            var updatedTeamSettings = new TeamSettingDto
            {
                Id = 132,
                Name = "Updated Team",
                FeatureWIP = 12,
                ThroughputHistory = 30,
                DataRetrievalValue = "Existing Query",
                ToDoStates = existingTeam.ToDoStates,
                DoingStates = existingTeam.DoingStates,
                DoneStates = existingTeam.DoneStates,
                WorkItemTypes = ["User Story", "Bug"],
                WorkTrackingSystemConnectionId = workTrackingSystemConnectionId,
            };

            var subject = CreateSubject();

            _ = await subject.UpdateTeam(132, updatedTeamSettings);

            using (Assert.EnterMultipleScope())
            {
                workItemRepoMock.Verify(x => x.RemoveWorkItemsForTeam(existingTeam.Id), shouldDelete ? Times.Once : Times.Never);
                VerifyTeamSaved(Times.Once());
            }
        }

        [Test]
        public async Task UpdateTeam_TeamNotFound_ReturnsNotFoundResultAsync()
        {
            var subject = CreateSubject();

            var result = await subject.UpdateTeam(1, new TeamSettingDto());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());

                var notFoundResult = result.Result as NotFoundResult;
                Assert.That(notFoundResult.StatusCode, Is.EqualTo(404));
            }
        }

        [Test]
        [TestCase(false)]
        [TestCase(true)]
        public async Task UpdateTeam_ASaveThatSavedNoTeam_AnswersNotFound(bool answeredSaved)
        {
            var existingTeam = new Team { Id = 132, DataRetrievalValue = "Existing Query", WorkItemTypes = ["User Story"], UpdateTime = TestToday.FrozenNow.UtcDateTime, StoredOn = new WorkTrackingSystemConnection { Id = 2 } };
            unitReaderMock.Setup(x => x.FindTeam(132)).Returns(existingTeam);
            UnitSaveOutcome outcome = answeredSaved ? new UnitSaveOutcome.UnitSaved(UnitId.ForTeam(132)) : new UnitSaveOutcome.UnitToSaveNotFound(UnitId.ForTeam(132));
            unitSettingsMock
                .Setup(x => x.SaveTeam(132, It.IsAny<Action<Team>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(outcome);
            var request = new TeamSettingDto { Id = 132, Name = "Team", FeatureWIP = 1, ThroughputHistory = 30, DataRetrievalValue = "Existing Query", WorkItemTypes = ["User Story"], WorkTrackingSystemConnectionId = 2 };

            var result = await CreateSubject().UpdateTeam(132, request);

            using (Assert.EnterMultipleScope())
            {
                VerifyTeamSaved(Times.Once());
                Assert.That(result.Result, Is.InstanceOf<NotFoundResult>());
            }
        }

        [Test]
        public async Task UpdateTeamData_RefreshQueued_AsksForTheTeamsRefreshAndAnswersOk()
        {
            var subject = CreateSubject();

            var response = await subject.UpdateTeamData(12, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response, Is.InstanceOf<OkResult>());
                unitSettingsMock.Verify(x => x.RequestRefresh(UnitId.ForTeam(12), It.IsAny<CancellationToken>()), Times.Once);
            }
        }

        [Test]
        public async Task UpdateTeamData_TeamDoesNotExist_ReturnsNotFound()
        {
            unitSettingsMock
                .Setup(x => x.RequestRefresh(UnitId.ForTeam(12), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RefreshRequest.UnitToRefreshNotFound(UnitId.ForTeam(12)));
            var subject = CreateSubject();

            var response = await subject.UpdateTeamData(12, CancellationToken.None);

            Assert.That(response, Is.InstanceOf<NotFoundObjectResult>());
            var notFoundObjectResult = response as NotFoundObjectResult;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(notFoundObjectResult.StatusCode, Is.EqualTo(404));
                var value = notFoundObjectResult.Value;
                Assert.That(value, Is.Null);
            }
        }

        [Test]
        public async Task UpdateTeam_BaselineShorterThan14Days_ReturnsBadRequest()
        {
            var team = new Team { Id = 1 };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var dto = new TeamSettingDto
            {
                ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-10),
                ProcessBehaviourChartBaselineEndDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-1),
                WorkTrackingSystemConnectionId = 1
            };

            var subject = CreateSubject();
            var result = await subject.UpdateTeam(1, dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                var badRequest = result.Result as BadRequestObjectResult;
                Assert.That(badRequest.StatusCode, Is.EqualTo(400));
            }
        }

        [Test]
        public async Task UpdateTeam_BaselineEndInFuture_ReturnsBadRequest()
        {
            var team = new Team { Id = 1 };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var dto = new TeamSettingDto
            {
                ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-30),
                ProcessBehaviourChartBaselineEndDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(5),
                WorkTrackingSystemConnectionId = 1
            };

            var subject = CreateSubject();
            var result = await subject.UpdateTeam(1, dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                var badRequest = result.Result as BadRequestObjectResult;
                Assert.That(badRequest.StatusCode, Is.EqualTo(400));
            }
        }

        [TestCase(0)]
        [TestCase(-1)]
        public async Task UpdateTeam_ThroughputHistoryNotPositiveWithoutFixedDates_ReturnsBadRequestAndKeepsTeam(int throughputHistory)
        {
            var team = new Team { Id = 1, ThroughputHistory = 45 };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var dto = new TeamSettingDto
            {
                ThroughputHistory = throughputHistory,
                UseFixedDatesForThroughput = false,
                WorkTrackingSystemConnectionId = 1
            };

            var subject = CreateSubject();
            var result = await subject.UpdateTeam(1, dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                var badRequest = result.Result as BadRequestObjectResult;
                Assert.That(badRequest?.Value, Is.EqualTo("Throughput history must be at least 1 day."));
                Assert.That(team.ThroughputHistory, Is.EqualTo(45));
                VerifyTeamSaved(Times.Never());
            }
        }

        [Test]
        public async Task UpdateTeam_StoredThroughputHistoryZeroLeftUnchanged_ReturnsOkAndSavesOtherSetting()
        {
            var team = new Team { Id = 1, ThroughputHistory = 0, DoneItemsCutoffDays = 180, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var dto = new TeamSettingDto
            {
                ThroughputHistory = 0,
                UseFixedDatesForThroughput = false,
                SystemWIPLimit = 5,
                WorkTrackingSystemConnectionId = 1,
                DoneItemsCutoffDays = 180
            };

            var subject = CreateSubject();
            var result = await subject.UpdateTeam(1, dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                Assert.That(team.SystemWIPLimit, Is.EqualTo(5));
                Assert.That(team.ThroughputHistory, Is.Zero);
                VerifyTeamSaved(Times.Once());
            }
        }

        [Test]
        public async Task UpdateTeam_StoredThroughputHistoryZeroChangedToNegative_ReturnsBadRequestAndKeepsTeam()
        {
            var team = new Team { Id = 1, ThroughputHistory = 0, DoneItemsCutoffDays = 180 };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var dto = new TeamSettingDto
            {
                ThroughputHistory = -3,
                UseFixedDatesForThroughput = false,
                WorkTrackingSystemConnectionId = 1,
                DoneItemsCutoffDays = 180
            };

            var subject = CreateSubject();
            var result = await subject.UpdateTeam(1, dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                var badRequest = result.Result as BadRequestObjectResult;
                Assert.That(badRequest?.Value, Is.EqualTo("Throughput history must be at least 1 day."));
                Assert.That(team.ThroughputHistory, Is.Zero);
                VerifyTeamSaved(Times.Never());
            }
        }

        [Test]
        public async Task UpdateTeam_ThroughputHistoryZeroWithFixedDates_ReturnsOk()
        {
            var team = new Team { Id = 1, DoneItemsCutoffDays = 180, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var dto = new TeamSettingDto
            {
                ThroughputHistory = 0,
                UseFixedDatesForThroughput = true,
                ThroughputHistoryStartDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-60),
                ThroughputHistoryEndDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-1),
                WorkTrackingSystemConnectionId = 1,
                DoneItemsCutoffDays = 180
            };

            var subject = CreateSubject();
            var result = await subject.UpdateTeam(1, dto);

            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        }

        [Test]
        public async Task UpdateTeam_SettingsCarryAConcurrencyToken_AppliesItToTheStoredTeam()
        {
            var team = new Team { Id = 1, DoneItemsCutoffDays = 180, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);
            var token = Guid.NewGuid();

            var dto = new TeamSettingDto
            {
                WorkTrackingSystemConnectionId = 1,
                DoneItemsCutoffDays = 180,
                ThroughputHistory = 30,
                ConcurrencyToken = token
            };

            await CreateSubject().UpdateTeam(1, dto);

            unitStoreMock.Verify(x => x.ApplyConcurrencyTokenForEdit(team, token), Times.Once);
        }

        [Test]
        public async Task UpdateTeam_ValidBaseline_ReturnsOk()
        {
            var team = new Team { Id = 1, DoneItemsCutoffDays = 180, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var dto = new TeamSettingDto
            {
                ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-30),
                ProcessBehaviourChartBaselineEndDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-1),
                WorkTrackingSystemConnectionId = 1,
                DoneItemsCutoffDays = 180,
                ThroughputHistory = 30
            };

            var subject = CreateSubject();
            var result = await subject.UpdateTeam(1, dto);

            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        }

        [Test]
        public async Task GetTeam_WithBlackoutOverlap_SetsHasThroughputBlackoutOverlapTrue()
        {
            var team = CreateTeam(1, "Team 1");
            team.ThroughputHistory = 30;
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var throughputSettings = team.GetThroughputSettings(TestToday.Ambient);
            var midPoint = throughputSettings.StartDate.AddDays(10);

            blackoutPeriodServiceMock.Setup(x => x.GetEffectiveBlackoutDays(throughputSettings.StartDate, throughputSettings.EndDate)).Returns([
                new BlackoutPeriod(DateOnly.FromDateTime(midPoint), DateOnly.FromDateTime(midPoint.AddDays(2)), string.Empty)
            ]);

            var subject = CreateSubject([team]);
            var result = await subject.GetTeam(1);

            var okResult = result.Result as OkObjectResult;
            var dto = okResult!.Value as TeamDto;
            Assert.That(dto!.HasThroughputBlackoutOverlap, Is.True);
        }

        [Test]
        public async Task GetTeam_WithoutBlackoutOverlap_SetsHasThroughputBlackoutOverlapFalse()
        {
            var team = CreateTeam(1, "Team 1");
            team.ThroughputHistory = 30;
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            blackoutPeriodServiceMock.Setup(x => x.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([
                new BlackoutPeriod(new DateOnly(2020, 1, 1), new DateOnly(2020, 1, 5), string.Empty)
            ]);

            var subject = CreateSubject([team]);
            var result = await subject.GetTeam(1);

            var okResult = result.Result as OkObjectResult;
            var dto = okResult!.Value as TeamDto;
            Assert.That(dto!.HasThroughputBlackoutOverlap, Is.False);
        }

        [Test]
        public async Task GetTeam_WithEffectiveForecastFilter_SetsHasForecastFilterTrue()
        {
            var team = CreateTeam(1, "Team 1");
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            forecastFilterRuleServiceMock
                .Setup(x => x.GetEffectiveRuleSet(team.ForecastFilterRuleSetJson))
                .Returns(new WorkItemRuleSet());

            var subject = CreateSubject([team]);
            var result = await subject.GetTeam(1);

            var dto = (result.Result as OkObjectResult)!.Value as TeamDto;
            Assert.That(dto!.HasForecastFilter, Is.True);
        }

        [Test]
        public async Task GetTeam_WithoutEffectiveForecastFilter_SetsHasForecastFilterFalse()
        {
            var team = CreateTeam(1, "Team 1");
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            forecastFilterRuleServiceMock
                .Setup(x => x.GetEffectiveRuleSet(team.ForecastFilterRuleSetJson))
                .Returns((WorkItemRuleSet?)null);

            var subject = CreateSubject([team]);
            var result = await subject.GetTeam(1);

            var dto = (result.Result as OkObjectResult)!.Value as TeamDto;
            Assert.That(dto!.HasForecastFilter, Is.False);
        }

        [Test]
        public void GetTeam_HasTeamReadRbacGuardAttribute()
        {
            var method = typeof(TeamController).GetMethod(nameof(TeamController.GetTeam));
            var attribute = method?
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
        public void SavingTheSettingsOfALeafUnit_TakesTheRightToChangeThatUnit()
        {
            var method = typeof(TeamController).GetMethod(nameof(TeamController.UpdateTeam));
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
        public void UpdateTeamData_HasTeamWriteRbacGuardAttribute()
        {
            var method = typeof(TeamController).GetMethod(nameof(TeamController.UpdateTeamData));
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
        public async Task UpdateTeam_InvalidStateMappings_ReturnsBadRequest()
        {
            var team = new Team { Id = 1 };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var dto = new TeamSettingDto
            {
                WorkTrackingSystemConnectionId = 1,
                StateMappings =
                [
                    new StateMappingDto { Name = "Group A", States = ["Active"] },
                    new StateMappingDto { Name = "Group A", States = ["Resolved"] }
                ]
            };

            var subject = CreateSubject();
            var result = await RefusalFilterTestHelper.AnsweredThroughTheRefusalFilter(() => subject.UpdateTeam(1, dto));

            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public async Task UpdateTeam_BlockedRuleSetFailsValidation_ReturnsBadRequest()
        {
            var team = new Team { Id = 1 };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);
            blockedItemServiceMock
                .Setup(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<Unit>(), It.IsAny<WorkTrackingSystemConnection>()))
                .Returns(false);

            var dto = new TeamSettingDto
            {
                WorkTrackingSystemConnectionId = 1,
                BlockedRuleSetJson = "{\"version\":1,\"mode\":\"or\",\"conditions\":[{\"fieldKey\":\"workitem.tags\",\"operator\":\"contains\",\"value\":\"\"}]}",
            };

            var subject = CreateSubject();
            var result = await subject.UpdateTeam(1, dto);

            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public async Task UpdateTeam_ForecastFilterRuleSetFailsValidation_ReturnsBadRequest()
        {
            var team = new Team { Id = 1 };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);
            forecastFilterRuleServiceMock
                .Setup(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<WorkTrackingSystemConnection>()))
                .Returns(false);

            var dto = new TeamSettingDto
            {
                WorkTrackingSystemConnectionId = 1,
                ForecastFilterRuleSetJson = "{\"version\":1,\"mode\":\"and\",\"conditions\":[{\"fieldKey\":\"workitem.type\",\"operator\":\"equals\",\"value\":\"Bug\"}]}",
            };

            var subject = CreateSubject();
            var result = await subject.UpdateTeam(1, dto);

            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
        }

        [Test]
        public async Task UpdateTeam_ValidStageRules_ValidatesBothAgainstTheTeamAndSavesThem()
        {
            var team = new Team { Id = 1, DoneItemsCutoffDays = 180, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var dto = ASaveWithStageRules(AStageRuleOn("ready"), AStageRuleOn("refining"));

            var subject = CreateSubject();
            var result = await subject.UpdateTeam(1, dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                Assert.That(ShapeOf(refinementSettings.Of(1)?.StageRules.Ready), Is.EqualTo("or: workitem.tags contains ready | workitem.type equals Bug"));
                Assert.That(ShapeOf(refinementSettings.Of(1)?.StageRules.BeingRefined), Is.EqualTo("or: workitem.tags contains refining | workitem.type equals Bug"));
                forecastFilterRuleServiceMock.Verify(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), team.ItsConnection()), Times.Exactly(2));
                VerifyTeamSaved(Times.Once());
            }
        }

        [TestCase(true, "'Ready when' rule is invalid")]
        [TestCase(false, "'Being refined when' rule is invalid")]
        public async Task UpdateTeam_InvalidStageRule_IsRefusedBeforeAnythingIsWritten(bool readyIsInvalid, string expectedError)
        {
            var team = new Team { Id = 1, DoneItemsCutoffDays = 180, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);
            forecastFilterRuleServiceMock
                .Setup(x => x.ValidateRuleSet(It.Is<WorkItemRuleSet>(ruleSet => ruleSet.Conditions[0].Value == "unknown"), It.IsAny<WorkTrackingSystemConnection>()))
                .Returns(false);

            var dto = readyIsInvalid
                ? ASaveWithStageRules(AStageRuleOn("unknown"), AStageRuleOn("refining"))
                : ASaveWithStageRules(AStageRuleOn("ready"), AStageRuleOn("unknown"));

            var subject = CreateSubject();
            var result = await subject.UpdateTeam(1, dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
                Assert.That((result.Result as BadRequestObjectResult)?.Value as string, Does.StartWith(expectedError));
                Assert.That(refinementSettings.Of(1), Is.Null);
                VerifyTeamSaved(Times.Never());
            }
        }

        [Test]
        public async Task UpdateTeam_SaveWithoutStageRules_NeverValidatesThem()
        {
            var team = new Team { Id = 1, DoneItemsCutoffDays = 180, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var dto = ASaveWithStageRules(AStageRuleOn("ready"), AStageRuleOn("refining"));
            dto.Refinement!.StageRules = null;

            var subject = CreateSubject();
            var result = await subject.UpdateTeam(1, dto);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
                forecastFilterRuleServiceMock.Verify(x => x.ValidateRuleSet(It.IsAny<WorkItemRuleSet>(), It.IsAny<WorkTrackingSystemConnection>()), Times.Never);
            }
        }

        private static TeamSettingDto ASaveWithStageRules(StageRuleDto ready, StageRuleDto beingRefined)
        {
            return new TeamSettingDto
            {
                WorkTrackingSystemConnectionId = 1,
                DoneItemsCutoffDays = 180,
                ThroughputHistory = 30,
                Refinement = new RefinementSettingsDto
                {
                    StageRules = new StageRulesDto { Ready = ready, BeingRefined = beingRefined },
                },
            };
        }

        private static StageRuleDto AStageRuleOn(string tag)
        {
            return new StageRuleDto
            {
                Mode = WorkItemRuleSet.ModeOr,
                Conditions =
                [
                    new WorkItemRuleCondition { FieldKey = "workitem.tags", Operator = "contains", Value = tag },
                    new WorkItemRuleCondition { FieldKey = "workitem.type", Operator = "equals", Value = "Bug" },
                ],
            };
        }

        private static string? ShapeOf(WorkItemRuleSet? rule)
            => rule is null
                ? null
                : $"{rule.Mode}: {string.Join(" | ", rule.Conditions.Select(condition => $"{condition.FieldKey} {condition.Operator} {condition.Value}"))}";

        [Test]
        public async Task UpdateTeam_ValidStateMappings_ReturnsOk()
        {
            var team = new Team { Id = 1, DoneItemsCutoffDays = 180, StoredOn = new WorkTrackingSystemConnection() };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(team);

            var dto = new TeamSettingDto
            {
                WorkTrackingSystemConnectionId = 1,
                DoneItemsCutoffDays = 180,
                ThroughputHistory = 30,
                StateMappings =
                [
                    new StateMappingDto { Name = "In Progress", States = ["Active", "Resolved"] }
                ]
            };

            var subject = CreateSubject();
            var result = await subject.UpdateTeam(1, dto);

            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        }

        public enum RefusedSetting
        {
            Baseline,
            StateMappings,
            Refinement,
            StalenessThreshold,
            CycleTime,
        }

        [TestCase(RefusedSetting.Baseline)]
        [TestCase(RefusedSetting.StateMappings)]
        [TestCase(RefusedSetting.Refinement)]
        [TestCase(RefusedSetting.StalenessThreshold)]
        [TestCase(RefusedSetting.CycleTime)]
        public async Task UpdateTeam_OneSettingOfAnOtherwiseValidSaveRefused_IsRefusedAndNothingIsSaved(RefusedSetting refused)
        {
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(new Team { Id = 1, DoneItemsCutoffDays = 180, StoredOn = new WorkTrackingSystemConnection() });
            var dto = AValidTeamSave();
            Spoil(dto, refused);

            var result = await RefusalFilterTestHelper.AnsweredThroughTheRefusalFilter(() => CreateSubject().UpdateTeam(1, dto));

            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
            VerifyTeamSaved(Times.Never());
        }

        // A high end of 55 is fine beside the default low end of 50, so only the stored 60 refuses it.
        [Test]
        public async Task UpdateTeam_ABandEndBelowTheStoredOtherEnd_IsRefusedNamingBothAndNothingIsSaved()
        {
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(new Team { Id = 1, DoneItemsCutoffDays = 180, StoredOn = new WorkTrackingSystemConnection() });
            var dto = AValidTeamSave();
            dto.Refinement = new RefinementSettingsDto { Band = new RefinementBandDto { HighPercentile = 55 } };
            var subject = CreateSubject();
            refinementSettings.Keep(1, new RefinementSettings { Band = new RefinementBand { LowPercentile = 60, HighPercentile = 95 } });

            var result = await RefusalFilterTestHelper.AnsweredThroughTheRefusalFilter(() => subject.UpdateTeam(1, dto));

            var refusal = result.Result as BadRequestObjectResult;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.Value, Has.Some.Contains("'60' to '55'"));
                VerifyTeamSaved(Times.Never());
            }
        }

        [Test]
        public async Task UpdateTeam_ACycleTimeEndingBeforeItStartsWithoutPremium_IsNotJudgedAndTheSaveGoesThrough()
        {
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(false);
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(new Team { Id = 1, DoneItemsCutoffDays = 180, StoredOn = new WorkTrackingSystemConnection() });
            var dto = AValidTeamSave();
            Spoil(dto, RefusedSetting.CycleTime);

            var result = await CreateSubject().UpdateTeam(1, dto);

            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        }

        [Test]
        public async Task UpdateTeam_NamingAParentOverrideSourceThisVersionDoesNotKnow_IsRefusedNamingTheSourcesItKnows()
        {
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(new Team { Id = 1, DoneItemsCutoffDays = 180, StoredOn = new WorkTrackingSystemConnection() });
            var dto = AValidTeamSave();
            dto.ParentOverrideSource = (SettingSource)7;

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdateTeam(1, dto);

            var refusal = result.Result as ObjectResult;
            var problem = refusal?.Value as ProblemDetails;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(400));
                Assert.That(problem?.Extensions["code"], Is.EqualTo("team-setting-source-unknown"));
                Assert.That(problem?.Title, Is.EqualTo("The Team names a source this version of Lighthouse does not know."));
                Assert.That(problem?.Detail, Is.EqualTo("The source of the Parent sources must be one of: ConnectionDefault, Own. Nothing was saved."));
            }

            VerifyTeamSaved(Times.Never());
        }

        // Moving a Team to another connection throws its Work Items away, so a save refused only after that
        // would lose them for nothing.
        [Test]
        public async Task UpdateTeam_MovedToAnotherConnectionWithAnEstimationSourceThisVersionDoesNotKnow_IsRefusedAndKeepsItsWorkItems()
        {
            var storedTeam = new Team { Id = 1, DoneItemsCutoffDays = 180, StoredOn = new WorkTrackingSystemConnection { Id = 1 } };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(storedTeam);
            var dto = AValidTeamSave();
            dto.WorkTrackingSystemConnectionId = 2;
            dto.EstimationSource = (SettingSource)99;

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdateTeam(1, dto);

            var refusal = result.Result as ObjectResult;
            var problem = refusal?.Value as ProblemDetails;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(400));
                Assert.That(problem?.Extensions["code"], Is.EqualTo("team-setting-source-unknown"));
                Assert.That(problem?.Title, Is.EqualTo("The Team names a source this version of Lighthouse does not know."));
                Assert.That(problem?.Detail, Is.EqualTo("The Estimation Field source must be one of: ConnectionDefault, Own. Nothing was saved."));
                Assert.That(storedTeam.WorkTrackingSystemConnectionId, Is.EqualTo(1));
            }

            workItemRepoMock.Verify(x => x.RemoveWorkItemsForTeam(It.IsAny<int>()), Times.Never);
            VerifyTeamSaved(Times.Never());
        }

        [Test]
        public async Task UpdateTeam_OwningAParentOverrideFieldItsConnectionDoesNotHave_IsRefused()
        {
            var connection = new WorkTrackingSystemConnection { Id = 1, Name = "Jira" };
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 5, DisplayName = "Caused by", Reference = "customfield_10500" });
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(new Team { Id = 1, DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = 1, StoredOn = connection });
            var dto = AValidTeamSave();
            dto.ParentOverrideSource = SettingSource.Own;
            dto.ParentOverrideAdditionalFieldDefinitionId = 9;

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdateTeam(1, dto);

            var refusal = result.Result as ObjectResult;
            var problem = refusal?.Value as ProblemDetails;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(400));
                Assert.That(problem?.Extensions["code"], Is.EqualTo("team-field-not-on-connection"));
                Assert.That(problem?.Title, Is.EqualTo("The Team names a field its connection does not have."));
                Assert.That(problem?.Detail, Is.EqualTo("One of the Parent sources is not an Additional Field of this Team's connection. Nothing was saved."));
            }

            VerifyTeamSaved(Times.Never());
        }

        [Test]
        public async Task UpdateTeam_OwningAParentOverrideFieldItsConnectionDoesNotHave_IsRefusedInTheWordsThisInstanceUses()
        {
            GivenThisInstanceCalls("Squad", "Squads", "Program", "Programs");
            var connection = new WorkTrackingSystemConnection { Id = 1, Name = "Jira" };
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(new Team { Id = 1, DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = 1, StoredOn = connection });
            var dto = AValidTeamSave();
            dto.ParentOverrideSource = SettingSource.Own;
            dto.ParentOverrideAdditionalFieldDefinitionId = 9;

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdateTeam(1, dto);

            var problem = (result.Result as ObjectResult)?.Value as ProblemDetails;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(problem?.Extensions["code"], Is.EqualTo("team-field-not-on-connection"));
                Assert.That(problem?.Title, Is.EqualTo("The Squad names a field its connection does not have."));
                Assert.That(problem?.Detail, Is.EqualTo("One of the Parent sources is not an Additional Field of this Squad's connection. Nothing was saved."));
            }
        }

        private void GivenThisInstanceCalls(string team, string teams, string portfolio, string portfolios)
            => terminologyServiceMock.Setup(x => x.GetAll()).Returns(
            [
                new TerminologyEntry { Id = 1, Key = "team", DefaultValue = "Team", Value = team },
                new TerminologyEntry { Id = 2, Key = "teams", DefaultValue = "Teams", Value = teams },
                new TerminologyEntry { Id = 3, Key = "portfolio", DefaultValue = "Portfolio", Value = portfolio },
                new TerminologyEntry { Id = 4, Key = "portfolios", DefaultValue = "Portfolios", Value = portfolios },
            ]);

        [Test]
        public async Task UpdateTeam_MovingToAnotherConnectionWhileOwningAFieldOfTheOldOne_IsRefused()
        {
            var dto = GivenATeamOwningCausedByMovesToAConnectionHolding(new AdditionalFieldDefinition { Id = 7, DisplayName = "Parent Link", Reference = "customfield_10014" });
            dto.ParentOverrideAdditionalFieldDefinitionId = 5;

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdateTeam(1, dto);

            var refusal = result.Result as ObjectResult;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(400));
                Assert.That((refusal?.Value as ProblemDetails)?.Extensions["code"], Is.EqualTo("team-field-not-on-connection"));
            }

            VerifyTeamSaved(Times.Never());
        }

        [Test]
        public async Task UpdateTeam_MovingToAnotherConnectionWhileOwningAnEstimationFieldOfTheOldOne_IsRefused()
        {
            var dto = GivenATeamOwningCausedByMovesToAConnectionHolding(new AdditionalFieldDefinition { Id = 7, DisplayName = "Parent Link", Reference = "customfield_10014" });
            dto.ParentOverrideSource = null;
            dto.EstimationSource = SettingSource.Own;
            dto.EstimationAdditionalFieldDefinitionId = 5;

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdateTeam(1, dto);

            var refusal = result.Result as ObjectResult;
            var problem = refusal?.Value as ProblemDetails;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.StatusCode, Is.EqualTo(400));
                Assert.That(problem?.Extensions["code"], Is.EqualTo("team-field-not-on-connection"));
                Assert.That(problem?.Detail, Is.EqualTo("The Estimation Field is not an Additional Field of this Team's connection. Nothing was saved."));
            }

            VerifyTeamSaved(Times.Never());
        }

        [Test]
        public async Task UpdateTeam_MovingToAnotherConnectionWhileOwningAFieldTheNewOneHas_IsAccepted()
        {
            var dto = GivenATeamOwningCausedByMovesToAConnectionHolding(new AdditionalFieldDefinition { Id = 7, DisplayName = "Parent Link", Reference = "customfield_10014" });
            dto.ParentOverrideAdditionalFieldDefinitionId = 7;

            var result = await CreateSubject().AnsweringWithProblemDetails().UpdateTeam(1, dto);

            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
        }

        private TeamSettingDto GivenATeamOwningCausedByMovesToAConnectionHolding(AdditionalFieldDefinition field)
        {
            var current = new WorkTrackingSystemConnection { Id = 1, Name = "Jira" };
            current.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 5, DisplayName = "Caused by", Reference = "customfield_10500" });
            var target = new WorkTrackingSystemConnection { Id = 2, Name = "Jira Treasury" };
            target.AdditionalFieldDefinitions.Add(field);
            connectionReaderMock.Setup(x => x.Find(2)).Returns(target);
            unitReaderMock.Setup(x => x.FindTeam(1)).Returns(new Team { Id = 1, DoneItemsCutoffDays = 180, WorkTrackingSystemConnectionId = 1, StoredOn = current });

            var dto = AValidTeamSave();
            dto.WorkTrackingSystemConnectionId = 2;
            dto.ParentOverrideSource = SettingSource.Own;
            return dto;
        }

        private static TeamSettingDto AValidTeamSave()
            => new()
            {
                WorkTrackingSystemConnectionId = 1,
                DoneItemsCutoffDays = 180,
                ThroughputHistory = 30,
                ToDoStates = ["New"],
                DoingStates = ["Active"],
                DoneStates = ["Done"],
            };

        private static void Spoil(TeamSettingDto dto, RefusedSetting refused)
        {
            switch (refused)
            {
                case RefusedSetting.Baseline:
                    dto.ProcessBehaviourChartBaselineStartDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-10);
                    dto.ProcessBehaviourChartBaselineEndDate = TestToday.FrozenNow.UtcDateTime.Date.AddDays(-1);
                    break;
                case RefusedSetting.StateMappings:
                    dto.StateMappings =
                    [
                        new StateMappingDto { Name = "Group A", States = ["Active"] },
                        new StateMappingDto { Name = "Group A", States = ["Done"] },
                    ];
                    break;
                case RefusedSetting.Refinement:
                    dto.Refinement = new RefinementSettingsDto { Cadence = new RefinementCadenceDto { Weekdays = ["Funday"] } };
                    break;
                case RefusedSetting.StalenessThreshold:
                    dto.StalenessThresholdDays = 400;
                    break;
                case RefusedSetting.CycleTime:
                    dto.CycleTimeDefinitions = [new CycleTimeDefinitionDto { Name = "Lead", StartState = "Done", EndState = "New" }];
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(refused), refused, "A setting this table does not know");
            }
        }

        private static Team CreateTeam(int id, string name)
        {
            return new Team { Id = id, Name = name };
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

        // Stands in for the settings service the way it answers for a stored Team: the request's changes land on
        // the Team the repository holds, so the rows here read what the controller made of the request.
        private UnitSaveOutcome SavedWith(int teamId, Action<Team> applyRequestedSettings)
        {
            if (unitReaderMock.Object.FindTeam(teamId) is not { } stored)
            {
                return new UnitSaveOutcome.UnitToSaveNotFound(UnitId.ForTeam(teamId));
            }

            applyRequestedSettings(stored);
            return new UnitSaveOutcome.UnitSaved(UnitId.ForTeam(teamId));
        }

        private void VerifyTeamSaved(Times times)
            => unitSettingsMock.Verify(x => x.SaveTeam(It.IsAny<int>(), It.IsAny<Action<Team>>(), It.IsAny<CancellationToken>()), times);

        private TeamController CreateSubject(Team[]? teams = null, Portfolio[]? portfolios = null)
        {
            teams ??= [];
            portfolios ??= [];

            unitReaderMock.Setup(x => x.AllTeams()).Returns(teams);
            portfolioRepositoryMock.Setup(x => x.AllWithoutForecasts()).Returns(portfolios);
            refinementSettings = new Lighthouse.Backend.Tests.TestDoubles.RefinementSettingsHeldInMemory();

            return new TeamController(new UnitController(new LeafUnitEndpoints(
                unitReaderMock.Object, connectionReaderMock.Object, unitStoreMock.Object, portfolioRepositoryMock.Object, workItemRepoMock.Object, unitSettingsMock.Object, blackoutPeriodServiceMock.Object, unitLifecycleMock.Object, rbacAdministrationServiceMock.Object, forecastFilterRuleServiceMock.Object, blockedItemServiceMock.Object, licenseServiceMock.Object, new Lighthouse.Backend.Tests.TestDoubles.FakeLighthouseClock(TestToday.FrozenNow), new OwnerSettingRefusals(connectionReaderMock.Object, terminologyServiceMock.Object),
                new Lighthouse.Backend.Tests.TestDoubles.LeafCapacityFromTheTeam(async id => unitReaderMock.Object.FindTeam(id) ?? (await unitSettingsMock.Object.ReadTeamSettings(id, CancellationToken.None) is TeamSettingsView.Found found ? found.Team : null)),
                new Lighthouse.Backend.Tests.TestDoubles.FeaturesHeldByTheUpperUnits(id => FeaturesHeldBy(id)),
                refinementSettings), null!, unitReaderMock.Object, null!, null!, null!));
        }
    }
}
