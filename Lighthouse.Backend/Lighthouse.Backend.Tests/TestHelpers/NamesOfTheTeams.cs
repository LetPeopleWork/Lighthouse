using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>The names of the Teams a test holds, as the production code reads them by id. Where two Teams share an id the first stands for it.</summary>
    public static class NamesOfTheTeams
    {
        public static UnitNames Of(IEnumerable<Team> teams)
            => new(teams.DistinctBy(team => team.Id).ToDictionary(team => team.Id, team => team.Name));
    }
}
