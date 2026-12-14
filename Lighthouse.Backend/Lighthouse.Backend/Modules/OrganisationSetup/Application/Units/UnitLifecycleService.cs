using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.UpdateQueue;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Units
{
    /// <summary>
    /// Creates and deletes the units of every level and is the only place that announces it. Each announcement goes
    /// out once the change is saved, so a reaction that reads the store sees what was stored.
    /// </summary>
    /// <remarks>
    /// The structure store is optional only because some compositions build the units without the levels; there a
    /// Portfolio is saved as before the levels existed.
    /// </remarks>
    public sealed class UnitLifecycleService(
        IUnitReader unitReader,
        IUnitStore unitStore,
        IFeatureWorkReader featureWork,
        IUpdateQueueService updateQueueService,
        IDomainEventDispatcher domainEventDispatcher,
        IUnitItemTypes unitItemTypes,
        IOrganisationStructureStore? structureStore = null) : IUnitLifecycle
    {
        // The first attempt and two more: a create loses its compare-and-set to any unrelated rename or create, and
        // the person creating the upper unit decided nothing about the structure, so it is tried again a few times.
        private const int AttemptsAtAnUpperUnitCreate = 3;

        public async Task<UnitSaveOutcome> CreateTeam(Team team, CancellationToken cancellationToken)
        {
            if (await unitItemTypes.NarrowToItsLevel(team, cancellationToken) is { } refused)
            {
                await KeepTheListTheRefusalWasJudgedAgainst();
                return refused;
            }

            unitStore.Add(team);
            await unitStore.SaveChanges();

            return await Announced(UnitId.ForTeam(team.Id), cancellationToken);
        }

        public Task<UnitSaveOutcome> CreatePortfolio(Portfolio portfolio, CancellationToken cancellationToken)
            => CreateOn(LevelId.Portfolio, portfolio, new UnitSaveOutcome.LevelRemoved(), cancellationToken);

        public Task<UnitSaveOutcome> CreateUpperUnit(LevelId level, Unit unit, CancellationToken cancellationToken)
        {
            if (!level.IsUpper || unit is not Portfolio upperUnit)
            {
                return Task.FromResult<UnitSaveOutcome>(new UnitSaveOutcome.LevelNotFound(level));
            }

            upperUnit.PlaceOnUpperLevel(level);
            return CreateOn(level, upperUnit, new UnitSaveOutcome.LevelNotFound(level), cancellationToken);
        }

        // A caller that names the level asks for a unit on that level, so a missing one is not found; the old Portfolio
        // create names no level, so for it a missing level can only have been removed.
        private async Task<UnitSaveOutcome> CreateOn(LevelId level, Portfolio upperUnit, UnitSaveOutcome whenTheLevelIsMissing, CancellationToken cancellationToken)
        {
            if (await TheLevelIsMissing(level, cancellationToken))
            {
                return whenTheLevelIsMissing;
            }

            if (await unitItemTypes.NarrowToItsLevel(upperUnit, cancellationToken) is { } refused)
            {
                await KeepTheListTheRefusalWasJudgedAgainst();
                return refused;
            }

            unitStore.Add(upperUnit);
            var outcome = await SavedOnItsLevel(level, upperUnit, whenTheLevelIsMissing, cancellationToken);

            return outcome is UnitSaveOutcome.UnitSaved saved ? await Announced(saved.Unit, cancellationToken) : outcome;
        }

        public Task<DeletionOutcome> Delete(UnitId unit, CancellationToken cancellationToken)
        {
            if (unit.IsTeam)
            {
                return DeleteTeam(unit, cancellationToken);
            }

            if (unit.IsUpper)
            {
                return DeletePortfolio(unit, cancellationToken);
            }

            return Task.FromResult<DeletionOutcome>(new DeletionOutcome.UnitNotFound(unit));
        }

        private async Task<bool> TheLevelIsMissing(LevelId level, CancellationToken cancellationToken)
            => structureStore is not null
                && await structureStore.Load(cancellationToken) is { } structure
                && !structure.Holds(level);

        // The unit is committed together with the structure's compare-and-set, so its level cannot be removed between
        // the check that it is there and the insert.
        private async Task<UnitSaveOutcome> SavedOnItsLevel(LevelId level, Portfolio upperUnit, UnitSaveOutcome whenTheLevelIsMissing, CancellationToken cancellationToken)
        {
            if (structureStore is null)
            {
                return await SavedWithoutTheLevels(level, upperUnit);
            }

            for (var attempt = 0; attempt < AttemptsAtAnUpperUnitCreate; attempt++)
            {
                var read = await structureStore.LoadForChange(cancellationToken);
                if (read is null)
                {
                    return await SavedWithoutTheLevels(level, upperUnit);
                }

                if (!read.Structure.Holds(level))
                {
                    return whenTheLevelIsMissing;
                }

                if (await structureStore.SaveIfUnchanged(read, cancellationToken))
                {
                    return new UnitSaveOutcome.UnitSaved(UnitId.Of(upperUnit));
                }
            }

            return new UnitSaveOutcome.ChangedMeanwhile();
        }

        // Before the upgrade has built the levels there is no structure to check against, and only the level above the
        // leaf units exists.
        private async Task<UnitSaveOutcome> SavedWithoutTheLevels(LevelId level, Portfolio upperUnit)
        {
            if (level != LevelId.Portfolio)
            {
                return new UnitSaveOutcome.LevelNotFound(level);
            }

            await unitStore.SaveChanges();
            return new UnitSaveOutcome.UnitSaved(UnitId.Of(upperUnit));
        }

        // Nothing of the refused unit is staged, so this saves only the connection's list that a first need created
        // with today's defaults; the next unit on that connection is judged against the same list.
        private Task KeepTheListTheRefusalWasJudgedAgainst() => unitStore.SaveChanges();

        private async Task<UnitSaveOutcome> Announced(UnitId unit, CancellationToken cancellationToken)
        {
            await domainEventDispatcher.PublishAsync(new UnitCreated(unit), cancellationToken);

            return new UnitSaveOutcome.UnitSaved(unit);
        }

        private Task<DeletionOutcome> DeleteTeam(UnitId team, CancellationToken cancellationToken)
        {
            var workedPortfolioIds = featureWork.GetPortfolioIdsForTeam(team.Number);

            var owningPortfolioIds = unitReader.AllPortfolios()
                .Where(p => p.OwningTeamId == team.Number)
                .Select(p => p.Id);

            IReadOnlyList<UnitId> portfoliosThatReferencedIt = [.. workedPortfolioIds.Union(owningPortfolioIds).Select(UnitId.ForPortfolio)];

            return DeleteQueued(UpdateType.TeamDelete, new UnitDeleted(team, portfoliosThatReferencedIt), RemoveAndSave, cancellationToken);
        }

        private Task<DeletionOutcome> DeletePortfolio(UnitId portfolio, CancellationToken cancellationToken)
        {
            if (!unitReader.Exists(portfolio))
            {
                return Task.FromResult<DeletionOutcome>(new DeletionOutcome.UnitNotFound(portfolio));
            }

            return DeleteQueued(UpdateType.PortfolioDelete, new UnitDeleted(portfolio, []), RemoveAndSave, cancellationToken);
        }

        private async Task<DeletionOutcome> DeleteQueued(
            UpdateType updateType,
            UnitDeleted deletion,
            Func<IServiceProvider, UnitId, Task> removeAndSave,
            CancellationToken cancellationToken)
        {
            await updateQueueService.EnqueueAndAwaitAsync(
                updateType,
                deletion.Unit.Number,
                async serviceProvider =>
                {
                    await removeAndSave(serviceProvider, deletion.Unit);

                    var dispatcher = serviceProvider.GetRequiredService<IDomainEventDispatcher>();
                    await dispatcher.PublishAsync(deletion, cancellationToken);
                },
                cancellationToken);

            return new DeletionOutcome.Deleted(deletion.Unit, deletion.UnitsThatReferencedIt);
        }

        private static async Task RemoveAndSave(IServiceProvider serviceProvider, UnitId unit)
        {
            var units = serviceProvider.GetRequiredService<IUnitStore>();
            units.Remove(unit);
            await units.SaveChanges();
        }
    }
}
