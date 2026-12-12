using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    public class TeamWorkItemRefresh(
        ILogger<TeamWorkItemRefresh> logger,
        TeamItemSync teamItemSync,
        PortfoliosFedByTeam portfoliosFedByTeam,
        IUnitStore unitStore,
        FetchShapeStore fetchShapes)
        : ITeamWorkItemRefresh
    {
        private SyncOutcome KeptBecauseItNeedsItemTypes(Unit unit)
        {
            logger.LogInformation("Not refreshing {UnitName}: it reads no item types, so its data is kept until one is ticked", unit.Name);
            return SyncOutcome.KeptBecauseItNeedsItemTypes;
        }

        public async Task<SyncOutcome> UpdateWorkItemsForTeam(TeamOnItsConnection teamOnItsConnection)
        {
            var team = teamOnItsConnection.Team;

            if (team.NeedsItemTypes)
            {
                return KeptBecauseItNeedsItemTypes(team);
            }

            logger.LogInformation("Updating Work Items for Team {TeamName}", team.Name);

            var fetchShape = await fetchShapes.ForTeam(teamOnItsConnection);

            var outcome = (await teamItemSync.RefreshWorkItems(teamOnItsConnection, fetchShape.Changed)) with { Reason = fetchShape.Reason };

            // What is left under a feature is the sum of its teams' open work, so a team that just
            // refreshed changes that sum for every portfolio it delivers into. A team reaches a portfolio
            // by working on one of its features and by nothing else.
            await portfoliosFedByTeam.UpdateRemainingWork(teamOnItsConnection);

            // The team half has no RefreshUpdateTime on this path, so this write has to save itself.
            await fetchShapes.RecordTeamFetch(team, fetchShape);
            await unitStore.SaveChanges();

            // Stryker disable once all: the team half of the same trace — the summary line, not this one, is what an operator reads.
            logger.LogDebug("Done Updating Work Items for Team {TeamName}", team.Name);

            return outcome;
        }
    }
}
