using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    public interface IForecastRealityCheckService
    {
        RealityCheckResultDto Run(Team team, LeafCapacityView capacity, ThroughputFilterMode mode);
    }
}
