using System.Security.Claims;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Services.Implementation
{
    /// <summary>
    /// Which Features each Team of a list is working on today, by reference id. A Team the reader may not read is
    /// left out rather than refused, because the list itself is readable.
    /// </summary>
    public class FeatureListActiveWork(
        ITeamMetricsService teamMetricsService,
        IRbacAdministrationService rbacAdministrationService,
        ILighthouseClock clock,
        IUnitReader unitReader)
    {
        public async Task<List<LeafUnitAtWork>> Of(
            ClaimsPrincipal user, IReadOnlyCollection<Feature> features, CancellationToken cancellationToken)
        {
            var teamsById = unitReader.AllTeams().ToDictionary(team => team.Id);
            var involved = Feature.LeafUnitIdsOf(features)
                .Select(teamId => teamsById.GetValueOrDefault(teamId))
                .OfType<Team>()
                .ToList();

            var readable = await rbacAdministrationService
                .GetReadableTeamIdsAsync(user, involved.Select(team => team.Id).ToList(), cancellationToken)
                .ConfigureAwait(false);

            var readableTeamIds = readable.ToHashSet();
            var shown = features.Select(feature => feature.ReferenceId).Where(reference => reference.Length > 0).ToHashSet(StringComparer.Ordinal);

            return [.. involved
                .Where(team => readableTeamIds.Contains(team.Id))
                .Select(team => new LeafUnitAtWork(team.Id, WorkedOnToday(team, shown)))];
        }

        private List<string> WorkedOnToday(Team team, HashSet<string> shown)
            => [.. teamMetricsService.GetInProgressFeatureReferences(team, clock.TodayAsUtcMidnight)
                .OfType<string>()
                .Where(shown.Contains)];
    }
}
