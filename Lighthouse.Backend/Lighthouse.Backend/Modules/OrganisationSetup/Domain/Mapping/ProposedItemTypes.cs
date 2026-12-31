using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping
{
    /// <summary>
    /// The item types a new connection of a tracker starts with, level by level: the types its work is known by on the
    /// level where it is done, and the grouping type of the level right above. A level higher up starts empty.
    /// </summary>
    public static class ProposedItemTypes
    {
        public static IReadOnlyList<string> For(WorkTrackingSystems tracker, ProposalPlace place)
        {
            return tracker switch
            {
                WorkTrackingSystems.ServiceNow => place == ProposalPlace.Leaf ? ["Incident"] : [],
                WorkTrackingSystems.Jira => Pick(place, ["Story", "Bug"], ["Epic"]),
                WorkTrackingSystems.AzureDevOps => Pick(place, ["User Story", "Bug"], ["Feature"]),
                WorkTrackingSystems.Linear or WorkTrackingSystems.Csv or WorkTrackingSystems.KanbanAsCode => [],
                _ => throw new ArgumentOutOfRangeException(
                    nameof(tracker),
                    tracker,
                    $"No item types are proposed for the tracker {tracker}, so a new connection of it would start with the wrong ones. Add it to ProposedItemTypes.For with its leaf types and the type of the level above."),
            };
        }

        private static string[] Pick(ProposalPlace place, string[] leaf, string[] rightAboveTheLeaf)
        {
            if (place == ProposalPlace.Leaf)
            {
                return leaf;
            }

            return place == ProposalPlace.RightAboveTheLeaf ? rightAboveTheLeaf : [];
        }
    }
}
