using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application.Policies;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application.Policies
{
    public class UnitItemsRefreshedMetricsInvalidationHandlerTest
    {
        private Mock<IUnitReader> unitReaderMock;
        private Mock<IPortfolioMetricsService> portfolioMetricsServiceMock;
        private Mock<IFeatureListReader> itemsMock;

        [SetUp]
        public void SetUp()
        {
            unitReaderMock = new Mock<IUnitReader>();
            portfolioMetricsServiceMock = new Mock<IPortfolioMetricsService>();
            itemsMock = new Mock<IFeatureListReader>();
            itemsMock.Setup(x => x.FeaturesOfUpperUnitWithoutTheirUpperUnits(It.IsAny<int>())).Returns([]);
            itemsMock.Setup(x => x.ParentsOf(It.IsAny<IReadOnlyCollection<string>>())).Returns([]);
        }

        [Test]
        public async Task HandleAsync_InvalidatesMetricsForThePortfolioCarriedByTheEvent()
        {
            var portfolio = new Portfolio { Id = 17, Name = "Release 1" };
            unitReaderMock.Setup(x => x.FindUpperUnit(portfolio.Id)).Returns(portfolio);

            var subject = CreateSubject();
            await subject.HandleAsync(new UnitItemsRefreshed(portfolio.Id), CancellationToken.None);

            portfolioMetricsServiceMock.Verify(x => x.InvalidatePortfolioMetrics(portfolio), Times.Once);
        }

        [Test]
        public async Task HandleAsync_AlsoInvalidatesEveryUnitAboveThatHoldsTheParentsOfItsItems()
        {
            var program = new Portfolio { Id = 30, Name = "Payments" };
            var initiative = new Portfolio { Id = 40, Name = "Checkout" };
            var valueStream = new Portfolio { Id = 50, Name = "Retail" };
            unitReaderMock.Setup(x => x.FindUpperUnit(program.Id)).Returns(program);
            unitReaderMock.Setup(x => x.FindUpperUnit(initiative.Id)).Returns(initiative);
            unitReaderMock.Setup(x => x.FindUpperUnit(valueStream.Id)).Returns(valueStream);
            AnItemOf(program.Id, parent: "I-1", heldBy: initiative.Id);
            AnItemOf(initiative.Id, parent: "V-1", heldBy: valueStream.Id);
            AnItemOf(valueStream.Id, parent: "I-1", heldBy: initiative.Id);

            var subject = CreateSubject();
            await subject.HandleAsync(new UnitItemsRefreshed(program.Id), CancellationToken.None);

            portfolioMetricsServiceMock.Verify(x => x.InvalidatePortfolioMetrics(program), Times.Once);
            portfolioMetricsServiceMock.Verify(x => x.InvalidatePortfolioMetrics(initiative), Times.Once);
            portfolioMetricsServiceMock.Verify(x => x.InvalidatePortfolioMetrics(valueStream), Times.Once);
        }

        [Test]
        public async Task HandleAsync_PortfolioNoLongerExists_DoesNotInvalidate()
        {
            unitReaderMock.Setup(x => x.FindUpperUnit(It.IsAny<int>())).Returns((Portfolio?)null);

            var subject = CreateSubject();
            await subject.HandleAsync(new UnitItemsRefreshed(99), CancellationToken.None);

            portfolioMetricsServiceMock.Verify(x => x.InvalidatePortfolioMetrics(It.IsAny<Portfolio>()), Times.Never);
        }

        private void AnItemOf(int unitId, string parent, int heldBy)
        {
            itemsMock.Setup(x => x.FeaturesOfUpperUnitWithoutTheirUpperUnits(unitId)).Returns([new Feature { ReferenceId = $"{unitId}-1", ParentReferenceId = parent }]);
            itemsMock.Setup(x => x.ParentsOf(It.Is<IReadOnlyCollection<string>>(references => references.SequenceEqual(new[] { parent }))))
                .Returns([new FeatureParent(parent, parent, string.Empty, [heldBy])]);
        }

        private UnitItemsRefreshedMetricsInvalidationHandler CreateSubject()
        {
            return new UnitItemsRefreshedMetricsInvalidationHandler(unitReaderMock.Object, itemsMock.Object, portfolioMetricsServiceMock.Object);
        }
    }
}
