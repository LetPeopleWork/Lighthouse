using Microsoft.TeamFoundation.WorkItemTracking.WebApi.Models;
using Microsoft.VisualStudio.Services.WebApi;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps
{
    public static class WorkItemExtensions
    {
        private const string PredecessorLinkType = "System.LinkTypes.Dependency-Reverse";

        public static string ExtractStateFromWorkItem(this WorkItem workItem)
        {
            return ExtractFieldFromWorkItem(workItem, AzureDevOpsFieldNames.State);
        }

        public static string ExtractTitleFromWorkItem(this WorkItem workItem)
        {
            return ExtractFieldFromWorkItem(workItem, AzureDevOpsFieldNames.Title);
        }

        public static string ExtractTypeFromWorkItem(this WorkItem workItem)
        {
            return ExtractFieldFromWorkItem(workItem, AzureDevOpsFieldNames.WorkItemType);
        }

        public static string ExtractParentFromWorkItem(this WorkItem workItem)
        {
            if (workItem.Relations != null)
            {
                foreach (var relation in workItem.Relations)
                {
                    if (relation.Attributes.TryGetValue("name", out var attributeValue) && attributeValue.ToString() == "Parent")
                    {
                        var splittedUrl = relation.Url.Split("/");
                        var parentId = splittedUrl[splittedUrl.Length - 1];

                        return parentId ?? string.Empty;
                    }
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// The other work items this one is waiting on, as the ids Lighthouse stores references by.
        ///
        /// Azure DevOps writes every dependency twice, once at each end - the waiting item gets a Predecessor
        /// link and the item being waited on gets the mirror Successor link. Only the waiting end is read here,
        /// because taking both would record every dependency in the instance a second time.
        ///
        /// The link type decides that, not the word shown beside the link: that word is translated per language
        /// and a project administrator can rename it, so keying on it would lose dependencies without a sound.
        /// </summary>
        public static List<string> ExtractDependencyReferences(this WorkItem workItem)
            => workItem.ExtractDependencyReferences(PredecessorLinkType);

        /// <summary>
        /// The other work items this one is waiting on, read off its relations of exactly the end a Portfolio
        /// named. Each end of a directional relation type is a type of its own, so naming one end reads one
        /// direction and naming the other end reads the other - the same edge is never read twice.
        /// </summary>
        public static List<string> ExtractDependencyReferences(this WorkItem workItem, string waitingEnd)
        {
            var references = new List<string>();

            if (workItem.Relations == null)
            {
                return references;
            }

            foreach (var relation in workItem.Relations)
            {
                if (!string.Equals(relation.Rel, waitingEnd, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var referenceId = TheWorkItemPointedAt(relation.Url);
                if (referenceId != null)
                {
                    references.Add(referenceId);
                }
            }

            return references;
        }

        public static string ExtractStackRankFromWorkItem(this WorkItem workItem)
        {
            var workItemOrder = string.Empty;
            if (workItem.Fields.TryGetValue(AzureDevOpsFieldNames.StackRank, out var stackRank))
            {
                workItemOrder = stackRank?.ToString() ?? string.Empty;
            }
            else if (workItem.Fields.TryGetValue(AzureDevOpsFieldNames.BacklogPriority, out var backlogPriority))
            {
                workItemOrder = backlogPriority?.ToString() ?? string.Empty;
            }

            return workItemOrder;
        }

        public static string ExtractUrlFromWorkItem(this WorkItem workItem)
        {
            return ((ReferenceLink)workItem.Links.Links[AzureDevOpsFieldNames.UrlPropertyName])?.Href ?? string.Empty;
        }

        public static DateTime ExtractCreatedDateFromWorkItem(this WorkItem workItem)
        {
            return (DateTime?)workItem.Fields[AzureDevOpsFieldNames.CreatedDate] ?? DateTime.MinValue;
        }

        /// <summary>
        /// When Azure DevOps says this item last changed. Always returned in UTC: the field arrives without a
        /// dependable kind, and this value is both compared against a stored one and written to a column
        /// Postgres rejects a non-UTC instant for.
        /// </summary>
        public static DateTime? ExtractChangedDateFromWorkItem(this WorkItem workItem)
        {
            if (!workItem.Fields.TryGetValue(AzureDevOpsFieldNames.ChangedDate, out var changedDate) || changedDate is not DateTime changed)
            {
                return null;
            }

            return changed.Kind == DateTimeKind.Local
                ? changed.ToUniversalTime()
                : DateTime.SpecifyKind(changed, DateTimeKind.Utc);
        }

        /// <summary>
        /// The parent the tracker names in the System.Parent field, empty when the field is absent. Read only by
        /// the identity sweep, which cannot expand relations without downloading what it exists to skip.
        /// </summary>
        public static string ExtractParentFieldFromWorkItem(this WorkItem workItem)
            => workItem.Fields.TryGetValue(AzureDevOpsFieldNames.Parent, out var parent) && parent is not null
                ? Convert.ToString(parent, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty
                : string.Empty;

        public static List<string> ExtractTagsFromWorkItem(this WorkItem workItem)
        {
            if (workItem.Fields.TryGetValue(AzureDevOpsFieldNames.Tags, out var tagsField) && tagsField is string tags)
            {
                return tags.Split([';'], StringSplitOptions.RemoveEmptyEntries).Select(tag => tag.Trim()).ToList();
            }

            return new List<string>();
        }

        /// <summary>
        /// A link's url ends in the id of the item it points at. Anything that does not is passed over rather
        /// than raised: a link nobody can read must leave no trace, since recording the readable half of it
        /// would claim a wait on an item that does not exist, and failing outright would abandon the rest of
        /// the refresh over one bad link.
        /// </summary>
        private static string? TheWorkItemPointedAt(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return null;
            }

            var lastSegment = url.Split('/')[^1];

            return int.TryParse(lastSegment, out _) ? lastSegment : null;
        }

        private static string ExtractFieldFromWorkItem(WorkItem workItem, string fieldName)
        {
            return workItem.Fields[fieldName]?.ToString() ?? string.Empty;
        }
    }
}
