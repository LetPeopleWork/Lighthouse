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

        public static LeafCapacity Create(int teamId, FeatureWip featureWip, bool useFixedDatesForThroughput, int throughputHistoryDays, DateTime? throughputHistoryStartDate, DateTime? throughputHistoryEndDate, string? forecastFilterRuleSetJson)
        {
            var capacity = new LeafCapacity { TeamId = teamId };
            capacity.Take(featureWip, useFixedDatesForThroughput, throughputHistoryDays, throughputHistoryStartDate, throughputHistoryEndDate, forecastFilterRuleSetJson);
            return capacity;
        }

        public static LeafCapacity CreateForNewTeam(Team team, FeatureWip featureWip, bool useFixedDatesForThroughput, int throughputHistoryDays, DateTime? throughputHistoryStartDate, DateTime? throughputHistoryEndDate, string? forecastFilterRuleSetJson)
        {
            var capacity = new LeafCapacity { Team = team };
            capacity.Take(featureWip, useFixedDatesForThroughput, throughputHistoryDays, throughputHistoryStartDate, throughputHistoryEndDate, forecastFilterRuleSetJson);
            return capacity;
        }

        /// <summary>The capacity a Team of the previous release held in its own columns.</summary>
        public static LeafCapacity CopiedFrom(Team team)
            => Create(team.Id, Domain.FeatureWip.CarriedOverFrom(team.FeatureWIP), team.UseFixedDatesForThroughput, team.ThroughputHistory,
                team.ThroughputHistoryStartDate, team.ThroughputHistoryEndDate, team.ForecastFilterRuleSetJson);

        /// <summary>Keyed through the Team itself, so the save that gives the Team its id gives the capacity the same one.</summary>
        public static LeafCapacity CopiedForNewTeam(Team team)
            => CreateForNewTeam(team, Domain.FeatureWip.CarriedOverFrom(team.FeatureWIP), team.UseFixedDatesForThroughput, team.ThroughputHistory,
                team.ThroughputHistoryStartDate, team.ThroughputHistoryEndDate, team.ForecastFilterRuleSetJson);

        /// <remarks>
        /// The auto-adjust is gone, so its column is always written off: a rollback to the previous release must not
        /// start adjusting the Feature WIP again.
        /// </remarks>
        public void Take(FeatureWip featureWip, bool useFixedDatesForThroughput, int throughputHistoryDays, DateTime? throughputHistoryStartDate, DateTime? throughputHistoryEndDate, string? forecastFilterRuleSetJson)
        {
            FeatureWip = featureWip.Value;
            AutomaticallyAdjustFeatureWip = false;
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
            => Take(Domain.FeatureWip.CarriedOverFrom(team.FeatureWIP), team.UseFixedDatesForThroughput, team.ThroughputHistory,
                team.ThroughputHistoryStartDate, team.ThroughputHistoryEndDate, team.ForecastFilterRuleSetJson);
    }
}
