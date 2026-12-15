using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>What an item above the Teams shows: its outlook with the dates it reads as, and how many of the items below it are done out of how many there are.</summary>
    public sealed record UpperItemFacts(CompletionOutlook Outlook, WhenForecast? Dates, int ProgressDone, int ProgressTotal)
    {
        public static UpperItemFacts Of(UpperItemOutlook read) => new(read.Outlook, read.Dates, read.ItemsBelowDone, read.ItemsBelow);
    }
}
