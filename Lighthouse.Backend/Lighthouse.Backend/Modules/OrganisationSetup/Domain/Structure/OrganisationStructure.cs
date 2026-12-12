using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure
{
    /// <summary>
    /// The levels of an organisation: always the one where the work is done (ordinal 1), and at most one level above
    /// it. Levels is the read side the query maps to its views; every change goes through Rename, SetFreshness,
    /// RemoveLevelAbove or AddLevelAbove.
    /// </summary>
    public sealed class OrganisationStructure
    {
        private const int TheMostLevelsOfAnOrganisation = 2;

        private Level leaf;

        private Level? levelAbove;

        internal OrganisationStructure(IReadOnlyList<Level> levels)
        {
            var ordered = levels.OrderBy(level => level.Ordinal).ToList();
            if (!IsALeafWithAtMostOneLevelAbove(ordered))
            {
                throw new ArgumentException(
                    $"An organisation holds the level {LevelId.Team}, where the work is done, and at most one level above it with another key, "
                    + $"but [{string.Join(", ", ordered.Select(level => level.Id))}] were given. "
                    + "Build a structure through OrganisationStructure.Seed, or load the stored one, which the start-up step writes with the level where the work is done.",
                    nameof(levels));
            }

            leaf = ordered[0];
            levelAbove = ordered.Count == TheMostLevelsOfAnOrganisation ? ordered[1] : null;
        }

        public IReadOnlyList<Level> Levels => levelAbove is null ? [leaf] : [leaf, levelAbove];

        public static OrganisationStructure Seed(TermPair teamUnit, TermPair workItem, TermPair portfolioUnit, TermPair feature)
            => new([
                new Level(LevelId.Team, 1, teamUnit, workItem),
                new Level(LevelId.Portfolio, 2, portfolioUnit, feature),
            ]);

        public bool Holds(LevelId level) => Held(level) is not null;

        public RenameOutcome Rename(LevelId level, TermPair unitName, TermPair itemName)
        {
            var held = Held(level);
            if (held is null)
            {
                return new RenameOutcome.LevelNotFound(level);
            }

            var missing = MissingNames(unitName, itemName);
            if (missing.Count > 0)
            {
                return new RenameOutcome.NameMissing(level, missing);
            }

            Replace(held.Named(unitName.Trimmed(), itemName.Trimmed()));
            return new RenameOutcome.Renamed(level);
        }

        public FreshnessOutcome SetFreshness(LevelId level, DataFreshness freshness)
        {
            var held = Held(level);
            if (held is null)
            {
                return new FreshnessOutcome.LevelNotFound(level);
            }

            Replace(held.KeptFresh(freshness));
            return new FreshnessOutcome.Set(level);
        }

        /// <param name="unitsOnIt">How many units the level above holds now; a level is removed only while it holds none.</param>
        public LevelRemovalOutcome RemoveLevelAbove(int unitsOnIt)
        {
            if (levelAbove is null)
            {
                return new LevelRemovalOutcome.NoLevelAbove();
            }

            if (unitsOnIt > 0)
            {
                return new LevelRemovalOutcome.StillHoldsUnits(unitsOnIt, levelAbove.UnitName);
            }

            var removed = levelAbove.Id;
            levelAbove = null;
            return new LevelRemovalOutcome.Removed(removed);
        }

        // Lighthouse holds two levels at most for now, so the level above can only be added while there is none.
        public LevelAddOutcome AddLevelAbove(TermPair unitName, TermPair itemName, DataFreshness freshness)
        {
            if (levelAbove is not null)
            {
                return new LevelAddOutcome.AlreadyThere();
            }

            levelAbove = new Level(LevelId.Portfolio, leaf.Ordinal + 1, unitName, itemName, freshness);
            return new LevelAddOutcome.Added(levelAbove.Id);
        }

        private Level? Held(LevelId level) => Levels.FirstOrDefault(held => held.Id == level);

        private void Replace(Level changed)
        {
            if (changed.Id == leaf.Id)
            {
                leaf = changed;
                return;
            }

            levelAbove = changed;
        }

        private static bool IsALeafWithAtMostOneLevelAbove(List<Level> ordered)
            => ordered.Count is > 0 and <= TheMostLevelsOfAnOrganisation
                && ordered[0].Id == LevelId.Team
                && ordered.Select(level => level.Id).Distinct().Count() == ordered.Count;

        private static List<string> MissingNames(TermPair unitName, TermPair itemName)
            => [.. new (string Field, string Word)[]
                {
                    ("UnitSingular", unitName.Singular),
                    ("UnitPlural", unitName.Plural),
                    ("ItemSingular", itemName.Singular),
                    ("ItemPlural", itemName.Plural),
                }
                .Where(name => string.IsNullOrWhiteSpace(name.Word))
                .Select(name => name.Field)];
    }
}
