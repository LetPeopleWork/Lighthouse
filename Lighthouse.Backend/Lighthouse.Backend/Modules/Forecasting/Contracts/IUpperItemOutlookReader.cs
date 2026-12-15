namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>Reads the completion outlook of items above the Teams, blended from the items one level below them.</summary>
    public interface IUpperItemOutlookReader
    {
        /// <summary>The outlook of each given item by its id. An id the reader holds no item for is left out.</summary>
        Task<IReadOnlyDictionary<int, CompletionOutlook>> OutlookOfEach(IReadOnlyCollection<int> upperItemIds);
    }
}
