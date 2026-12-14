using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure
{
    /// <summary>
    /// The levels of an organisation: always the leaf level, where the work is done, on the first place, and any
    /// number of levels above it, each with an id of its own that never follows its place. Levels is the read side the
    /// query maps to its views; every change goes through Rename, SetFreshness, RemoveLevelAbove or AddLevelAbove.
    /// </summary>
    public sealed class OrganisationStructure
    {
        private readonly List<Level> levels;

        internal OrganisationStructure(IReadOnlyList<Level> levels)
        {
            var ordered = levels.OrderBy(level => level.Ordinal).ToList();
            if (!IsALeafFirstWithKeysOfTheirOwn(ordered))
            {
                throw new ArgumentException(
                    $"An organisation holds the level {LevelId.Team}, where the work is done, first, and any levels above it, each with a key of its own, "
                    + $"but [{string.Join(", ", ordered.Select(level => level.Id))}] were given. "
                    + "Build a structure through OrganisationStructure.Seed, or load the stored one, which the start-up step writes with the level where the work is done.",
                    nameof(levels));
            }

            this.levels = ordered;
        }

        public IReadOnlyList<Level> Levels => levels.AsReadOnly();

        /// <summary>The level on the second place, whose items hold the work of each leaf unit; none while only the leaf level is held.</summary>
        public LevelId? RightAboveTheLeaf => HasALevelAbove ? levels[1].Id : null;

        /// <summary>The level on the highest place, the only one a removal takes away.</summary>
        public LevelId Top => TopLevel.Id;

        private Level Leaf => levels[0];

        private Level TopLevel => levels[^1];

        private bool HasALevelAbove => levels.Count > 1;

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

        /// <param name="unitsOnIt">How many units the top level holds now; a level is removed only while it holds none.</param>
        public LevelRemovalOutcome RemoveLevelAbove(int unitsOnIt)
        {
            if (!HasALevelAbove)
            {
                return new LevelRemovalOutcome.NoLevelAbove();
            }

            var top = TopLevel;
            if (unitsOnIt > 0)
            {
                return new LevelRemovalOutcome.StillHoldsUnits(unitsOnIt, top.UnitName);
            }

            levels.Remove(top);
            return new LevelRemovalOutcome.Removed(top.Id);
        }

        // The add-back brings the level above the leaf back while only the leaf is held, so it never inserts.
        public LevelAddOutcome AddLevelAbove(TermPair unitName, TermPair itemName, DataFreshness freshness)
        {
            if (HasALevelAbove)
            {
                return new LevelAddOutcome.AlreadyThere();
            }

            var added = new Level(NextId(), Leaf.Ordinal + 1, unitName, itemName, freshness);
            levels.Add(added);
            return new LevelAddOutcome.Added(added.Id);
        }

        /// <summary>
        /// Puts a level named as given directly above the level below; every level above that moves up one place. The
        /// new level takes the highest id held plus one, so a held id is never given again.
        /// </summary>
        public LevelAddOutcome AddLevelAbove(LevelId below, TermPair unitName, TermPair itemName, LevelAllowance allowance, DataFreshness freshness)
        {
            ArgumentNullException.ThrowIfNull(allowance);
            var under = Held(below);
            if (under is null)
            {
                return new LevelAddOutcome.NotFound(below);
            }

            var missing = MissingNames(unitName, itemName);
            if (missing.Count > 0)
            {
                return new LevelAddOutcome.NameMissing(missing);
            }

            if (!allowance.Admits(levels.Count + 1))
            {
                return new LevelAddOutcome.NeedsPremium();
            }

            var added = new Level(NextId(), under.Ordinal + 1, unitName.Trimmed(), itemName.Trimmed(), freshness);
            MoveUpEveryLevelAbove(under);
            levels.Insert(levels.IndexOf(under) + 1, added);
            return new LevelAddOutcome.Added(added.Id);
        }

        private Level? Held(LevelId level) => levels.Find(held => held.Id == level);

        private void Replace(Level changed) => levels[levels.FindIndex(held => held.Id == changed.Id)] = changed;

        private void MoveUpEveryLevelAbove(Level under)
        {
            for (var index = 0; index < levels.Count; index++)
            {
                levels[index] = levels[index].Ordinal > under.Ordinal ? levels[index].MovedUpOnePlace() : levels[index];
            }
        }

        private LevelId NextId() => LevelId.FromNumber(levels.Max(level => level.Id.ToNumber()) + 1);

        private static bool IsALeafFirstWithKeysOfTheirOwn(List<Level> ordered)
            => ordered.Count > 0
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
