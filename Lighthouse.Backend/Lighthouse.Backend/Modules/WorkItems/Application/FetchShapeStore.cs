using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class FetchShapeStore(IUnitFetchStateStore unitFetchStates, ILighthouseClock clock)
    {
        /// <summary>
        /// What this cycle would ask the tracker for, whether that differs from what the last completed
        /// cycle asked, and whether anybody caused the difference. The three travel together because the
        /// fingerprint that gets compared has to be the one that gets stored afterwards.
        ///
        /// The reason is not the same question as the mode. An instance that never recorded a fingerprint
        /// and one whose fingerprint moved both take the expensive path, but only the second was caused by
        /// anybody - blaming configuration for the first would be a lie.
        /// </summary>
        public sealed record FetchShape(string Fingerprint, bool Changed, string? Reason)
        {
            /// <summary>
            /// Asked of the base a team and a portfolio share, so there is one comparison rather than two.
            /// Nothing recorded reads as changed, which is what gives an instance upgrading into this
            /// release one full cycle.
            /// </summary>
            public static FetchShape Of(UnitOnItsConnection queryOwner, string? lastFetched)
            {
                var fingerprint = FetchFingerprint.For(queryOwner);
                var changed = lastFetched != fingerprint;
                var reason = changed && lastFetched != null ? SyncOutcome.ConfigurationChanged : null;

                return new FetchShape(fingerprint, changed, reason);
            }
        }

        public async Task<FetchShape> ForPortfolio(PortfolioOnItsConnection portfolioOnItsConnection)
            => FetchShape.Of(portfolioOnItsConnection, await unitFetchStates.LastFetched(UnitId.ForPortfolio(portfolioOnItsConnection.Portfolio.Id), CancellationToken.None));

        public async Task<FetchShape> ForTeam(TeamOnItsConnection teamOnItsConnection)
            => FetchShape.Of(teamOnItsConnection, await unitFetchStates.LastFetched(UnitId.ForTeam(teamOnItsConnection.Team.Id), CancellationToken.None));

        public async Task RecordPortfolioFetch(Portfolio portfolio, FetchShape fetchShape)
        {
            portfolio.RefreshUpdateTime(clock.Now.UtcDateTime);

            // Recorded beside UpdateTime, and only once the fetch it describes actually completed.
            await unitFetchStates.Record(UnitId.ForPortfolio(portfolio.Id), fetchShape.Fingerprint, CancellationToken.None);
        }

        public Task RecordTeamFetch(Team team, FetchShape fetchShape)
            => unitFetchStates.Record(UnitId.ForTeam(team.Id), fetchShape.Fingerprint, CancellationToken.None);
    }
}
