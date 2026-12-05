namespace Lighthouse.Backend.API.DTO
{
    public class FeatureLikelihoodDto
    {
        public int FeatureId { get; set; }

        // null = cannot be forecast; the named teams say why.
        public double? LikelihoodPercentage { get; set; }

        public List<string> TeamsWithoutForecast { get; set; } = [];

        public List<WhenForecastDto> CompletionDates { get; set; } = [];

        public bool HasSufficientData { get; set; } = true;
    }
}
