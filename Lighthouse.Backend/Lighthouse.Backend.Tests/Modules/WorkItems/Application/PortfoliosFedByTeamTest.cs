using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// When a Team's work is refreshed, every Portfolio that Team does work for gets its remaining work refreshed too,
    /// and a Portfolio that needs a default size is given the connection it is stored on only when it first asks.
    /// </summary>
    [TestFixture]
    public class PortfoliosFedByTeamTest
    {
        private const int TheTeamsConnection = 5;
        private const int AnotherConnection = 8;

        [Test]
        public async Task A_Portfolio_on_the_connection_the_Team_was_just_read_from_is_refreshed_without_reading_the_connection_again()
        {
            var sea = new Sea().WithAPortfolio(100, onConnection: TheTeamsConnection);

            await sea.TheTeamIsRefreshed();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sea.TheDefaultSizedFeatureOf(100).FeatureWork.Sum(work => work.TotalWorkItems), Is.EqualTo(4),
                    "The Feature should carry its 4 default items, because its Portfolio is stored on the connection the Team came from. Hand the refresh that connection.");
                sea.Connections.Verify(reader => reader.Find(It.IsAny<int>()), Times.Never,
                    "The connection the Team was read with is already in hand, so it should not be read again.");
                sea.Features.Verify(repository => repository.Save(), Times.Once);
            }
        }

        [Test]
        public async Task Portfolios_that_share_another_connection_read_it_once_for_the_whole_refresh()
        {
            var sea = new Sea().WithAPortfolio(100, onConnection: AnotherConnection).WithAPortfolio(101, onConnection: AnotherConnection);
            sea.ConnectionReadAs(AnotherConnection, new WorkTrackingSystemConnection { Id = AnotherConnection });

            await sea.TheTeamIsRefreshed();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sea.TheDefaultSizedFeatureOf(100).IsUsingDefaultFeatureSize, Is.True,
                    "The Feature of the first Portfolio should be sized by the default, because its connection could be read.");
                Assert.That(sea.TheDefaultSizedFeatureOf(101).IsUsingDefaultFeatureSize, Is.True,
                    "The Feature of the second Portfolio should be sized by the default as well.");
                sea.Connections.Verify(reader => reader.Find(AnotherConnection), Times.Once,
                    "Two Portfolios on one connection should read it once. Keep the connection for the rest of the refresh.");
            }
        }

        [Test]
        public async Task A_Portfolio_whose_connection_is_gone_is_refreshed_but_given_no_default_size()
        {
            var sea = new Sea().WithAPortfolio(100, onConnection: AnotherConnection);
            sea.ConnectionReadAs(AnotherConnection, null);

            await sea.TheTeamIsRefreshed();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sea.TheDefaultSizedFeatureOf(100).IsUsingDefaultFeatureSize, Is.False,
                    "The Feature should not be sized by the default, because the connection its Portfolio lives on was deleted during the refresh.");
                sea.Features.Verify(repository => repository.Save(), Times.Once,
                    "The refresh should still save what it did change.");
            }
        }

        [Test]
        public async Task A_Portfolio_the_unit_reader_no_longer_finds_is_skipped()
        {
            var sea = new Sea().WithAPortfolio(100, onConnection: TheTeamsConnection).WithAPortfolioThatIsGone(101);

            await sea.TheTeamIsRefreshed();

            sea.Features.Verify(repository => repository.Save(), Times.Once,
                "Only the Portfolio that still exists should be refreshed. Skip a Portfolio id the reader no longer finds.");
        }

        private sealed class Sea
        {
            private readonly Team team = new() { Id = 1, Name = "Atlantic", WorkTrackingSystemConnectionId = TheTeamsConnection };
            private readonly Dictionary<int, Portfolio> portfolios = [];
            private readonly Dictionary<int, Feature> featureOf = [];
            private readonly List<int> portfolioIdsOfTheTeam = [];

            public Sea()
            {
                Features = new Mock<IFeatureRepository>();
                Features
                    .Setup(repository => repository.EveryFeatureOfPortfolio(It.IsAny<int>()))
                    .Returns((int portfolioId) => [featureOf[portfolioId]]);
                Features
                    .Setup(repository => repository.EveryFeatureClaimedBy(It.IsAny<int>()))
                    .Returns((int portfolioId) => [featureOf[portfolioId]]);
                Connections = new Mock<IConnectionReader>();
            }

            public Mock<IFeatureRepository> Features { get; }

            public Mock<IConnectionReader> Connections { get; }

            public Sea WithAPortfolio(int id, int onConnection)
            {
                portfolios[id] = new Portfolio
                {
                    Id = id,
                    Name = $"Portfolio {id}",
                    InfersDefaultFeatureSize = true,
                    DefaultAmountOfWorkItemsPerFeature = 4,
                    WorkTrackingSystemConnectionId = onConnection,
                };
                featureOf[id] = new Feature { ReferenceId = $"F-{id}", Name = $"F-{id}" };
                portfolioIdsOfTheTeam.Add(id);
                return this;
            }

            public Sea WithAPortfolioThatIsGone(int id)
            {
                portfolioIdsOfTheTeam.Add(id);
                return this;
            }

            public void ConnectionReadAs(int id, WorkTrackingSystemConnection? connection)
                => Connections.Setup(reader => reader.Find(id)).Returns(connection);

            public Feature TheDefaultSizedFeatureOf(int portfolioId) => featureOf[portfolioId];

            public async Task TheTeamIsRefreshed()
            {
                var featureWork = new Mock<IFeatureWorkReader>();
                featureWork.Setup(reader => reader.GetPortfolioIdsForTeam(team.Id)).Returns(portfolioIdsOfTheTeam);
                var units = new Mock<IUnitReader>();
                units.Setup(reader => reader.FindPortfolio(It.IsAny<int>())).Returns((int id) => portfolios.GetValueOrDefault(id));
                units.Setup(reader => reader.AllTeams()).Returns([team]);
                var items = new Mock<IWorkItemRepository>();
                items.Setup(repository => repository.ItemsWithParent(It.IsAny<string>())).Returns([]);
                var sizing = new DefaultFeatureSize(
                    Mock.Of<ILogger<DefaultFeatureSize>>(),
                    new FakeLighthouseClock(new DateTimeOffset(2026, 3, 2, 9, 0, 0, TimeSpan.Zero)),
                    new UpdateCancellationContext(),
                    new SizeGuessFromTheColumns(id => portfolios.GetValueOrDefault(id)),
                    Mock.Of<IPortfolioMetricsService>());
                var refresh = new RemainingWorkRefresh(Mock.Of<ILogger<RemainingWorkRefresh>>(), Features.Object, items.Object, units.Object, sizing);

                await new PortfoliosFedByTeam(featureWork.Object, units.Object, Connections.Object, refresh)
                    .UpdateRemainingWork(new TeamOnItsConnection(team, new WorkTrackingSystemConnection { Id = TheTeamsConnection }));
            }
        }
    }
}
