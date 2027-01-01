using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>Which level an admin may add or remove, and what is answered when they may not.</summary>
    public sealed class LevelChanges(IOrganisationStructureQuery structureQuery, ILevelAdministration levelAdministration)
    {
        /// <returns>The levels of the organisation, or nothing while they are not built.</returns>
        public async Task<IReadOnlyList<LevelView>?> Held(CancellationToken cancellationToken)
            => await structureQuery.Structure(cancellationToken) is StructureRead.Migrated migrated ? migrated.Structure.Levels : null;

        public async Task<LevelWriteOutcome> Remove(LevelId level, CancellationToken cancellationToken)
        {
            var levels = await Held(cancellationToken);
            if (levels is null)
            {
                return new LevelWriteOutcome.NotBuilt();
            }

            var leaf = levels.Single(held => held.Position.IsLeaf);
            if (level == leaf.Level)
            {
                return new LevelWriteOutcome.LeafLevelStays();
            }

            if (!levels.Any(held => held != leaf && held.Level == level))
            {
                return new LevelWriteOutcome.NothingToRemoveAbove(leaf.UnitPlural);
            }

            // A removal takes the top level away, so a level with another level above it is not removed by its id.
            if (levels.MaxBy(held => held.Position)!.Level != level)
            {
                return new LevelWriteOutcome.NotTheTopLevel();
            }

            var outcome = await levelAdministration.RemoveLevelAbove();
            return outcome is LevelWriteOutcome.NotFound ? new LevelWriteOutcome.NothingToRemoveAbove(leaf.UnitPlural) : outcome;
        }

        /// <param name="names">
        /// The names of a level to add on top. Without them the removed level above the leaf level is added back, which
        /// a separately released client relies on and which stays free.
        /// </param>
        public async Task<LevelWriteOutcome> Add(LevelNames? names, CancellationToken cancellationToken)
        {
            var before = await Held(cancellationToken);
            if (before is null)
            {
                return new LevelWriteOutcome.NotBuilt();
            }

            var leaf = before.Single(held => held.Position.IsLeaf);
            var outcome = names is null
                ? await levelAdministration.AddLevelAbove()
                : await levelAdministration.AddLevelOnTop(names);
            return outcome switch
            {
                LevelWriteOutcome.Done => new LevelWriteOutcome.Added(await TheLevelNotIn(before, cancellationToken)),
                LevelWriteOutcome.NotFound => new LevelWriteOutcome.NothingToAddAbove(leaf.UnitPlural),
                LevelWriteOutcome.AlreadyThere => new LevelWriteOutcome.LevelAboveExists(leaf.UnitPlural),
                _ => outcome,
            };
        }

        private async Task<LevelView> TheLevelNotIn(IReadOnlyList<LevelView> before, CancellationToken cancellationToken)
            => (await Held(cancellationToken))?.FirstOrDefault(held => before.All(earlier => earlier.Level != held.Level))
                ?? throw new InvalidOperationException("Adding a level answered Done, but the levels read holds no level that was not there before.");
    }
}
