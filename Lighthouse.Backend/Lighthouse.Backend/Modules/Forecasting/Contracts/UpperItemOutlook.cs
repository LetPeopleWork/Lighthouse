using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>
    /// When an item above the Teams is likely done: its outlook, the distribution that outlook shows as dates if it has
    /// one, and how many of the items directly below it there are and how many of those are done, and the level number of the items it walked.
    /// </summary>
    public sealed record UpperItemOutlook(CompletionOutlook Outlook, WhenForecast? Dates, int ItemsBelow, int ItemsBelowDone, IReadOnlyDictionary<int, int>? LevelOfItems = null);
}
