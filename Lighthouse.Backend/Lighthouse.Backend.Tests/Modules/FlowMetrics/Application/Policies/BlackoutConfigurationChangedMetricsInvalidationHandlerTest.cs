using Lighthouse.Backend.Modules.FlowMetrics.Application;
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
        private Mock<IUnitMetrics> unitMetricsMock;

        [SetUp]
        public void SetUp()
        {
            unitReaderMock = new Mock<IUnitReader>();
            unitMetricsMock = new Mock<IUnitMetrics>();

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
                unitMetricsMock.Verify(x => x.DropRemembered(teamA), Times.Once);
                unitMetricsMock.Verify(x => x.DropRemembered(teamB), Times.Once);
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
                unitMetricsMock.Verify(x => x.DropRemembered(portfolioA), Times.Once);
                unitMetricsMock.Verify(x => x.DropRemembered(portfolioB), Times.Once);
            }
        }

        [Test]
        public async Task HandleAsync_NoTeamsOrPortfolios_DoesNotInvalidate()
        {
            var subject = CreateSubject();
            await subject.HandleAsync(new BlackoutConfigurationChanged(), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                unitMetricsMock.Verify(x => x.DropRemembered(It.IsAny<Team>()), Times.Never);
                unitMetricsMock.Verify(x => x.DropRemembered(It.IsAny<Portfolio>()), Times.Never);
            }
        }

        private BlackoutConfigurationChangedMetricsInvalidationHandler CreateSubject()
        {
            return new BlackoutConfigurationChangedMetricsInvalidationHandler(
                unitReaderMock.Object,
                unitMetricsMock.Object);
        }
    }
}
