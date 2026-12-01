using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Policies;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Update;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application.Policies
{
    [Category("contract-shape:bounded-change")]
    public class ConnectionFetchShapeChangedUpdateTriggerHandlerTest
    {
        private static readonly string[] EveryTeamThenEveryPortfolio = ["Team 11", "Team 12", "Portfolio 21", "Portfolio 22"];

        private Mock<IUnitRefresh> unitRefreshMock;
        private List<string> triggered;

        [SetUp]
        public void Setup()
        {
            triggered = [];
            unitRefreshMock = new Mock<IUnitRefresh>();
            unitRefreshMock.Setup(x => x.TriggerUpdate(It.IsAny<UnitId>())).Callback<UnitId>(unit => triggered.Add($"{(unit.IsTeam ? "Team" : "Portfolio")} {unit.Number}"));
        }

        [Test]
        public async Task HandleAsync_TriggersEveryTeamThenEveryPortfolioOnce()
        {
            var subject = CreateSubject();

            await subject.HandleAsync(new ConnectionFetchShapeChanged(5, [11, 12], [21, 22]), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(triggered, Is.EqualTo(EveryTeamThenEveryPortfolio));
                unitRefreshMock.Verify(x => x.TriggerUpdate(It.Is<UnitId>(unit => unit.IsTeam)), Times.Exactly(2));
                unitRefreshMock.Verify(x => x.TriggerUpdate(It.Is<UnitId>(unit => unit.IsPortfolio)), Times.Exactly(2));
            }

            unitRefreshMock.VerifyNoOtherCalls();
        }

        [Test]
        public async Task HandleAsync_OnlyPortfolios_TriggersNoTeam()
        {
            var subject = CreateSubject();

            await subject.HandleAsync(new ConnectionFetchShapeChanged(5, [], [21]), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                unitRefreshMock.Verify(x => x.TriggerUpdate(It.Is<UnitId>(unit => unit.IsTeam)), Times.Never);
                unitRefreshMock.Verify(x => x.TriggerUpdate(UnitId.ForPortfolio(21)), Times.Once);
            }
        }

        private ConnectionFetchShapeChangedUpdateTriggerHandler CreateSubject()
        {
            return new ConnectionFetchShapeChangedUpdateTriggerHandler(
                unitRefreshMock.Object,
                Mock.Of<ILogger<ConnectionFetchShapeChangedUpdateTriggerHandler>>());
        }
    }
}
