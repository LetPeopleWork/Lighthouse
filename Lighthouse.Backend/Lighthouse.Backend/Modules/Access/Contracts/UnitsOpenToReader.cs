using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.Access.Contracts
{
    /// <summary>
    /// The leaf and upper units an answer may name to the person who reads it. It holds the names of the readable leaf units
    /// only, so an answer built from it cannot name another leaf unit, not even by mistake.
    /// </summary>
    public sealed class UnitsOpenToReader(IReadOnlySet<int> upperUnitIds, UnitNames namesOfReadableLeafUnits)
    {
        public IReadOnlySet<int> UpperUnitIds { get; } = upperUnitIds;

        public bool HoldsUpperUnit(int upperUnitId) => UpperUnitIds.Contains(upperUnitId);

        /// <summary>Whether the reader may open the Feature at all.</summary>
        public bool MayOpen(Feature feature) => FeatureReadability.IsReadableBy(feature, UpperUnitIds);

        /// <summary>The name of the leaf unit, or null when the reader may not read it or it is no longer stored.</summary>
        public string? NameOfLeafUnit(int leafUnitId)
            => namesOfReadableLeafUnits.NameOf(leafUnitId);

        /// <summary>The names of those of these leaf units the reader may read, each once and in alphabetical order.</summary>
        public List<string> NamesOf(IEnumerable<int> leafUnitIds) => namesOfReadableLeafUnits.NamesOf(leafUnitIds);

        /// <summary>How many of these leaf units are left out of the names, each once.</summary>
        public int CountOfUnnamed(IEnumerable<int> leafUnitIds) => leafUnitIds.Distinct().Count(leafUnitId => NameOfLeafUnit(leafUnitId) is null);
    }
}
