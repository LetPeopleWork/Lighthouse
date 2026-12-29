using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    /// <summary>A percentile of a how-many forecast read as a number of items.</summary>
    public sealed record ItemCountForecast(int Percentile, int Count)
    {
        /// <summary>With this chance it will be so many items or more.</summary>
        public static ItemCountForecast SoManyOrMore(HowManyForecast forecast, int percentile)
            => new(percentile, forecast.GetProbability(percentile));

        /// <summary>With this chance it will be so many items or fewer: what is exceeded only with the rest of the chance.</summary>
        public static ItemCountForecast SoManyOrFewer(HowManyForecast forecast, int percentile)
            => new(percentile, forecast.GetProbability(100 - percentile));
    }
}
