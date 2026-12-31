using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    public abstract record StructureRead
    {
        private StructureRead()
        {
        }

        /// <summary>The structure the query reads, or the one before the levels were built when nothing can be asked.</summary>
        public static async Task<StructureRead> Of(IOrganisationStructureQuery? structureQuery, CancellationToken cancellationToken)
        {
            // A structure query that answers nothing is read as no structure built yet.
            var read = structureQuery is null ? null : (StructureRead?)await structureQuery.Structure(cancellationToken);
            return read ?? new NotMigrated();
        }

        /// <summary>Whether this level is the one on the place right above the leaf units.</summary>
        public abstract bool IsRightAboveTheLeaf(LevelId level);

        /// <summary>The level on the next place up from this one, or none when this is the top level.</summary>
        public abstract LevelId? LevelAbove(LevelId level);

        /// <summary>The level on the place right above the leaf units, or none while the leaf level is the only one.</summary>
        public abstract LevelId? LevelRightAboveTheLeafUnits { get; }

        /// <summary>The level that sits on this place, or none when the organisation holds no level there.</summary>
        public abstract LevelId? LevelAt(LevelPosition position);

        /// <summary>Where this level sits, or none when the organisation holds no such level.</summary>
        public abstract LevelPosition? PositionOf(LevelId level);

        /// <summary>These units level by level, the leaf units first; units of one level keep their order, and a unit whose level is not held comes last.</summary>
        public IReadOnlyList<TUnit> FromTheLeafUp<TUnit>(IEnumerable<TUnit> units, Func<TUnit, LevelId> levelOf)
            => [.. units.OrderBy(unit => PositionOf(levelOf(unit)) is null).ThenBy(unit => PositionOf(levelOf(unit)))];

        /// <summary>The one of these levels on the lowest place, whatever its id, or none when there are none.</summary>
        public LevelId? LowestOf(IEnumerable<LevelId> levels) => FromTheLeafUp(levels, level => level).Cast<LevelId?>().FirstOrDefault();

        /// <summary>How many units this level holds, counted when asked, or none when the structure does not count them: no such level, or the levels are not built yet.</summary>
        public abstract Task<int?> UnitCountOf(LevelId level, CancellationToken cancellationToken);

        /// <summary>The organisation's word for one unit of this level, such as Program; before the levels are built, Team or Portfolio.</summary>
        public abstract string UnitSingularOf(LevelId level);

        /// <summary>The organisation's word for several units of this level, such as Programs; before the levels are built, Teams or Portfolios.</summary>
        public abstract string UnitPluralOf(LevelId level);

        /// <remarks>Before the levels are built there are two levels at most, so the level above the leaf units sits right above them, and the Teams and the Portfolios are the units they count.</remarks>
        public sealed record NotMigrated(int TeamCount = 0, int PortfolioCount = 0, UnitsHeldOn? Count = null) : StructureRead
        {
            public override LevelId? LevelRightAboveTheLeafUnits => LevelId.Portfolio;

            public override bool IsRightAboveTheLeaf(LevelId level) => level == LevelId.Portfolio;

            public override LevelId? LevelAbove(LevelId level) => null;

            public override LevelPosition? PositionOf(LevelId level)
            {
                if (level == LevelId.Team)
                {
                    return LevelPosition.Leaf;
                }

                return level == LevelId.Portfolio ? LevelPosition.RightAboveTheLeaf : null;
            }

            public override async Task<int?> UnitCountOf(LevelId level, CancellationToken cancellationToken)
            {
                if (level != LevelId.Team && level != LevelId.Portfolio)
                {
                    return null;
                }

                if (Count is not null)
                {
                    return await Count(level, cancellationToken);
                }

                return level == LevelId.Team ? TeamCount : PortfolioCount;
            }

            public override LevelId? LevelAt(LevelPosition position)
            {
                if (position.IsLeaf)
                {
                    return LevelId.Team;
                }

                return position.IsRightAboveTheLeaf ? LevelId.Portfolio : null;
            }

            public override string UnitSingularOf(LevelId level) => level == LevelId.Team ? "Team" : "Portfolio";

            public override string UnitPluralOf(LevelId level) => level == LevelId.Team ? "Teams" : "Portfolios";
        }

        public sealed record Migrated(OrganisationStructureView Structure) : StructureRead
        {
            public override LevelId? LevelRightAboveTheLeafUnits => Structure.Levels.FirstOrDefault(level => level.Position.IsRightAboveTheLeaf)?.Level;

            public override LevelId? LevelAbove(LevelId level)
                => Structure.Levels.FirstOrDefault(held => held.Level == level) is { } placed
                    ? Structure.Levels.Where(other => other.Position.IsAbove(placed.Position)).MinBy(other => other.Position)?.Level
                    : null;

            public override LevelPosition? PositionOf(LevelId level) => Held(level)?.Position;

            public override LevelId? LevelAt(LevelPosition position) => Structure.Levels.FirstOrDefault(held => held.Position == position)?.Level;

            public override Task<int?> UnitCountOf(LevelId level, CancellationToken cancellationToken) => Task.FromResult(Held(level)?.UnitCount);

            private LevelView? Held(LevelId level) => Structure.Levels.FirstOrDefault(held => held.Level == level);

            public override string UnitSingularOf(LevelId level)
                => Structure.Levels.FirstOrDefault(held => held.Level == level)?.UnitSingular ?? new NotMigrated().UnitSingularOf(level);

            public override string UnitPluralOf(LevelId level)
                => Structure.Levels.FirstOrDefault(held => held.Level == level)?.UnitPlural ?? new NotMigrated().UnitPluralOf(level);

            public override bool IsRightAboveTheLeaf(LevelId level)
                => Structure.Levels.FirstOrDefault(held => held.Level == level) is { } placed && placed.Position.IsRightAboveTheLeaf;
        }
    }
}
