using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class PortfoliosFedByTeam(
        IFeatureWorkReader featureWork,
        IUnitReader unitReader,
        IConnectionReader connectionReader,
        RemainingWorkRefresh remainingWorkRefresh)
    {
        public async Task UpdateRemainingWork(TeamOnItsConnection teamOnItsConnection)
        {
            var team = teamOnItsConnection.Team;

            var connectionsRead = new Dictionary<int, WorkTrackingSystemConnection?> { [teamOnItsConnection.Connection.Id] = teamOnItsConnection.Connection };

            foreach (var portfolioId in featureWork.GetPortfolioIdsForTeam(team.Id))
            {
                var portfolio = unitReader.FindPortfolio(portfolioId);

                if (portfolio != null)
                {
                    await remainingWorkRefresh.UpdateRemainingWorkForPortfolio(
                        portfolio,
                        new Lazy<PortfolioOnItsConnection?>(() => OnItsConnection(portfolio, connectionsRead)));
                }
            }
        }

        // Most Portfolios need no default size, and those that do often share a connection, so each one is read when it
        // is first needed and then kept for the rest of the refresh.
        private PortfolioOnItsConnection? OnItsConnection(Portfolio portfolio, Dictionary<int, WorkTrackingSystemConnection?> connectionsRead)
        {
            var connectionId = portfolio.WorkTrackingSystemConnectionId;

            if (!connectionsRead.TryGetValue(connectionId, out var connection))
            {
                connection = connectionReader.Find(connectionId);
                connectionsRead[connectionId] = connection;
            }

            return connection is null ? null : new PortfolioOnItsConnection(portfolio, connection);
        }
    }
}
