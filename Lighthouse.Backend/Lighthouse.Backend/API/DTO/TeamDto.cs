using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using System.Text.Json.Serialization;

namespace Lighthouse.Backend.API.DTO
{
    public class TeamDto : WorkTrackingSystemOptionsOwnerDtoBase
    {
        public TeamDto() : base()
        {            
        }

        public TeamDto(Team team, LeafCapacityView capacity, DateOnly today, bool refinementConfigured) : base(team)
        {
            FeatureWip = capacity.FeatureWip;
            UseFixedDatesForThroughput = capacity.UseFixedDatesForThroughput;

            var throughputSettings = capacity.ThroughputWindowOn(today);
            ThroughputStartDate = throughputSettings.StartDate;
            ThroughputEndDate = throughputSettings.EndDate;

            WorkItemTypes = team.WorkItemTypes;
            RefinementConfigured = refinementConfigured;
        }

        [JsonRequired]
        public int FeatureWip { get; set; }

        public List<EntityReferenceDto> Features { get; } = [];

        public List<EntityReferenceDto> Portfolios { get; } = [];

        public List<string> WorkItemTypes { get; } = [];

        public bool UseFixedDatesForThroughput { get; }

        public DateTime ThroughputStartDate { get; }

        public DateTime ThroughputEndDate { get; }

        public bool HasThroughputBlackoutOverlap { get; set; }

        public bool HasForecastFilter { get; set; }

        public bool RefinementConfigured { get; }
    }
}
