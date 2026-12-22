using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping
{
    /// <summary>
    /// The held levels a connection's tracker can fill, in place order. A connection's mapping is offered, written,
    /// copied, defaulted and kept only on these. The structure's Domain reaches no published contract, so the
    /// question is asked here, of each level's position.
    /// </summary>
    public sealed class LevelsInReach
    {
        private readonly IReadOnlyList<LevelView> held;
        private readonly LevelReach reach;

        private LevelsInReach(IReadOnlyList<LevelView> held, LevelReach reach)
        {
            this.held = held;
            this.reach = reach;
        }

        /// <summary>The leaf level is always one of them, since every tracker fills it.</summary>
        public IReadOnlyList<LevelId> Levels() => [.. Filled().Select(level => level.Level)];

        /// <summary>What a new connection of the tracker starts with on each level it fills.</summary>
        public IReadOnlyList<ProposedLevel> Proposal(WorkTrackingSystems tracker)
            => [.. Filled().Select(level => new ProposedLevel(level.Level, ProposedItemTypes.For(tracker, PlaceOf(level.Position))))];

        /// <summary>The word of the highest level the tracker fills, so a refusal can say where its reach ends.</summary>
        public string HighestLevel => Filled().Last().UnitSingular;

        // Before the upgrade has built the levels, the leaf level and the level right above it are the only places a
        // mapping knows, and they have no words yet, so their names stand in.
        public static LevelsInReach Of(OrganisationStructure? structure, WorkTrackingSystems tracker)
            => new([.. HeldOrBeforeTheUpgrade(structure).Levels.Select(OrganisationStructureQuery.ViewOf).OrderBy(level => level.Position)], LevelReach.For(tracker));

        /// <summary>The structure as stored, or the one the levels' names stand in for before the upgrade has built it.</summary>
        public static OrganisationStructure HeldOrBeforeTheUpgrade(OrganisationStructure? structure) => structure ?? BeforeTheUpgrade();

        /// <summary>Teams write back for the leaf level and Portfolios for the level right above it; no other level writes back.</summary>
        public WriteBackAppliesTo? WriteBackScopeOf(LevelId level)
        {
            var position = held.FirstOrDefault(each => each.Level == level)?.Position;
            if (position?.IsLeaf == true)
            {
                return WriteBackAppliesTo.Team;
            }

            return position?.IsRightAboveTheLeaf == true ? WriteBackAppliesTo.Portfolio : null;
        }

        public bool Holds(LevelId level) => held.Any(each => each.Level == level);

        public bool Fills(LevelId level) => Filled().Any(each => each.Level == level);

        /// <summary>The create defaults of a new connection, on only the levels its tracker fills.</summary>
        public ConnectionMapping CreateDefaultsOf(WorkTrackingSystemConnection connection)
            => ConnectionMapping.WithCreateDefaults(connection).OnlyOn(Levels());

        /// <summary>
        /// The mapping's levels that are held but the tracker cannot fill. A level no longer held is not among them,
        /// since its place is unknown until the level comes back.
        /// </summary>
        public IReadOnlyList<LevelId> OutOfReach(ConnectionMapping mapping)
        {
            ArgumentNullException.ThrowIfNull(mapping);
            return [.. mapping.MappedLevels.Where(level => Holds(level) && !Fills(level))];
        }

        private static ProposalPlace PlaceOf(LevelPosition position)
        {
            if (position.IsLeaf)
            {
                return ProposalPlace.Leaf;
            }

            return position.IsRightAboveTheLeaf ? ProposalPlace.RightAboveTheLeaf : ProposalPlace.Higher;
        }

        private IEnumerable<LevelView> Filled() => held.Where(level => reach.Fills(level.Position));

        private static OrganisationStructure BeforeTheUpgrade()
        {
            var leaf = new TermPair(LevelId.Team.ToString(), LevelId.Team.ToString());
            var above = new TermPair(LevelId.Portfolio.ToString(), LevelId.Portfolio.ToString());
            return OrganisationStructure.Seed(leaf, leaf, above, above);
        }
    }
}
