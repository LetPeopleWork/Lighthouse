using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>Reads the completion outlook of items above the Teams, blended from the items one level below them.</summary>
    public interface IUpperItemOutlookReader
    {
        /// <summary>The outlook of each given item by its id. An id the reader holds no item for is left out.</summary>
        Task<IReadOnlyDictionary<int, UpperItemOutlook>> OutlookOfEach(IReadOnlyCollection<int> upperItemIds);

        /// <summary>
        /// The ids of the Teams working on the given items, each once: the Teams of an item right above the Teams itself, and
        /// of an item above them, the Teams of the items right above the Teams below it. An id the reader holds no item for adds none.
        /// </summary>
        Task<IReadOnlyCollection<int>> LeafUnitsWorkingOn(IReadOnlyCollection<int> itemIds);

        /// <summary>
        /// The ids of the Teams working on the items an upper unit holds, each once, read from those items as they are already
        /// loaded: on the level right above the Teams their own work, on a level above it the work of the items right above the
        /// Teams below them. No other unit of the level is read.
        /// </summary>
        Task<IReadOnlyCollection<int>> LeafUnitsWorkingOnTheItemsOf(Unit upperUnit, IReadOnlyList<Feature> itemsOfTheUnit);

        /// <summary>The ids of the Teams working on each given item, by its id, read the same way and in one walk for all of them.</summary>
        Task<IReadOnlyDictionary<int, IReadOnlyCollection<int>>> LeafUnitsWorkingOnEach(IReadOnlyCollection<int> itemIds);

        /// <summary>
        /// For each given item above the Teams, by its id, the items right above the Teams anywhere below it, each once however
        /// many paths or loops of parent links lead to it, read from the given items as they are already loaded. An item right
        /// above the Teams, or held by no unit, has no entry.
        /// </summary>
        Task<IReadOnlyDictionary<int, IReadOnlyList<Feature>>> ItemsRightAboveTheTeamsBelowEach(IReadOnlyList<Feature> itemsAsLoaded);
    }
}
