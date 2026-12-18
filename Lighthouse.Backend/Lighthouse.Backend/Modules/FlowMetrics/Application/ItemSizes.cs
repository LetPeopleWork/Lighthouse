using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The size of an item as the metrics read it, one rule on every level: the number of its children one level below.
    /// The item's place only decides where those children are read from. Right above the Teams they are the Work Items,
    /// counted in the item's work (Feature.Size, which also leaves an item sized by the default at 0); higher up they are
    /// the items that name it as their parent.
    /// </summary>
    /// <remarks>Without a reader of parent links, as in a composition that leaves the work items out, the children of an item above the Teams cannot be read, so it has no size and is left out of the size metrics.</remarks>
    public sealed class ItemSizes(IFeatureWorkReader? featureWork = null, IOrganisationStructureQuery? structureQuery = null)
    {
        /// <summary>The size of each given item, keyed by the item itself.</summary>
        public async Task<IReadOnlyDictionary<Feature, int>> Of(IReadOnlyCollection<Feature> items)
        {
            var structure = await StructureRead.Of(structureQuery, CancellationToken.None);
            var childrenByParentLink = items.Where(item => item.IsAboveTheItemsOfLeafUnits(structure.IsRightAboveTheLeaf)).ToHashSet(ReferenceEqualityComparer.Instance);
            var childItems = await ChildItemsOf(childrenByParentLink.Cast<Feature>());

            var sizes = new Dictionary<Feature, int>(ReferenceEqualityComparer.Instance);
            foreach (var item in items)
            {
                sizes[item] = childrenByParentLink.Contains(item) ? ChildItemCount(childItems, item) : ChildWorkItemCount(item);
            }

            return sizes;
        }

        /// <summary>
        /// The same answer for the metrics that are computed inside the synchronous metrics cache and served by synchronous
        /// routes. The read runs on the request's own thread, one query after the other, so nothing else uses the database
        /// context while it waits.
        /// </summary>
        public IReadOnlyDictionary<Feature, int> OfNow(IReadOnlyCollection<Feature> items) => Of(items).GetAwaiter().GetResult();

        private static int ChildWorkItemCount(Feature item) => item.Size;

        private static int ChildItemCount(IReadOnlyDictionary<int, IReadOnlyList<Feature>> childItems, Feature item)
            => childItems.GetValueOrDefault(item.Id)?.Select(child => child.Id).Distinct().Count() ?? 0;

        private async Task<IReadOnlyDictionary<int, IReadOnlyList<Feature>>> ChildItemsOf(IEnumerable<Feature> parents)
        {
            var parentIds = parents.Select(parent => parent.Id).Distinct().ToList();
            return parentIds.Count == 0 || featureWork is null
                ? new Dictionary<int, IReadOnlyList<Feature>>()
                : await featureWork.ChildrenOf(parentIds);
        }
    }
}
