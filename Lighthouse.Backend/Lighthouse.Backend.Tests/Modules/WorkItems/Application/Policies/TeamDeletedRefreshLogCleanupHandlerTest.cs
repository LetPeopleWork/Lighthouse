using Lighthouse.Backend.Modules.WorkItems.Application.Policies;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application.Policies
{
    public class TeamDeletedRefreshLogCleanupHandlerTest
    {
        private Mock<IRefreshLogService> refreshLogServiceMock;

        [SetUp]
        public void Setup()
        {
            refreshLogServiceMock = new Mock<IRefreshLogService>();
        }

        [Test]
        public async Task HandleAsync_RemovesTeamRefreshLogsForDeletedTeam()
        {
            const int teamId = 17;

            var subject = CreateSubject();

            await subject.HandleAsync(new UnitDeleted(UnitId.ForTeam(teamId), []), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                refreshLogServiceMock.Verify(x => x.RemoveRefreshLogsForEntity(RefreshType.Team, teamId), Times.Once);
                refreshLogServiceMock.Verify(x => x.RemoveRefreshLogsForEntity(RefreshType.Portfolio, It.IsAny<int>()), Times.Never);
            }
        }

        [Test]
        public async Task HandleAsync_RemovesPortfolioRefreshLogsForDeletedPortfolio()
        {
            const int portfolioId = 12;

            var subject = CreateSubject();

            await subject.HandleAsync(new UnitDeleted(UnitId.ForPortfolio(portfolioId), []), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                refreshLogServiceMock.Verify(x => x.RemoveRefreshLogsForEntity(RefreshType.Portfolio, portfolioId), Times.Once);
                refreshLogServiceMock.Verify(x => x.RemoveRefreshLogsForEntity(RefreshType.Team, It.IsAny<int>()), Times.Never);
            }
        }

        private TeamDeletedRefreshLogCleanupHandler CreateSubject()
        {
            return new TeamDeletedRefreshLogCleanupHandler(refreshLogServiceMock.Object);
        }
    }
}
