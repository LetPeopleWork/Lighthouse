using Lighthouse.Backend.Modules.FlowMetrics.Application;
using System.Security.Claims;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Services.Implementation
{
    /// <summary>
    /// Which listed items each Team is working on today, by reference id. The Team decides on every level: an item right
    /// above the Teams is worked on when a Team of the list has it in progress, an item above them when a Team has an item
    /// right above the Teams anywhere below it in progress. A Team the reader may not read is left out rather than refused,
    /// because the list itself is readable; the items it is at work under are only marked, so they still show as active.
    /// </summary>
    /// <remarks>
    /// Without a reader of the items below, every listed item is checked as one right above the Teams, which is all a list
    /// built by hand for that one level needs.
    /// </remarks>
    public class FeatureListActiveWork(
        IWorkOnFeatures workOnFeatures,
        IRbacAdministrationService rbacAdministrationService,
        ILighthouseClock clock,
        IUnitReader unitReader,
        IUpperItemOutlookReader? itemsBelow = null)
    {
        /// <summary>The readable Teams with the listed items they are at work under, and the items a hidden Team is at work under.</summary>
        public sealed record ActiveWorkRead(IReadOnlyList<LeafUnitAtWork> Teams, IReadOnlyList<string> ActiveThroughUnreadableTeams);

        public async Task<ActiveWorkRead> Of(
            ClaimsPrincipal user, IReadOnlyCollection<Feature> features, CancellationToken cancellationToken)
        {
            var watched = await WatchedReferences.Of(features, itemsBelow);
            var teamsById = unitReader.AllTeams().ToDictionary(team => team.Id);
            var involved = watched.TeamIds()
                .Select(teamId => teamsById.GetValueOrDefault(teamId))
                .OfType<Team>()
                .ToList();

            var readable = await rbacAdministrationService
                .GetReadableTeamIdsAsync(user, involved.Select(team => team.Id).ToList(), cancellationToken)
                .ConfigureAwait(false);

            var readableTeamIds = readable.ToHashSet();
            var atWork = involved.Select(team => new LeafUnitAtWork(team.Id, watched.ListedUnder(team.Id, InProgressToday(team)))).ToList();

            return new ActiveWorkRead(
                [.. atWork.Where(work => readableTeamIds.Contains(work.LeafUnitId))],
                [.. atWork.Where(work => !readableTeamIds.Contains(work.LeafUnitId)).SelectMany(work => work.FeatureReferenceIds).Distinct(StringComparer.Ordinal)]);
        }

        private HashSet<string> InProgressToday(Team team)
            => workOnFeatures.InProgressReferences(team, clock.TodayAsUtcMidnight)
                .OfType<string>()
                .ToHashSet(StringComparer.Ordinal);

        /// <summary>A listed item, a Team whose progress counts for it, and the reference id that Team must have in progress.</summary>
        private sealed record Watch(string Listed, int TeamId, string InProgress);

        /// <summary>What each Team of the list, and each Team found below an item above them, must have in progress for which listed item.</summary>
        private sealed class WatchedReferences(IReadOnlyCollection<int> teamsOfTheList, IReadOnlyList<Watch> watches)
        {
            public static async Task<WatchedReferences> Of(IReadOnlyCollection<Feature> listed, IUpperItemOutlookReader? itemsBelow)
            {
                var below = itemsBelow is null ? new Dictionary<int, IReadOnlyList<Feature>>() : await itemsBelow.ItemsRightAboveTheTeamsBelowEach([.. listed]);
                var teamsOfTheList = Feature.LeafUnitIdsOf(listed);

                return new WatchedReferences(teamsOfTheList, [.. listed
                    .Where(item => item.ReferenceId.Length > 0)
                    .SelectMany(item => below.TryGetValue(item.Id, out var rightAboveTheTeams) ? WatchesBelow(item, rightAboveTheTeams) : WatchesOn(item, teamsOfTheList))]);
            }

            public IEnumerable<int> TeamIds() => teamsOfTheList.Concat(watches.Select(watch => watch.TeamId)).Distinct();

            public List<string> ListedUnder(int teamId, HashSet<string> inProgress)
                => [.. watches
                    .Where(watch => watch.TeamId == teamId && inProgress.Contains(watch.InProgress))
                    .Select(watch => watch.Listed)
                    .Distinct(StringComparer.Ordinal)];

            private static IEnumerable<Watch> WatchesOn(Feature item, IReadOnlyCollection<int> teamsOfTheList)
                => teamsOfTheList.Select(teamId => new Watch(item.ReferenceId, teamId, item.ReferenceId));

            private static IEnumerable<Watch> WatchesBelow(Feature item, IReadOnlyList<Feature> rightAboveTheTeams)
                => rightAboveTheTeams
                    .Where(below => below.ReferenceId.Length > 0)
                    .SelectMany(below => Feature.LeafUnitIdsOf([below]).Select(teamId => new Watch(item.ReferenceId, teamId, below.ReferenceId)));
        }
    }
}
