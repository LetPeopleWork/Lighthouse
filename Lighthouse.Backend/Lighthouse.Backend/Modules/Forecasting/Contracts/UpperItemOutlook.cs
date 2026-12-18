using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>
    /// When an item above the Teams is likely done: its outlook, the distribution that outlook shows as dates if it has
    /// one, how many of the items directly below it there are and how many of those are done, the summed size and the
    /// Teams of the items right above the Teams below it, and the level number of the items it walked. It also names the
    /// units that hold the items directly below it.
    /// </summary>
    public sealed record UpperItemOutlook(CompletionOutlook Outlook, WhenForecast? Dates, int ItemsBelow, int ItemsBelowDone, int SizeBelow, IReadOnlyCollection<int> LeafUnitsBelow, IReadOnlyDictionary<int, int>? LevelOfItems = null)
    {
        public IReadOnlyCollection<ItemsHeldByUnit> UnitsBelow { get; init; } = [];
    }
}
