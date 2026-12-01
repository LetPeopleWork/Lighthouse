using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application.Policies;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application.Policies
{
    public class PortfolioFeaturesRefreshedMetricsInvalidationHandlerTest
    {
        private Mock<IUnitReader> unitReaderMock;
        private Mock<IPortfolioMetricsService> portfolioMetricsServiceMock;

        [SetUp]
        public void SetUp()
        {
            unitReaderMock = new Mock<IUnitReader>();
            portfolioMetricsServiceMock = new Mock<IPortfolioMetricsService>();
        }

        [Test]
        public async Task HandleAsync_InvalidatesMetricsForThePortfolioCarriedByTheEvent()
        {
            var portfolio = new Portfolio { Id = 17, Name = "Release 1" };
            unitReaderMock.Setup(x => x.FindPortfolio(portfolio.Id)).Returns(portfolio);

            var subject = CreateSubject();
            await subject.HandleAsync(new PortfolioFeaturesRefreshed(portfolio.Id), CancellationToken.None);

            portfolioMetricsServiceMock.Verify(x => x.InvalidatePortfolioMetrics(portfolio), Times.Once);
        }

        [Test]
        public async Task HandleAsync_PortfolioNoLongerExists_DoesNotInvalidate()
        {
            unitReaderMock.Setup(x => x.FindPortfolio(It.IsAny<int>())).Returns((Portfolio?)null);

            var subject = CreateSubject();
            await subject.HandleAsync(new PortfolioFeaturesRefreshed(99), CancellationToken.None);

            portfolioMetricsServiceMock.Verify(x => x.InvalidatePortfolioMetrics(It.IsAny<Portfolio>()), Times.Never);
        }

        private PortfolioFeaturesRefreshedMetricsInvalidationHandler CreateSubject()
        {
            return new PortfolioFeaturesRefreshedMetricsInvalidationHandler(unitReaderMock.Object, portfolioMetricsServiceMock.Object);
        }
    }
}
