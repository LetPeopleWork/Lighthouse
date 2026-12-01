using Lighthouse.Backend.Modules.WorkItems.Contracts;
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
        private Mock<IUnitRefresh> unitRefreshMock;

        [SetUp]
        public void Setup()
        {
            unitRefreshMock = new Mock<IUnitRefresh>();
        }

        [Test]
        public async Task HandleAsync_TriggersUpdateForEachAffectedPortfolio()
        {
            var subject = CreateSubject();

            await subject.HandleAsync(new UnitDeleted(UnitId.ForTeam(42), [UnitId.ForPortfolio(3), UnitId.ForPortfolio(7)]), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                unitRefreshMock.Verify(x => x.TriggerUpdate(UnitId.ForPortfolio(3)), Times.Once);
                unitRefreshMock.Verify(x => x.TriggerUpdate(UnitId.ForPortfolio(7)), Times.Once);
                unitRefreshMock.Verify(x => x.TriggerUpdate(It.IsAny<UnitId>()), Times.Exactly(2));
            }
        }

        [Test]
        public async Task HandleAsync_NoAffectedPortfolios_TriggersNoUpdate()
        {
            var subject = CreateSubject();

            await subject.HandleAsync(new UnitDeleted(UnitId.ForTeam(42), []), CancellationToken.None);

            unitRefreshMock.Verify(x => x.TriggerUpdate(It.IsAny<UnitId>()), Times.Never);
        }

        private TeamDeletedForecastRetriggerHandler CreateSubject()
        {
            return new TeamDeletedForecastRetriggerHandler(unitRefreshMock.Object);
        }
    }
}
