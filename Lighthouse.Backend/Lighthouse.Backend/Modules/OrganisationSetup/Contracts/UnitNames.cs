using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    /// <summary>
    /// The names of leaf units, read once for the ids a request shows, so work that holds only a unit id can still say
    /// whom it belongs to. An id this value does not hold is skipped, never named as empty.
    /// </summary>
    public sealed class UnitNames
    {
        public static readonly UnitNames None = new(new Dictionary<int, string>());

        private readonly IReadOnlyDictionary<int, string> namesById;

        public UnitNames(IReadOnlyDictionary<int, string> namesById)
        {
            this.namesById = new Dictionary<int, string>(namesById);
        }

        public static UnitNames Of(IEnumerable<Team> teams)
            => new(teams.DistinctBy(team => team.Id).ToDictionary(team => team.Id, team => team.Name));

        /// <summary>The name of this unit, or null when it is not held.</summary>
        public string? NameOf(int unitId) => namesById.GetValueOrDefault(unitId);

        /// <summary>The names of these units, each once and in alphabetical order, leaving out any unit that is not held.</summary>
        public List<string> NamesOf(IEnumerable<int> unitIds)
            => [.. unitIds
                .Select(NameOf)
                .OfType<string>()
                .Distinct()
                .Order()];
    }
}
