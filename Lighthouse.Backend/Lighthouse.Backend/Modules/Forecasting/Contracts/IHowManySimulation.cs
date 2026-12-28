using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    public interface IHowManySimulation
    {
        HowManyForecast HowMany(Throughput throughput, int days);

        HowManyForecast PredictWorkItemCreation(Team team, string[] workItemTypes, DateTime startDate, DateTime endDate, int daysToForecast);
    }
}
