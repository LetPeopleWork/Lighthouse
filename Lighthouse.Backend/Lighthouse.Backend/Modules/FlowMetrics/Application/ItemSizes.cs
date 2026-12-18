using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The size of an item as the metrics read it. Right above the Teams an item is as big as its Work Items; further up
    /// it is as big as the number of its children on the level one below, done or not, because the Work Items further
    /// down say how much work there is, not how many pieces the item was cut into.
    /// </summary>
    /// <remarks>Without a reader of the items' children, as in a composition that leaves the work items out, an item above the Teams has no size and is left out of the size metrics.</remarks>
    public sealed class ItemSizes(IFeatureWorkReader? featureWork = null, IOrganisationStructureQuery? structureQuery = null)
    {
        /// <summary>The size of each given item, keyed by the item itself.</summary>
        public async Task<IReadOnlyDictionary<Feature, int>> Of(IReadOnlyCollection<Feature> items)
        {
            var structure = await StructureRead.Of(structureQuery, CancellationToken.None);
            var upper = items.Where(item => item.IsAboveTheItemsOfLeafUnits(structure.IsRightAboveTheLeaf)).ToHashSet(ReferenceEqualityComparer.Instance);
            var childrenOf = upper.Count == 0 || featureWork is null
                ? new Dictionary<int, IReadOnlyList<Feature>>()
                : await featureWork.ChildrenOf([.. upper.Cast<Feature>().Select(item => item.Id).Distinct()]);

            var sizes = new Dictionary<Feature, int>(ReferenceEqualityComparer.Instance);
            foreach (var item in items)
            {
                sizes[item] = upper.Contains(item)
                    ? childrenOf.GetValueOrDefault(item.Id)?.Select(child => child.Id).Distinct().Count() ?? 0
                    : item.Size;
            }

            return sizes;
        }

        /// <summary>
        /// The same answer for the metrics that are computed inside the synchronous metrics cache and served by synchronous
        /// routes. The read runs on the request's own thread, one query after the other, so nothing else uses the database
        /// context while it waits.
        /// </summary>
        public IReadOnlyDictionary<Feature, int> OfNow(IReadOnlyCollection<Feature> items) => Of(items).GetAwaiter().GetResult();
    }
}
