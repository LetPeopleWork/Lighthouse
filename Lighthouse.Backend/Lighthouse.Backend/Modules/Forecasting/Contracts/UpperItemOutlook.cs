using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>
    /// When an item above the Teams is likely done: its outlook, the distribution that outlook shows as dates if it has
    /// one, and how many of the items directly below it there are and how many of those are done.
    /// </summary>
    public sealed record UpperItemOutlook(CompletionOutlook Outlook, WhenForecast? Dates, int ItemsBelow, int ItemsBelowDone);
}
