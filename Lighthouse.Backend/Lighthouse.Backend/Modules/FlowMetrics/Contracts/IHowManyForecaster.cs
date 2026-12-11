using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Modules.FlowMetrics.Contracts
{
    /// <summary>
    /// How many items a throughput is likely to finish in a number of days.
    /// </summary>
    public interface IHowManyForecaster
    {
        HowManyForecast HowMany(Throughput throughput, int days);
    }
}
