using System.Text.Json.Serialization;

namespace Lighthouse.Backend.API.DTO
{
    public class DataFreshnessDto
    {
        [JsonRequired]
        public string LevelId { get; set; } = string.Empty;

        [JsonRequired]
        public int MaxAgeMinutes { get; set; }
    }
}
