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
    }
}
