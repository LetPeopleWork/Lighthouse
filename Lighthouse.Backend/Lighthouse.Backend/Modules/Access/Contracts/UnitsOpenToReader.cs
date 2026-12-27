using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.Access.Contracts
{
    /// <summary>
    /// The Teams and upper units an answer may name to the person who reads it. It holds the names of the readable Teams
    /// only, so an answer built from it cannot name another Team, not even by mistake.
    /// </summary>
    public sealed class UnitsOpenToReader(IReadOnlySet<int> upperUnitIds, UnitNames namesOfReadableTeams)
    {
        public IReadOnlySet<int> UpperUnitIds { get; } = upperUnitIds;

        public bool HoldsUpperUnit(int upperUnitId) => UpperUnitIds.Contains(upperUnitId);

        /// <summary>The name of the leaf unit, or null when the reader may not read it or it is no longer stored.</summary>
        public string? NameOfLeafUnit(int leafUnitId)
            => namesOfReadableTeams.NameOf(leafUnitId);

        /// <summary>The names of those of these Teams the reader may read, each once and in alphabetical order.</summary>
        public List<string> NamesOfTeams(IEnumerable<int> teamIds) => namesOfReadableTeams.NamesOf(teamIds);

        /// <summary>How many of these Teams are left out of the names, each once.</summary>
        public int CountOfUnnamedTeams(IEnumerable<int> teamIds) => teamIds.Distinct().Count(teamId => NameOfLeafUnit(teamId) is null);
    }
}
