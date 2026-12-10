using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    /// <summary>
    /// A unit reader that knows exactly the Teams a test holds, read again on every call so a Team created after the
    /// reader was built is still found. Where a test made two Teams with one id the later one stands for it, as a
    /// dictionary keyed by id would hold it.
    /// </summary>
    public static class UnitsOfTheTeams
    {
        public static IUnitReader Of(IEnumerable<Team> teams)
        {
            var reader = new Mock<IUnitReader>();
            reader.Setup(units => units.AllTeams()).Returns(() => [.. teams.GroupBy(team => team.Id).Select(sameId => sameId.Last())]);
            reader.Setup(units => units.FindTeam(It.IsAny<int>())).Returns((int id) => teams.LastOrDefault(team => team.Id == id));
            reader.Setup(units => units.NamesOf(It.IsAny<IReadOnlyCollection<int>>()))
                .Returns((IReadOnlyCollection<int> ids) => NamesOfTheTeams.Of(teams.Where(team => ids.Contains(team.Id))));
            return reader.Object;
        }
    }
}
