using Lighthouse.Backend.Models;
using System.Text.Json.Serialization;

namespace Lighthouse.Backend.API.DTO
{
    public class TeamSettingDto : SettingsOwnerDtoBase
    {
        public TeamSettingDto() : base()
        {
        }

        public TeamSettingDto(Team team, DateOnly today) : base(team)
        {
            ThroughputHistory = team.ThroughputHistory;
            UseFixedDatesForThroughput = team.UseFixedDatesForThroughput;

            var throughputSettings = team.GetThroughputSettings(today);
            ThroughputHistoryStartDate = throughputSettings.StartDate;
            ThroughputHistoryEndDate = throughputSettings.EndDate;

            FeatureWIP = team.FeatureWIP;
            DoneItemsCutoffDays = team.DoneItemsCutoffDays;
            ForecastFilterRuleSetJson = team.ForecastFilterRuleSetJson;
            ConcurrencyToken = team.ConcurrencyToken;
            Refinement = team.RefinementSettings is null ? null : new RefinementSettingsDto(team.RefinementSettings);

            if (team.WorkTrackingSystemConnection != null)
            {
                DataRetrievalSchema = DataRetrievalSchemaDto.ForTeam(
                    team.WorkTrackingSystemConnection.WorkTrackingSystem);
            }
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
