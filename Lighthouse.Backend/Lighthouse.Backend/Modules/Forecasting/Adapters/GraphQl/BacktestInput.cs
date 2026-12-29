using HotChocolate.Types;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl
{
    /// <summary>The period to score, the history to forecast it from, and whether the forecast filter counts.</summary>
    public sealed record BacktestInput
    {
        public DateOnly StartDate { get; init; }

        public DateOnly EndDate { get; init; }

        public DateOnly HistoricalStartDate { get; init; }

        public DateOnly HistoricalEndDate { get; init; }

        [DefaultValue(ForecastFilterChoice.AsConfigured)]
        public ForecastFilterChoice Filter { get; init; }
    }
}
