using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application.Policies;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application.Policies
{
    public class BlackoutConfigurationChangedMetricsInvalidationHandlerTest
    {
        private Mock<IUnitReader> unitReaderMock;
        private Mock<ITeamMetricsService> teamMetricsServiceMock;
        private Mock<IPortfolioMetricsService> portfolioMetricsServiceMock;

        [SetUp]
        public void SetUp()
        {
            unitReaderMock = new Mock<IUnitReader>();
            teamMetricsServiceMock = new Mock<ITeamMetricsService>();
            portfolioMetricsServiceMock = new Mock<IPortfolioMetricsService>();

            unitReaderMock.Setup(x => x.AllTeams()).Returns([]);
            unitReaderMock.Setup(x => x.AllPortfolios()).Returns([]);
        }

        [Test]
        public async Task HandleAsync_InvalidatesMetricsForEveryTeam()
        {
            var teamA = new Team { Id = 1, Name = "Alpha" };
            var teamB = new Team { Id = 2, Name = "Beta" };
            unitReaderMock.Setup(x => x.AllTeams()).Returns([teamA, teamB]);

            var subject = CreateSubject();
            await subject.HandleAsync(new BlackoutConfigurationChanged(), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                teamMetricsServiceMock.Verify(x => x.InvalidateTeamMetrics(teamA), Times.Once);
                teamMetricsServiceMock.Verify(x => x.InvalidateTeamMetrics(teamB), Times.Once);
            }
        }

        [Test]
        public async Task HandleAsync_InvalidatesMetricsForEveryPortfolio()
        {
            var portfolioA = new Portfolio { Id = 10, Name = "Release 1" };
            var portfolioB = new Portfolio { Id = 11, Name = "Release 2" };
            unitReaderMock.Setup(x => x.AllPortfolios()).Returns([portfolioA, portfolioB]);

            var subject = CreateSubject();
            await subject.HandleAsync(new BlackoutConfigurationChanged(), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                portfolioMetricsServiceMock.Verify(x => x.InvalidatePortfolioMetrics(portfolioA), Times.Once);
                portfolioMetricsServiceMock.Verify(x => x.InvalidatePortfolioMetrics(portfolioB), Times.Once);
            }
        }

        [Test]
        public async Task HandleAsync_NoTeamsOrPortfolios_DoesNotInvalidate()
        {
            var subject = CreateSubject();
            await subject.HandleAsync(new BlackoutConfigurationChanged(), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                teamMetricsServiceMock.Verify(x => x.InvalidateTeamMetrics(It.IsAny<Team>()), Times.Never);
                portfolioMetricsServiceMock.Verify(x => x.InvalidatePortfolioMetrics(It.IsAny<Portfolio>()), Times.Never);
            }
        }

        private BlackoutConfigurationChangedMetricsInvalidationHandler CreateSubject()
        {
            return new BlackoutConfigurationChangedMetricsInvalidationHandler(
                unitReaderMock.Object,
                teamMetricsServiceMock.Object,
                portfolioMetricsServiceMock.Object);
        }
    }
}
