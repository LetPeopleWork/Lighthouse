using Lighthouse.Backend.Modules.Forecasting.Application.Policies;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application.Policies
{
    /// <summary>
    /// A refresh request forgets the forecast inputs of every Portfolio a Team works for, a Portfolio's own inputs, and
    /// nothing for a unit on any other level.
    /// </summary>
    public class UnitRefreshRequestedForecastInputsInvalidationHandlerTest
    {
        private Mock<IPortfolioRepository> portfolioRepositoryMock;

        private Mock<IForecastInputFingerprintStore> fingerprintStoreMock;

        private List<IReadOnlyCollection<UnitId>> invalidated;

        [SetUp]
        public void Setup()
        {
            portfolioRepositoryMock = new Mock<IPortfolioRepository>();
            fingerprintStoreMock = new Mock<IForecastInputFingerprintStore>();
            invalidated = [];
            fingerprintStoreMock.Setup(store => store.Invalidate(It.IsAny<IReadOnlyCollection<UnitId>>(), It.IsAny<CancellationToken>()))
                .Callback<IReadOnlyCollection<UnitId>, CancellationToken>((portfolios, _) => invalidated.Add(portfolios))
                .Returns(Task.CompletedTask);
        }

        [Test]
        public async Task A_Teams_request_forgets_the_inputs_of_every_Portfolio_the_Team_works_for()
        {
            portfolioRepositoryMock.Setup(repository => repository.GetPortfolioIdsForTeam(42)).Returns(new List<int> { 3, 7 });

            await CreateSubject().HandleAsync(new UnitRefreshRequested(UnitId.ForTeam(42)), CancellationToken.None);

            Assert.That(invalidated, Has.Count.EqualTo(1));
            Assert.That(invalidated[0], Is.EqualTo(new[] { UnitId.ForPortfolio(3), UnitId.ForPortfolio(7) }));
        }

        [Test]
        public async Task A_Portfolios_request_forgets_its_own_inputs_and_asks_for_no_Team()
        {
            await CreateSubject().HandleAsync(new UnitRefreshRequested(UnitId.ForPortfolio(5)), CancellationToken.None);

            Assert.That(invalidated, Has.Count.EqualTo(1));
            Assert.That(invalidated[0], Is.EqualTo(new[] { UnitId.ForPortfolio(5) }));
            portfolioRepositoryMock.Verify(repository => repository.GetPortfolioIdsForTeam(It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task A_request_for_a_unit_on_another_level_forgets_nothing()
        {
            await CreateSubject().HandleAsync(new UnitRefreshRequested(new UnitId("Programme", 5)), CancellationToken.None);

            Assert.That(invalidated, Is.Empty);
            portfolioRepositoryMock.Verify(repository => repository.GetPortfolioIdsForTeam(It.IsAny<int>()), Times.Never);
        }

        private UnitRefreshRequestedForecastInputsInvalidationHandler CreateSubject()
            => new(portfolioRepositoryMock.Object, fingerprintStoreMock.Object);
    }
}
