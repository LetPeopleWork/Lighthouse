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
        public async Task<IReadOnlyList<UnitReadingNoTypes>> UnitsReadingNoTypes(CancellationToken cancellationToken)
        {
            var teams = await context.Teams.AsNoTracking()
                .Where(team => team.NeedsItemTypes)
                .Select(team => new UnitReadingNoTypes(LevelId.Team, team.Id, team.Name, team.WorkTrackingSystemConnectionId))
                .ToListAsync(cancellationToken);
            var portfolios = await context.Portfolios.AsNoTracking()
                .Where(portfolio => portfolio.NeedsItemTypes)
                .Select(portfolio => new UnitReadingNoTypes(LevelId.Portfolio, portfolio.Id, portfolio.Name, portfolio.WorkTrackingSystemConnectionId))
                .ToListAsync(cancellationToken);

            return [.. teams, .. portfolios];
        }

        public async Task<IReadOnlyDictionary<int, string>> ConnectionNames(CancellationToken cancellationToken)
            => await context.WorkTrackingSystemConnections.AsNoTracking()
                .ToDictionaryAsync(connection => connection.Id, connection => connection.Name, cancellationToken);

        public async Task<IReadOnlyList<MovedItemNote>> MovedItems(CancellationToken cancellationToken)
        {
            var rows = await context.ItemsMovedAtUpgrade.AsNoTracking().ToListAsync(cancellationToken);

            return [.. rows
                .GroupBy(row => (row.ItemId, row.LostByUnitId))
                .Select(NoteOf)
                .OrderBy(note => note.ReferenceId, StringComparer.Ordinal)
                .ThenBy(note => note.LostByName, StringComparer.Ordinal)];
        }

        // Every row of one item and one losing unit repeats the item and the units; only the Delivery differs.
        private static MovedItemNote NoteOf(IEnumerable<ItemMovedAtUpgradeRecord> rows)
        {
            var first = rows.First();
            return new MovedItemNote(
                first.ItemReferenceId,
                first.ItemName,
                first.LostByName,
                first.HolderName,
                [.. rows.Select(row => row.LeftDeliveryName).OfType<string>().Order(StringComparer.Ordinal)]);
        }
    }
}
