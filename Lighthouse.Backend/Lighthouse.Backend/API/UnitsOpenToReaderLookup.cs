using System.Security.Claims;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.API
{
    /// <summary>
    /// Asks which units an answer may name to its reader: once for all upper units and once for all Teams, however many
    /// items are listed. That everyone may read everything while access rules are off is the rights service's answer.
    /// </summary>
    public class UnitsOpenToReaderLookup(IRbacAdministrationService rbacAdministrationService, IUnitReader unitReader)
    {
        public async Task<UnitsOpenToReader> For(ClaimsPrincipal user, IEnumerable<int> upperUnitIds, IEnumerable<int> teamIds, CancellationToken cancellationToken)
        {
            var readableUpperUnitIds = await rbacAdministrationService.GetReadableUpperUnitIdsAsync(user, [.. upperUnitIds.Distinct()], cancellationToken);
            var readableTeamIds = await rbacAdministrationService.GetReadableTeamIdsAsync(user, [.. teamIds.Distinct()], cancellationToken);

            return new UnitsOpenToReader(readableUpperUnitIds.ToHashSet(), unitReader.NamesOf(readableTeamIds));
        }

        /// <summary>Of the upper units these items sit in and the Teams that work on them, the ones the reader may read.</summary>
        public Task<UnitsOpenToReader> AmongTheUnitsOf(ClaimsPrincipal user, IReadOnlyCollection<Feature> items, CancellationToken cancellationToken)
            => For(user, items.SelectMany(item => item.UpperUnits).Select(upperUnit => upperUnit.Id), Feature.LeafUnitIdsOf(items), cancellationToken);

        /// <summary>
        /// Of these stored Team names, the ones the reader may see. A name was stored without its Team, so it is shown to
        /// a reader of a Team that carries it today; the name of a Team that is gone only to a reader of every Team.
        /// </summary>
        public async Task<IReadOnlySet<string>> AmongStoredTeamNames(ClaimsPrincipal user, IReadOnlyCollection<string> storedNames, CancellationToken cancellationToken)
        {
            if (storedNames.Count == 0)
            {
                return new HashSet<string>();
            }

            var teams = unitReader.AllUnitNamesAndCutoffs().Where(unit => unit.Unit.IsTeam).ToList();
            var readableTeamIds = (await rbacAdministrationService.GetReadableTeamIdsAsync(user, [.. teams.Select(team => team.Unit.Number)], cancellationToken)).ToHashSet();
            var readableTeams = teams.Where(team => readableTeamIds.Contains(team.Unit.Number)).ToList();

            // With no Team left, nobody can be told apart as a reader of every Team, so the names stay unsaid.
            var mayReadEveryTeam = teams.Count > 0 && readableTeams.Count == teams.Count;

            return mayReadEveryTeam ? storedNames.ToHashSet() : readableTeams.Select(team => team.Name).ToHashSet();
        }
    }
}
