using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Forecasting.Domain
{
    /// <summary>What a Team can take on and the window and rules its forecasts draw from, kept by Forecasting under the Team's id.</summary>
    public sealed class LeafCapacity
    {
        private LeafCapacity()
        {
        }

        public int TeamId { get; private set; }

        public Team? Team { get; private set; }

        public int FeatureWip { get; private set; }

        public bool AutomaticallyAdjustFeatureWip { get; private set; }

        public bool UseFixedDatesForThroughput { get; private set; }

        public int ThroughputHistoryDays { get; private set; }

        public DateTime? ThroughputHistoryStartDate { get; private set; }

        public DateTime? ThroughputHistoryEndDate { get; private set; }

        public string? ForecastFilterRuleSetJson { get; private set; }

        // The key and the seven capacity values each stand for one Team column this record takes over; the
        // domain may not take Forecasting's contract record, so the values arrive one by one.
#pragma warning disable S107
        public static LeafCapacity Create(int teamId, int featureWip, bool automaticallyAdjustFeatureWip, bool useFixedDatesForThroughput, int throughputHistoryDays, DateTime? throughputHistoryStartDate, DateTime? throughputHistoryEndDate, string? forecastFilterRuleSetJson)
        {
            var capacity = WithValues(featureWip, automaticallyAdjustFeatureWip, useFixedDatesForThroughput, throughputHistoryDays, throughputHistoryStartDate, throughputHistoryEndDate, forecastFilterRuleSetJson);
            capacity.TeamId = teamId;
            return capacity;
        }

        public static LeafCapacity CreateForNewTeam(Team team, int featureWip, bool automaticallyAdjustFeatureWip, bool useFixedDatesForThroughput, int throughputHistoryDays, DateTime? throughputHistoryStartDate, DateTime? throughputHistoryEndDate, string? forecastFilterRuleSetJson)
        {
            var capacity = WithValues(featureWip, automaticallyAdjustFeatureWip, useFixedDatesForThroughput, throughputHistoryDays, throughputHistoryStartDate, throughputHistoryEndDate, forecastFilterRuleSetJson);
            capacity.Team = team;
            return capacity;
        }
#pragma warning restore S107

        /// <summary>The capacity a Team of the previous release held in its own columns.</summary>
        public static LeafCapacity CopiedFrom(Team team)
            => Create(team.Id, team.FeatureWIP, team.AutomaticallyAdjustFeatureWIP, team.UseFixedDatesForThroughput, team.ThroughputHistory,
                team.ThroughputHistoryStartDate, team.ThroughputHistoryEndDate, team.ForecastFilterRuleSetJson);

        /// <param name="today">The instance's calendar day; the record gets no clock because EF builds it.</param>
        public ThroughputSettings ThroughputSettings(DateOnly today)
            => Models.ThroughputSettings.For(today, ThroughputHistoryDays, UseFixedDatesForThroughput, ThroughputHistoryStartDate, ThroughputHistoryEndDate);

        public void Take(int featureWip, bool automaticallyAdjustFeatureWip, bool useFixedDatesForThroughput, int throughputHistoryDays, DateTime? throughputHistoryStartDate, DateTime? throughputHistoryEndDate, string? forecastFilterRuleSetJson)
        {
            FeatureWip = featureWip;
            AutomaticallyAdjustFeatureWip = automaticallyAdjustFeatureWip;
            UseFixedDatesForThroughput = useFixedDatesForThroughput;
            ThroughputHistoryDays = throughputHistoryDays;
            ThroughputHistoryStartDate = throughputHistoryStartDate;
            ThroughputHistoryEndDate = throughputHistoryEndDate;
            ForecastFilterRuleSetJson = forecastFilterRuleSetJson;
        }

        /// <summary>
        /// A rolled-back release saved the Team's columns without this record, so on the next start the columns are
        /// the newer values and the record takes them.
        /// </summary>
        public void TakeTheColumnsOf(Team team)
        {
            if (!HoldsTheColumnsOf(team))
            {
                Take(team.FeatureWIP, team.AutomaticallyAdjustFeatureWIP, team.UseFixedDatesForThroughput, team.ThroughputHistory,
                    team.ThroughputHistoryStartDate, team.ThroughputHistoryEndDate, team.ForecastFilterRuleSetJson);
            }
        }

        private bool HoldsTheColumnsOf(Team team)
            => FeatureWip == team.FeatureWIP
               && AutomaticallyAdjustFeatureWip == team.AutomaticallyAdjustFeatureWIP
               && UseFixedDatesForThroughput == team.UseFixedDatesForThroughput
               && ThroughputHistoryDays == team.ThroughputHistory
               && ThroughputHistoryStartDate == team.ThroughputHistoryStartDate
               && ThroughputHistoryEndDate == team.ThroughputHistoryEndDate
               && ForecastFilterRuleSetJson == team.ForecastFilterRuleSetJson;

        private static LeafCapacity WithValues(int featureWip, bool automaticallyAdjustFeatureWip, bool useFixedDatesForThroughput, int throughputHistoryDays, DateTime? throughputHistoryStartDate, DateTime? throughputHistoryEndDate, string? forecastFilterRuleSetJson)
            => new()
            {
                FeatureWip = featureWip,
                AutomaticallyAdjustFeatureWip = automaticallyAdjustFeatureWip,
                UseFixedDatesForThroughput = useFixedDatesForThroughput,
                ThroughputHistoryDays = throughputHistoryDays,
                ThroughputHistoryStartDate = throughputHistoryStartDate,
                ThroughputHistoryEndDate = throughputHistoryEndDate,
                ForecastFilterRuleSetJson = forecastFilterRuleSetJson,
            };
    }
}
