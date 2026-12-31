using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    /// <summary>
    /// Walks the items below each item above the Teams and answers from what the items right above the Teams say: their
    /// blended dates, the progress of the items directly below, their summed size and the Teams working on them.
    /// </summary>
    public sealed class UpperItemOutlooks(IFeatureWorkReader featureWork, IItemForecastReader itemForecasts, IOrganisationStructureQuery? structureQuery = null) : IUpperItemOutlookReader
    {
        public async Task<IReadOnlyDictionary<int, UpperItemOutlook>> OutlookOfEach(IReadOnlyCollection<int> upperItemIds)
        {
            var roots = await featureWork.FeaturesWithTheirWork(upperItemIds);
            var structure = await StructureRead.Of(structureQuery, CancellationToken.None);

            var below = await BelowThe(roots, structure);
            var forecasts = await itemForecasts.ForecastsOf([.. below.RightAboveTheTeams.Keys], ForecastParts.Completion);
            var leafOutlooks = below.RightAboveTheTeams.ToDictionary(item => item.Key, item => ItemOutlook.Of(item.Value, ItemForecast.Of(forecasts, item.Key)));

            var levelOfItems = Feature.LevelNumbersOf([.. roots, .. below.Upper.Values, .. below.RightAboveTheTeams.Values]);
            var blended = new Dictionary<int, CompletionOutlook>();
            var answer = new Dictionary<int, UpperItemOutlook>();
            foreach (var root in roots)
            {
                var rootId = root.Id;
                var outlook = BlendOf(rootId, below, leafOutlooks, blended, []);
                var childIds = below.ChildrenOf.GetValueOrDefault(rootId) ?? [];
                var children = childIds.Select(id => below.Upper.GetValueOrDefault(id) ?? below.RightAboveTheTeams[id]).ToList();
                var doneBelow = children.Count(child => child.StateCategory == StateCategories.Done);
                var rightAboveTheTeams = below.RightAboveTheTeamsUnder(rootId);
                answer[rootId] = new UpperItemOutlook(outlook, OutlookDates.DatesOf(outlook, forecasts), childIds.Count, doneBelow, rightAboveTheTeams.Sum(item => item.Size), Feature.LeafUnitIdsOf(rightAboveTheTeams), levelOfItems)
                {
                    UnitsBelow = HoldersOf(children, root, structure),
                };
            }

            return answer;
        }

        private static List<ItemsHeldByUnit> HoldersOf(IEnumerable<Feature> childrenBelow, Feature parent, StructureRead structure)
            => [.. childrenBelow
                .SelectMany(child => child.UnitsDirectlyBelow(parent.LevelsOfItsUnits(), structure.LevelAbove).DistinctBy(unit => unit.Id).Select(unit => (Unit: unit, Child: child)))
                .GroupBy(held => held.Unit.Id)
                .Select(group => ItemsHeldByUnit.Of(group.First().Unit, group.Count(), group.Count(held => held.Child.StateCategory == StateCategories.Done)))
                .OrderBy(held => held.Name, StringComparer.Ordinal).ThenBy(held => held.Id)];

        public async Task<IReadOnlyCollection<int>> LeafUnitsWorkingOn(IReadOnlyCollection<int> itemIds)
            => [.. (await LeafUnitsWorkingOnEach(itemIds)).Values.SelectMany(leafUnitIds => leafUnitIds).Distinct()];

        public async Task<IReadOnlyCollection<int>> LeafUnitsWorkingOnTheItemsOf(Unit upperUnit, IReadOnlyList<Feature> itemsOfTheUnit)
        {
            var structure = await StructureRead.Of(structureQuery, CancellationToken.None);
            if (structure.IsRightAboveTheLeaf(LevelId.Of(upperUnit)))
            {
                return Feature.LeafUnitIdsOf(itemsOfTheUnit);
            }

            var below = await BelowThe(itemsOfTheUnit, structure);
            return Feature.LeafUnitIdsOf(below.RightAboveTheTeams.Values);
        }

        public async Task<IReadOnlyDictionary<int, IReadOnlyCollection<int>>> LeafUnitsWorkingOnEach(IReadOnlyCollection<int> itemIds)
        {
            var items = await featureWork.FeaturesWithTheirWork(itemIds);
            var structure = await StructureRead.Of(structureQuery, CancellationToken.None);
            var upper = items.Where(item => item.IsAboveTheItemsOfLeafUnits(structure.IsRightAboveTheLeaf)).ToHashSet();

            var below = await BelowThe([.. upper], structure);

            return items.ToDictionary(
                item => item.Id,
                item => Feature.LeafUnitIdsOf(upper.Contains(item) ? below.RightAboveTheTeamsUnder(item.Id) : [item]));
        }

        public async Task<IReadOnlyDictionary<int, IReadOnlyList<Feature>>> ItemsRightAboveTheTeamsBelowEach(IReadOnlyList<Feature> itemsAsLoaded)
        {
            var structure = await StructureRead.Of(structureQuery, CancellationToken.None);
            var upper = itemsAsLoaded.Where(item => item.IsAboveTheItemsOfLeafUnits(structure.IsRightAboveTheLeaf)).DistinctBy(item => item.Id).ToList();

            var below = await BelowThe(upper, structure);

            return upper.ToDictionary(item => item.Id, item => (IReadOnlyList<Feature>)below.RightAboveTheTeamsUnder(item.Id));
        }

        private async Task<ItemsBelow> BelowThe(IReadOnlyList<Feature> roots, StructureRead structure)
        {
            var below = new ItemsBelow();
            var held = roots.ToDictionary(root => root.Id);
            var frontier = roots.Select(root => root.Id).ToList();
            var seen = frontier.ToHashSet();

            while (frontier.Count > 0)
            {
                var next = new List<int>();
                foreach (var (parentId, children) in await featureWork.ChildrenOf(frontier, structure))
                {
                    below.ChildrenOf[parentId] = [.. children.Select(child => child.Id).Distinct()];
                    foreach (var child in children.Where(child => seen.Add(child.Id)))
                    {
                        if (child.IsAboveTheItemsOfLeafUnits(structure.IsRightAboveTheLeaf))
                        {
                            held[child.Id] = child;
                            next.Add(child.Id);
                        }
                        else
                        {
                            below.RightAboveTheTeams[child.Id] = child;
                        }
                    }
                }

                frontier = next;
            }

            below.Upper = held;

            return below;
        }

        private static CompletionOutlook BlendOf(int itemId, ItemsBelow below, Dictionary<int, CompletionOutlook> leafOutlooks, Dictionary<int, CompletionOutlook> blended, HashSet<int> walking)
        {
            if (leafOutlooks.TryGetValue(itemId, out var own))
            {
                return own;
            }

            if (blended.TryGetValue(itemId, out var known))
            {
                return known;
            }

            var children = walking.Add(itemId) && below.ChildrenOf.TryGetValue(itemId, out var ids)
                ? ids.Where(id => !walking.Contains(id)).Select(id => BlendOf(id, below, leafOutlooks, blended, walking)).ToList()
                : [];
            walking.Remove(itemId);

            var outlook = ItemOutlook.OfUpper(itemId, below.Upper[itemId].StateCategory == StateCategories.Done, children);
            blended[itemId] = outlook;

            return outlook;
        }

        private sealed class ItemsBelow
        {
            public Dictionary<int, List<int>> ChildrenOf { get; } = [];

            public Dictionary<int, Feature> RightAboveTheTeams { get; } = [];

            public Dictionary<int, Feature> Upper { get; set; } = [];

            /// <summary>Each item right above the Teams somewhere below this one, once, however many paths lead to it.</summary>
            public List<Feature> RightAboveTheTeamsUnder(int itemId)
            {
                var visited = new HashSet<int> { itemId };
                var pending = new Stack<int>(ChildrenOf.GetValueOrDefault(itemId) ?? []);
                var found = new List<Feature>();
                while (pending.TryPop(out var id))
                {
                    if (!visited.Add(id))
                    {
                        continue;
                    }

                    if (RightAboveTheTeams.TryGetValue(id, out var item))
                    {
                        found.Add(item);
                    }

                    foreach (var child in ChildrenOf.GetValueOrDefault(id) ?? [])
                    {
                        pending.Push(child);
                    }
                }

                return found;
            }
        }
    }
}
