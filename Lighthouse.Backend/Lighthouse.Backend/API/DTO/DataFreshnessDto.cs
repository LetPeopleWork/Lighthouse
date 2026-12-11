using System.Text.Json.Serialization;

namespace Lighthouse.Backend.API.DTO
{
    public class DataFreshnessDto
    {
        /// <summary>The number of the level: 1 for the Teams, 2 for the level above.</summary>
        [JsonRequired]
        public int LevelId { get; set; }

        [JsonRequired]
        public int MaxAgeMinutes { get; set; }
    }
}
