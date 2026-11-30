using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>Reads and saves the freshness value each level holds; a unit takes the value of its level.</summary>
    public sealed class LevelFreshnessService(IOrganisationStructureStore store, IDomainEventDispatcher domainEvents)
        : ILevelFreshnessSettings, IDataFreshnessPolicy
    {
        private OrganisationStructure? loaded;

        public async Task<IReadOnlyDictionary<string, int>> All(CancellationToken cancellationToken)
        {
            var levels = await LevelsOf(cancellationToken);
            return levels.ToDictionary(level => level.Id.Key, level => FreshnessOf(level).MaxAgeMinutes);
        }

        public async Task<string?> Save(string level, int maxAgeMinutes, CancellationToken cancellationToken)
        {
            if (DataFreshness.Create(maxAgeMinutes) is not FreshnessCreation.Created created)
            {
                return DataFreshness.BelowOneMinute;
            }

            var structure = await store.Load(cancellationToken);
            if (structure is null || structure.SetFreshness(new LevelId(level), created.Freshness) is FreshnessOutcome.LevelNotFound)
            {
                return $"There is no level {level}. Save the value for one of the levels the organisation has, as GET api/latest/appsettings/DataFreshness lists them.";
            }

            await store.Save(structure, cancellationToken);
            loaded = structure;
            await domainEvents.PublishAsync(new LevelFreshnessChanged(level), cancellationToken);
            return null;
        }

        public async Task<int> For(UnitId unit, CancellationToken cancellationToken)
            => (await FreshnessOf(unit, cancellationToken)).MaxAgeMinutes;

        public async Task<bool> IsDue(UnitId unit, int ageMinutes, CancellationToken cancellationToken)
            => (await FreshnessOf(unit, cancellationToken)).IsDue(ageMinutes);

        public async Task<TimeSpan> UntilTheNextCheck(CancellationToken cancellationToken)
        {
            var levels = await LevelsOf(cancellationToken);
            var checkPeriod = levels.Count == 0
                ? DataFreshness.NewInstallDefault.CheckPeriod
                : levels.Min(level => FreshnessOf(level).CheckPeriod);
            return TimeSpan.FromMinutes(checkPeriod);
        }

        // A level the start-up step has not reached yet behaves as on a new install rather than never refreshing.
        private static DataFreshness FreshnessOf(Level level) => level.Freshness ?? DataFreshness.NewInstallDefault;

        private async Task<DataFreshness> FreshnessOf(UnitId unit, CancellationToken cancellationToken)
        {
            var levels = await LevelsOf(cancellationToken);
            var level = levels.FirstOrDefault(candidate => candidate.Id.Key == unit.Level);
            return level is null ? DataFreshness.NewInstallDefault : FreshnessOf(level);
        }

        private async Task<IReadOnlyList<Level>> LevelsOf(CancellationToken cancellationToken)
        {
            loaded ??= await store.Load(cancellationToken);
            return loaded?.Levels ?? [];
        }
    }
}
