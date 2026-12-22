using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults
{
    public sealed class LevelDefaultsAdministrationService(
        IConnectionReader connections,
        IConnectionStore connectionStore,
        IOrganisationStructureStore structureStore,
        IUnitReader unitReader,
        IDomainEventDispatcher domainEventDispatcher,
        ITerminologyService terminologyService,
        ILogger<LevelDefaultsAdministrationService> logger) : ILevelDefaultsAdministration
    {
        private readonly FetchShapeWatch fetchShapeWatch = new(unitReader);

        public async Task<LevelDefaultsRead> Read(int connectionId, CancellationToken cancellationToken)
        {
            if (connections.Find(connectionId) is not { } connection)
            {
                return new LevelDefaultsRead.ConnectionNotFound(connectionId);
            }

            return new LevelDefaultsRead.Found(connection.Id, connection.WorkTrackingSystem, [.. (await LevelsHeld(cancellationToken)).Select(level => OnLevel(connection, level))]);
        }

        public async Task<LevelDefaultsWriteOutcome> Set(int connectionId, LevelId level, LevelDefaultsEdit edit, Guid? version, bool startUpdates, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(edit);
            if (connections.Find(connectionId) is not { } connection)
            {
                return new LevelDefaultsWriteOutcome.ConnectionNotFound();
            }

            if ((await LevelsHeld(cancellationToken)).FirstOrDefault(held => held.Level == level) is not { } held)
            {
                return new LevelDefaultsWriteOutcome.LevelNotFound();
            }

            if (connection.VersionOfDefaultsOn(level) != version)
            {
                return new LevelDefaultsWriteOutcome.ChangedMeanwhile();
            }

            var judgement = edit.JudgedOn(new LevelInEdit(connection, held, OwnerTerms.From(terminologyService.GetAll())));
            if (judgement is LevelDefaultsJudgement.Refused refused)
            {
                return new LevelDefaultsWriteOutcome.Refused(refused.Refusals);
            }

            return await Store(connection, held, ((LevelDefaultsJudgement.Kept)judgement).Values, startUpdates, cancellationToken);
        }

        private async Task<LevelDefaultsWriteOutcome> Store(WorkTrackingSystemConnection connection, LevelView level, Models.LevelDefaults values, bool startUpdates, CancellationToken cancellationToken)
        {
            var before = fetchShapeWatch.Before(connection);
            connection.SetDefaultsOn(level.Level, values);
            connectionStore.Update(connection);

            // A client may still save the connection with the defaults per kind it read; moving the connection's version
            // refuses one that sends the version it read before this save, instead of writing those back over it.
            connectionStore.ApplyConcurrencyTokenForEdit(connection, connection.ConcurrencyToken);
            await connectionStore.SaveChanges();

            var moved = fetchShapeWatch.MovedSince(before, connection);
            var updatesQueued = startUpdates ? await TellTheMovedUnitsToUpdate(connection, moved, cancellationToken) : 0;
            logger.LogInformation(
                "Connection {ConnectionName} changed the {LevelName:l} level's defaults; the fetch of {Moved} units moved; {Queued} updates queued.",
                connection.Name,
                level.UnitPlural,
                moved.TeamFetches.Count + moved.PortfolioFetches.Count,
                updatesQueued);
            return new LevelDefaultsWriteOutcome.Done([.. moved.TeamFetches, .. moved.PortfolioFetches], updatesQueued);
        }

        private async Task<int> TellTheMovedUnitsToUpdate(WorkTrackingSystemConnection connection, OwnersMoved moved, CancellationToken cancellationToken)
        {
            try
            {
                return await FetchShapeWatch.TellToUpdate(domainEventDispatcher, connection.Id, moved, cancellationToken);
            }
#pragma warning disable CA1031 // The defaults are already stored: failing the request would tell the admin they were not and invite a second save that changes nothing, and every unit whose fetch moved still downloads everything at its next scheduled update.
            catch (Exception exception)
#pragma warning restore CA1031
            {
                logger.LogError(exception, "The level defaults of connection {ConnectionId} were saved, but the units whose fetch moved could not be told to update now; they pick up the change at their next scheduled update", connection.Id);
                return 0;
            }
        }

        // Before the first start has built the levels there is no level to hold a default.
        private async Task<IReadOnlyList<LevelView>> LevelsHeld(CancellationToken cancellationToken)
            => [.. (await structureStore.Load(cancellationToken))?.Levels.Select(OrganisationStructureQuery.ViewOf) ?? []];

        private static LevelDefaultsOnLevel OnLevel(WorkTrackingSystemConnection connection, LevelView level)
            => new(
                level.Level,
                level.Position,
                SharedSettingCatalogue.OfferedOn(level.Position, connection.WorkTrackingSystem),
                SharedSettingCatalogue.KeptOn(level.Position, connection.WorkTrackingSystem, connection.DefaultsFor(level.Level)),
                connection.VersionOfDefaultsOn(level.Level));
    }
}
