using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    /// <summary>
    /// How many new items of the named types a leaf unit will get by a day, going by how many it got on each day of a
    /// history whose first and last day both count. Listed from the highest chance to the lowest.
    /// </summary>
    public class NewItemForecasts(IHowManySimulation howManySimulation, ILighthouseClock clock)
    {
        public IReadOnlyList<ItemCountForecast> Of(Team leafUnit, DateOnly historyFrom, DateOnly historyTo, DateOnly targetDay, string[] itemTypes)
        {
            var forecast = howManySimulation.PredictWorkItemCreation(
                leafUnit,
                itemTypes,
                InstanceCalendar.AsUtcMidnight(historyFrom),
                InstanceCalendar.AsUtcMidnight(historyTo),
                targetDay.DayNumber - clock.Today.DayNumber);

            return [.. ForecastDate.UsualPercentiles
                .OrderDescending()
                .Select(percentile => ItemCountForecast.SoManyOrFewer(forecast, percentile))];
        }
    }
}
