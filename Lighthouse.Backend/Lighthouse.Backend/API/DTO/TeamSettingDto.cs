using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using System.Text.Json.Serialization;

namespace Lighthouse.Backend.API.DTO
{
    public class TeamSettingDto : SettingsOwnerDtoBase
    {
        public TeamSettingDto() : base()
        {
        }

        public TeamSettingDto(TeamOnItsConnection teamOnItsConnection, LeafCapacityView capacity, DateOnly today, RefinementSettings? refinement) : base(teamOnItsConnection)
        {
            var team = teamOnItsConnection.Team;
            ThroughputHistory = capacity.ThroughputHistoryDays;
            UseFixedDatesForThroughput = capacity.UseFixedDatesForThroughput;

            var throughputSettings = capacity.ThroughputWindowOn(today);
            ThroughputHistoryStartDate = throughputSettings.StartDate;
            ThroughputHistoryEndDate = throughputSettings.EndDate;

            FeatureWIP = capacity.FeatureWip;
            DoneItemsCutoffDays = team.DoneItemsCutoffDays;
            ForecastFilterRuleSetJson = capacity.ForecastFilterRuleSetJson;
            ConcurrencyToken = team.ConcurrencyToken;
            Refinement = refinement is null ? null : new RefinementSettingsDto(refinement);
            DataRetrievalSchema = DataRetrievalSchemaDto.ForTeam(teamOnItsConnection.Connection.WorkTrackingSystem);
        }

        [JsonRequired]
        public int ThroughputHistory { get; set; }

        [JsonRequired]
        public bool UseFixedDatesForThroughput { get; set; }

        public DateTime? ThroughputHistoryStartDate { get; set; }

        public DateTime? ThroughputHistoryEndDate { get; set; }

        [JsonRequired]
        public int FeatureWIP { get; set; }

        /// <summary>
        /// The auto-adjust is gone. Clients released apart still send this field, so it is accepted, may be left out,
        /// is ignored on a save and always reads false.
        /// </summary>
        public bool? AutomaticallyAdjustFeatureWIP { get; set; } = false;

        public int DoneItemsCutoffDays { get; set; } = 365;

        public string? ForecastFilterRuleSetJson { get; set; }

        /// <summary>Null on a save means "leave the refinement states as they are"; an empty list clears them.</summary>
        public RefinementSettingsDto? Refinement { get; set; }
    }
}
