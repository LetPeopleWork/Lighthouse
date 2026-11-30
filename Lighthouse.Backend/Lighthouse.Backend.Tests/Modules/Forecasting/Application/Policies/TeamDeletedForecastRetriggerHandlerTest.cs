using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application.Policies;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Interfaces.Update;
using Moq;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application.Policies
{
    public class TeamDeletedForecastRetriggerHandlerTest
    {
        private Mock<IPortfolioUpdater> portfolioUpdaterMock;

        [SetUp]
        public void Setup()
        {
            portfolioUpdaterMock = new Mock<IPortfolioUpdater>();
        }

        [Test]
        public async Task HandleAsync_TriggersUpdateForEachAffectedPortfolio()
        {
            var subject = CreateSubject();

            await subject.HandleAsync(new UnitDeleted(UnitId.ForTeam(42), [UnitId.ForPortfolio(3), UnitId.ForPortfolio(7)]), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                portfolioUpdaterMock.Verify(x => x.TriggerUpdate(3), Times.Once);
                portfolioUpdaterMock.Verify(x => x.TriggerUpdate(7), Times.Once);
                portfolioUpdaterMock.Verify(x => x.TriggerUpdate(It.IsAny<int>()), Times.Exactly(2));
            }
        }

        [Test]
        public async Task HandleAsync_NoAffectedPortfolios_TriggersNoUpdate()
        {
            var subject = CreateSubject();

            await subject.HandleAsync(new UnitDeleted(UnitId.ForTeam(42), []), CancellationToken.None);

            portfolioUpdaterMock.Verify(x => x.TriggerUpdate(It.IsAny<int>()), Times.Never);
        }

        private TeamDeletedForecastRetriggerHandler CreateSubject()
        {
            return new TeamDeletedForecastRetriggerHandler(portfolioUpdaterMock.Object);
        }
    }
}
