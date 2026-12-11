using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>What a Team can take on and the window and rules its forecasts draw from.</summary>
    public sealed record LeafCapacityView(
        UnitId Team,
        int FeatureWip,
        bool UseFixedDatesForThroughput,
        int ThroughputHistoryDays,
        DateTime? ThroughputHistoryStartDate,
        DateTime? ThroughputHistoryEndDate,
        string? ForecastFilterRuleSetJson)
    {
        /// <summary>Null when the Team fixed the dates its forecasts draw from.</summary>
        public int? RollingThroughputHistoryDays => UseFixedDatesForThroughput ? null : ThroughputHistoryDays;

        /// <summary>The days the Team's forecasts draw from, for a caller that has no use for the rules.</summary>
        public ThroughputSettings ThroughputWindowOn(DateOnly day) => ForecastWindowOn(day).Days;

        public ForecastWindow ForecastWindowOn(DateOnly day)
            => new(ThroughputSettings.For(day, ThroughputHistoryDays, UseFixedDatesForThroughput, ThroughputHistoryStartDate, ThroughputHistoryEndDate), ForecastFilterRuleSetJson);
    }
}
