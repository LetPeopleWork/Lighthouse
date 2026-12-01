using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>
    /// Until units have a table of their own, the Teams are the units of the Team level and the Portfolios those of the
    /// Portfolio level.
    /// </summary>
    public sealed class UpgradeNoteSources(LighthouseAppContext context) : IUpgradeNoteSources
    {
        public async Task<IReadOnlyList<NeedsItemTypesNote>> UnitsReadingNoTypes(CancellationToken cancellationToken)
        {
            var connectionNames = await ConnectionNames(cancellationToken);
            string NameOf(int connectionId) => connectionNames.GetValueOrDefault(connectionId, string.Empty);

            var teams = await context.Teams.AsNoTracking()
                .Where(team => team.NeedsItemTypes)
                .Select(team => new { team.Id, team.Name, team.WorkTrackingSystemConnectionId })
                .ToListAsync(cancellationToken);
            var portfolios = await context.Portfolios.AsNoTracking()
                .Where(portfolio => portfolio.NeedsItemTypes)
                .Select(portfolio => new { portfolio.Id, portfolio.Name, portfolio.WorkTrackingSystemConnectionId })
                .ToListAsync(cancellationToken);

            return
            [
                .. teams.Select(team => new NeedsItemTypesNote(UnitId.TeamLevel, team.Id, team.Name, NameOf(team.WorkTrackingSystemConnectionId))),
                .. portfolios.Select(portfolio => new NeedsItemTypesNote(UnitId.PortfolioLevel, portfolio.Id, portfolio.Name, NameOf(portfolio.WorkTrackingSystemConnectionId))),
            ];
        }

        public async Task<IReadOnlyDictionary<int, string>> ConnectionNames(CancellationToken cancellationToken)
            => await context.WorkTrackingSystemConnections.AsNoTracking()
                .ToDictionaryAsync(connection => connection.Id, connection => connection.Name, cancellationToken);
    }
}
