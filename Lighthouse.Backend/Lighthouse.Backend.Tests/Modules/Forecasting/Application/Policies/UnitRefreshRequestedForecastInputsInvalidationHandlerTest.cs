using Lighthouse.Backend.Modules.WorkItems.Contracts;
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
        private static readonly int[] OneTeam = [42];

        private static readonly int[] TwoTeams = [42, 43];

        private Mock<IFeatureWorkReader> featureWorkMock;

        private Mock<IForecastInputFingerprintStore> fingerprintStoreMock;

        private List<IReadOnlyCollection<UnitId>> invalidated;

        [SetUp]
        public void Setup()
        {
            featureWorkMock = new Mock<IFeatureWorkReader>();
            fingerprintStoreMock = new Mock<IForecastInputFingerprintStore>();
            invalidated = [];
            fingerprintStoreMock.Setup(store => store.Invalidate(It.IsAny<IReadOnlyCollection<UnitId>>(), It.IsAny<CancellationToken>()))
                .Callback<IReadOnlyCollection<UnitId>, CancellationToken>((portfolios, _) => invalidated.Add(portfolios))
                .Returns(Task.CompletedTask);
        }

        [Test]
        public async Task A_Teams_request_forgets_the_inputs_of_every_Portfolio_the_Team_works_for()
        {
            featureWorkMock.Setup(repository => repository.GetPortfolioIdsForTeams(OneTeam)).Returns(new List<int> { 3, 7 });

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
            featureWorkMock.Verify(repository => repository.GetPortfolioIdsForTeams(It.IsAny<IReadOnlyCollection<int>>()), Times.Never);
        }

        [Test]
        public async Task A_request_for_several_units_forgets_every_Portfolio_concerned_once_and_in_one_go()
        {
            featureWorkMock.Setup(repository => repository.GetPortfolioIdsForTeams(TwoTeams)).Returns(new List<int> { 3, 7 });

            await CreateSubject().HandleAsync(new UnitRefreshRequested(UnitId.ForTeam(42), UnitId.ForTeam(43), UnitId.ForPortfolio(7), UnitId.ForPortfolio(9)), CancellationToken.None);

            Assert.That(invalidated, Has.Count.EqualTo(1));
            Assert.That(invalidated[0], Is.EquivalentTo(new[] { UnitId.ForPortfolio(3), UnitId.ForPortfolio(7), UnitId.ForPortfolio(9) }));
        }

        [Test]
        public async Task A_request_for_a_unit_on_another_level_forgets_nothing()
        {
            await CreateSubject().HandleAsync(new UnitRefreshRequested(new UnitId(new LevelId(0), 5)), CancellationToken.None);

            Assert.That(invalidated, Is.Empty);
            featureWorkMock.Verify(repository => repository.GetPortfolioIdsForTeams(It.IsAny<IReadOnlyCollection<int>>()), Times.Never);
        }

        private UnitRefreshRequestedForecastInputsInvalidationHandler CreateSubject()
            => new(featureWorkMock.Object, fingerprintStoreMock.Object);
    }
}
