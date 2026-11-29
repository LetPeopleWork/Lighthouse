namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    /// <summary>
    /// The capacity a request asks for, without a Team id, so a Team that is being created can be given its
    /// capacity before the database has assigned the Team its id.
    /// </summary>
    public sealed record LeafCapacityValues(
        int FeatureWip,
        bool AutomaticallyAdjustFeatureWip,
        bool UseFixedDatesForThroughput,
        int ThroughputHistoryDays,
        DateTime? ThroughputHistoryStartDate,
        DateTime? ThroughputHistoryEndDate,
        string? ForecastFilterRuleSetJson)
    {
        public LeafCapacityValues(int featureWip, bool useFixedDatesForThroughput, int throughputHistoryDays, DateTime? throughputHistoryStartDate,
            DateTime? throughputHistoryEndDate, string? forecastFilterRuleSetJson)
            : this(featureWip, false, useFixedDatesForThroughput, throughputHistoryDays, throughputHistoryStartDate, throughputHistoryEndDate, forecastFilterRuleSetJson)
        {
        }
    }
}
