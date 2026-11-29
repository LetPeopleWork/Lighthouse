using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>What a Team can take on and the window and rules its forecasts draw from.</summary>
    public sealed record LeafCapacityView(
        UnitId Team,
        int FeatureWip,
        bool AutomaticallyAdjustFeatureWip,
        bool UseFixedDatesForThroughput,
        int ThroughputHistoryDays,
        DateTime? ThroughputHistoryStartDate,
        DateTime? ThroughputHistoryEndDate,
        string? ForecastFilterRuleSetJson)
    {
        public ThroughputSettings ThroughputWindowOn(DateOnly today)
            => ThroughputSettings.For(today, ThroughputHistoryDays, UseFixedDatesForThroughput, ThroughputHistoryStartDate, ThroughputHistoryEndDate);
    }
}
