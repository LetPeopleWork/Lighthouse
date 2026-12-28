using Lighthouse.Backend.API.DTO;

namespace Lighthouse.Backend.Tests.Acceptance.Forecasting
{
    /// <summary>When the forecast of an item was last updated, and the dates it gives, as the answer about that item says them.</summary>
    internal sealed record ForecastAsShown(DateTime LastUpdated, string Dates)
    {
        public static ForecastAsShown In(FeatureDto answer)
            => new(answer.LastUpdated, string.Join(", ", answer.Forecasts.Select(date => $"{date.Probability}% by {date.ExpectedDate:yyyy-MM-dd}")));
    }
}
