namespace Lighthouse.Backend.API.DTO
{
    public class FeatureLikelihoodDto
    {
        public int FeatureId { get; set; }

        // null = cannot be forecast; the reasons say why, and only the Teams the reader may read are named.
        public double? LikelihoodPercentage { get; set; }

        public List<string> TeamsWithoutForecast { get; set; } = [];

        public List<OutlookReasonDto> OutlookReasons { get; set; } = [];

        public List<WhenForecastDto> CompletionDates { get; set; } = [];

        public bool HasSufficientData { get; set; } = true;
    }
}
