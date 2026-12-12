using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    public class TeamDataServiceTest
    {
        private Mock<ITeamWorkItemRefresh> teamWorkItemRefreshMock;
        private Mock<IDomainEventDispatcher> domainEventDispatcherMock;

        private int idCounter = 0;

        [SetUp]
        public void Setup()
        {
            teamWorkItemRefreshMock = new Mock<ITeamWorkItemRefresh>();
            domainEventDispatcherMock = new Mock<IDomainEventDispatcher>();
            domainEventDispatcherMock
                .Setup(x => x.PublishAsync(It.IsAny<TeamDataRefreshed>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
        }

        [Test]
        public async Task ExecuteAsync_UpdatesWorkItemsForTeam()
        {
            var team = CreateTeam();

            var subject = CreateSubject();

            await subject.UpdateTeamData(team.OnItsConnection());

            teamWorkItemRefreshMock.Verify(x => x.UpdateWorkItemsForTeam(team.OnItsConnection()), Times.Once);
        }

        [Test]
        public async Task ExecuteAsync_PublishesTeamDataRefreshedForTeam()
        {
            var team = CreateTeam();

            var subject = CreateSubject();

            await subject.UpdateTeamData(team.OnItsConnection());

            domainEventDispatcherMock.Verify(
                x => x.PublishAsync(It.Is<TeamDataRefreshed>(e => e.TeamId == team.Id), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        private Team CreateTeam()
        {
            return new Team
            {
                Id = idCounter++,
                Name = "Team",
                ThroughputHistory = 7,
                StoredOn = new WorkTrackingSystemConnection
                {
                    WorkTrackingSystem = WorkTrackingSystems.AzureDevOps
                },
            };
        }

        private TeamDataService CreateSubject()
        {
            return new TeamDataService(Mock.Of<ILogger<TeamDataService>>(), teamWorkItemRefreshMock.Object, domainEventDispatcherMock.Object);
        }
    }
}
