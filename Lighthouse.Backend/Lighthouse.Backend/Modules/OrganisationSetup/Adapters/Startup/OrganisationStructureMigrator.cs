using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Seeding;
using Microsoft.EntityFrameworkCore;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup
{
    /// <summary>
    /// Builds the two levels and every connection's type mapping on the first start after the upgrade, in one
    /// transaction that is checked before it commits, and gives every unit its share of its level's list. Later
    /// starts leave the structure alone and read again, within its connection's list, every unit the previous
    /// release edited or added. A later start that finds Portfolios while the level above is removed adds that level
    /// back, because a previous release, rolled back to, knows nothing of removed levels and may have created them.
    /// </summary>
    public sealed class OrganisationStructureMigrator(
        LighthouseAppContext context,
        IOrganisationStructureStore structureStore,
        IConnectionMappingStore mappingStore,
        LevelAddBack levelAddBack,
        ConnectionMappingSweep sweep,
        ILighthouseClock clock,
        ILogger<OrganisationStructureMigrator> logger) : ISeeder
    {
        public async Task Seed()
        {
            await BuildOrReadAgain();
            await sweep.Run(CancellationToken.None);
        }

        private async Task BuildOrReadAgain()
        {
            if (await structureStore.Load(CancellationToken.None) is { } structure)
            {
                logger.LogDebug("The organisation structure exists already; reading again the units an older release changed");
                await AddTheLevelAboveBackForPortfoliosWithoutIt(structure);
                await ReadAgainTheUnitsAnOlderReleaseChanged();
                return;
            }

            if (context.ChangeTracker.HasChanges())
            {
                throw new InvalidOperationException(
                    "The upgrade to levels did not start: the shared database context holds changes an earlier start-up step staged and did not save, "
                    + "and the upgrade would either commit or discard them. Save them in the step that staged them before the organisation structure is built.");
            }

            // Postgres runs with a retrying execution strategy, which refuses a user-initiated transaction
            // unless the whole unit of work is handed to it.
            var strategy = context.Database.CreateExecutionStrategy();
            try
            {
                await strategy.ExecuteAsync(TheFirstUpgrade);
            }
            catch (DbUpdateException exception)
            {
                context.ChangeTracker.Clear();
                if (await structureStore.Load(CancellationToken.None) is null)
                {
                    throw;
                }

                logger.LogInformation(exception, "Another instance built the organisation structure first; using its levels and mappings");
            }
        }

        private async Task TheFirstUpgrade()
        {
            // The context was empty when the upgrade began, so this drops only what a failed earlier attempt of
            // this upgrade staged before the execution strategy retried it.
            context.ChangeTracker.Clear();
            await using var transaction = await context.Database.BeginTransactionAsync();

            var units = await context.Set<Unit>().AsNoTracking().ToListAsync();
            var teams = units.OfType<Team>().ToList();
            var portfolios = units.OfType<Portfolio>().ToList();
            var connections = await context.WorkTrackingSystemConnections.AsNoTracking().ToListAsync();
            var terminology = await context.TerminologyEntries.AsNoTracking().ToListAsync();

            var plan = OrganisationStructureMigrationPlan.From(teams, portfolios, connections, TerminologyWords.From(terminology));

            await structureStore.Save(plan.TheStructure(), CancellationToken.None);

            foreach (var mapping in plan.TheConnectionMappings())
            {
                await mappingStore.Save(mapping, CancellationToken.None);
            }

            var lost = TypesNoLevelLists([.. teams, .. portfolios], await mappingStore.All(CancellationToken.None));
            if (lost.Count > 0)
            {
                // Disposing the transaction without committing rolls every write of this upgrade back.
                throw new InvalidOperationException(
                    "The upgrade to levels stopped and changed nothing: its check that every unit keeps all its item types failed for "
                    + string.Join("; ", lost) + ". "
                    + "Each type a Team or Portfolio reads must be listed on its level of its connection. Restore the previous release to keep working "
                    + "and report this message with the units it names.");
            }

            await GiveEveryUnitItsSubset(plan);

            await transaction.CommitAsync();
            logger.LogInformation("Built the organisation structure: {Levels} levels, {Connections} connection mappings",
                plan.Levels.Count, plan.Mappings.Select(mapping => mapping.ConnectionId).Distinct().Count());
        }

        private async Task AddTheLevelAboveBackForPortfoliosWithoutIt(OrganisationStructure structure)
        {
            if (structure.Holds(LevelId.Portfolio) || !await context.Set<Unit>().OfType<Portfolio>().AnyAsync())
            {
                return;
            }

            var outcome = await levelAddBack.AddLevelAbove();
            logger.LogWarning("Found Portfolios while the level above the Teams was removed, so it was added back with its seeded words: {Outcome}", outcome);
        }

        private async Task GiveEveryUnitItsSubset(OrganisationStructureMigrationPlan plan)
        {
            foreach (var unit in await EveryUnit())
            {
                plan.SubsetOf(unit)?.ApplyTo(unit);
            }

            await context.SaveChangesAsync();
        }

        // The previous release writes only WorkItemTypes, so a unit it edited or created reads differently from
        // what this release wrote. The list of its connection is never widened: a type it does not hold is dropped
        // from the unit, and the drop is recorded so it can be shown.
        private async Task ReadAgainTheUnitsAnOlderReleaseChanged()
        {
            var trackers = await context.WorkTrackingSystemConnections.AsNoTracking()
                .ToDictionaryAsync(connection => connection.Id, connection => connection.WorkTrackingSystem);

            // A unit only this release wrote is left as it is: an admin may have narrowed it below its level's list,
            // and a type added back to that list later is not ticked again for it.
            foreach (var unit in (await EveryUnit()).Where(unit => trackers.ContainsKey(unit.WorkTrackingSystemConnectionId) && unit.AnOlderReleaseChangedItsTypes()))
            {
                var mapping = await mappingStore.ForConnection(unit.WorkTrackingSystemConnectionId, CancellationToken.None);
                var subset = PlannedSubset.Within(mapping, unit, trackers[unit.WorkTrackingSystemConnectionId]);
                if (subset.IsReadBy(unit))
                {
                    continue;
                }

                RecordTheTypesItLoses(unit, subset);
                subset.ApplyTo(unit);
            }

            await context.SaveChangesAsync();
        }

        private async Task<List<Unit>> EveryUnit()
            => await context.Set<Unit>().ToListAsync();

        private void RecordTheTypesItLoses(Unit unit, PlannedSubset subset)
        {
            foreach (var lost in subset.TypesDroppedFrom(unit))
            {
                context.UnitTypeLossNotices.Add(new UnitTypeLossNotice
                {
                    StoredKind = unit is Team ? nameof(Team) : nameof(Portfolio),
                    UnitNumber = unit.Id,
                    LostType = lost,
                    RecordedAt = clock.Now.UtcDateTime,
                });
            }
        }

        private static List<string> TypesNoLevelLists(IEnumerable<Unit> units, IReadOnlyList<ConnectionMapping> mappings)
        {
            var byConnection = mappings.ToDictionary(mapping => mapping.ConnectionId);

            return [.. units.SelectMany(unit =>
            {
                var level = LevelId.Of(unit);
                var mapping = byConnection.GetValueOrDefault(unit.WorkTrackingSystemConnectionId)
                    ?? ConnectionMapping.From(unit.WorkTrackingSystemConnectionId, new Dictionary<LevelId, IReadOnlyList<string>>());
                return unit.WorkItemTypes
                    .Where(type => !mapping.Lists(level, type))
                    .Select(type => $"{level} {unit.Id} ({unit.Name}) reads {type}, which connection {unit.WorkTrackingSystemConnectionId} does not list on that level");
            })];
        }
    }
}
