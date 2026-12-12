using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Background;
using Lighthouse.Backend.Modules.Forecasting.Application.Policies;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application.Policies
{
    /// <summary>
    /// The simulation draws each day's throughput from the first few Features in order, so handing the
    /// order over - or giving it back - moves every date. Without this handler the places move and the
    /// dates do not, which is the one failure mode indistinguishable from success on a feature whose
    /// promise is "the forecast follows your priority".
    /// </summary>
    public class FeatureOrderingPolicyChangedForecastTriggerHandlerTest : UpdateServiceTestBase
    {
        private readonly List<Feature> arrangedFeatures = [];

        private void Hold(Portfolio portfolio, Feature feature)
        {
            feature.IsHeldBy(portfolio);
            arrangedFeatures.Add(feature);
        }

        private List<Feature> FeaturesHeldBy(Portfolio portfolio) => [.. arrangedFeatures.Where(feature => feature.Portfolios.Exists(owner => owner.Id == portfolio.Id))];

        private const int SiblingTeamId = 42;

        private Mock<IRepository<Portfolio>> portfolioRepositoryMock;
        private Mock<IPortfolioRepository> portfolioCatalogueMock;
        private Mock<IFeatureWorkReader> featureWorkMock;
        private Mock<IForecastUpdater> forecastUpdaterMock;
        private Mock<IForecastService> forecastServiceMock;
        private Mock<IUpdateStatusStore> updateStatusStoreMock;
        private Mock<IDomainEventDispatcher> domainEventDispatcherMock;
        private ForecastLane forecastLane;

        [TearDown]
        public void TearDown()
        {
            forecastLane.Dispose();
        }

        [SetUp]
        public void SetUp()
        {
            arrangedFeatures.Clear();

            portfolioRepositoryMock = new Mock<IRepository<Portfolio>>();
            portfolioCatalogueMock = new Mock<IPortfolioRepository>();
            featureWorkMock = new Mock<IFeatureWorkReader>();
            forecastUpdaterMock = new Mock<IForecastUpdater>();
            forecastServiceMock = ForecastServiceDoubles.AnsweringComputed();
            updateStatusStoreMock = new Mock<IUpdateStatusStore>();

            domainEventDispatcherMock = new Mock<IDomainEventDispatcher>();
            domainEventDispatcherMock
                .Setup(d => d.PublishAsync(It.IsAny<PortfolioForecastsUpdated>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var refreshLogServiceMock = new Mock<IRefreshLogService>();
            refreshLogServiceMock.Setup(l => l.LogRefreshAsync(It.IsAny<RefreshLog>())).Returns(Task.CompletedTask);

            SetupServiceProviderMock(portfolioRepositoryMock.Object);
            SetupServiceProviderMock(portfolioCatalogueMock.Object);
            SetupServiceProviderMock(featureWorkMock.Object);
            SetupServiceProviderMock(forecastServiceMock.Object);
            SetupServiceProviderMock(refreshLogServiceMock.Object);
            SetupServiceProviderMock(Mock.Of<IWriteBackTriggerService>());
            SetupServiceProviderMock(Mock.Of<IAppSettingService>());
            SetupServiceProviderMock(Clocks.SystemUtc);

            forecastLane = new ForecastLane(new ForecastSimulationLimits(1, 1) { CoresSeen = 2 });
            SetupServiceProviderMock(forecastLane);
        }

        [Test]
        public async Task HandleAsync_GivingTheOrderBack_RefreshesEveryPortfoliosForecast()
        {
            GivenThePortfolios(1, 2, 3);

            await WhenTheOrderChangesTo(FeatureOrderingPolicy.SourceOrder);

            using (Assert.EnterMultipleScope())
            {
                forecastUpdaterMock.Verify(u => u.TriggerImmediateUpdate(1), Times.Once);
                forecastUpdaterMock.Verify(u => u.TriggerImmediateUpdate(2), Times.Once);
                forecastUpdaterMock.Verify(u => u.TriggerImmediateUpdate(3), Times.Once);
                forecastUpdaterMock.Verify(u => u.TriggerImmediateUpdate(It.IsAny<int>()), Times.Exactly(3));
            }
        }

        // Skipping this one looks safe, because seeding the ranks from the sequence already on screen
        // cannot move anybody. That only holds the first time - taking the order over again, after the
        // work tracking system has re-ranked everything underneath, moves plenty.
        [Test]
        public async Task HandleAsync_TakingTheOrderOver_AlsoRefreshesEveryPortfoliosForecast()
        {
            GivenThePortfolios(1, 2);

            await WhenTheOrderChangesTo(FeatureOrderingPolicy.ManualOrder);

            using (Assert.EnterMultipleScope())
            {
                forecastUpdaterMock.Verify(u => u.TriggerImmediateUpdate(1), Times.Once);
                forecastUpdaterMock.Verify(u => u.TriggerImmediateUpdate(2), Times.Once);
            }
        }

        [Test]
        public async Task HandleAsync_AnInstanceWithNoPortfolios_RefreshesNothing()
        {
            GivenThePortfolios();

            await WhenTheOrderChangesTo(FeatureOrderingPolicy.ManualOrder);

            forecastUpdaterMock.Verify(u => u.TriggerImmediateUpdate(It.IsAny<int>()), Times.Never);
        }

        /// <summary>
        /// A person changed the order and is watching for the dates to move, so this must not queue up
        /// behind a refresh they did not ask for. The real updater is used rather than a stand-in: with a
        /// sibling Team of the same Portfolio still queued, the ordinary route parks the forecast until
        /// that Team lands, and only the immediate route runs it now.
        /// </summary>
        [Test]
        public async Task HandleAsync_AChangeToTheOrderOfFeatures_ForecastsStraightAwayEvenMidRefresh()
        {
            var portfolio = APortfolioWorkedOnBy(new Team { Name = "Sibling Team", Id = SiblingTeamId });
            GivenTheOnlyPortfolioIs(portfolio);
            GivenTheSiblingTeamStandsQueued();

            await WhenTheOrderChangesTo(FeatureOrderingPolicy.ManualOrder, ARealForecastUpdater());

            forecastServiceMock.Verify(f => f.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        private void GivenThePortfolios(params int[] portfolioIds)
        {
            portfolioCatalogueMock.Setup(r => r.AllIds()).Returns(portfolioIds);
        }

        private void GivenTheOnlyPortfolioIs(Portfolio portfolio)
        {
            portfolioCatalogueMock.Setup(r => r.AllIds()).Returns([portfolio.Id]);
            portfolioRepositoryMock.Setup(r => r.GetById(portfolio.Id)).Returns(portfolio);
            portfolioCatalogueMock.Setup(r => r.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            featureWorkMock.Setup(r => r.TeamIdsOf(portfolio.Id)).Returns(Feature.LeafUnitIdsOf(FeaturesHeldBy(portfolio)).ToList());
        }

        private void GivenTheSiblingTeamStandsQueued()
        {
            updateStatusStoreMock
                .Setup(s => s.HasQueuedWork(It.Is<IReadOnlyCollection<UpdateKey>>(
                    keys => keys.Contains(new UpdateKey(UpdateType.Team, SiblingTeamId)))))
                .Returns(true);
        }

        private Portfolio APortfolioWorkedOnBy(Team team)
        {
            var feature = new Feature { Name = "Feature", Id = 1 };
            feature.FeatureWork.Add(new FeatureWork(team, 3, 5, feature));

            var portfolio = new Portfolio { Name = "Portfolio", Id = 1, UpdateTime = Now };
            Hold(portfolio, feature);

            return portfolio;
        }

        private ForecastUpdater ARealForecastUpdater()
        {
            return new ForecastUpdater(
                Mock.Of<ILogger<ForecastUpdater>>(),
                ServiceScopeFactory,
                UpdateQueueService,
                domainEventDispatcherMock.Object,
                updateStatusStoreMock.Object,
                new UpdateCancellationContext(),
                Time);
        }

        private Task WhenTheOrderChangesTo(FeatureOrderingPolicy policy)
        {
            return WhenTheOrderChangesTo(policy, forecastUpdaterMock.Object);
        }

        private Task WhenTheOrderChangesTo(FeatureOrderingPolicy policy, IForecastUpdater forecastUpdater)
        {
            var subject = new FeatureOrderingPolicyChangedForecastTriggerHandler(
                portfolioCatalogueMock.Object,
                forecastUpdater);

            return subject.HandleAsync(new FeatureOrderingPolicyChanged(policy), CancellationToken.None);
        }
    }
}
