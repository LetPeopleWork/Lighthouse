using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl
{
    /// <summary>Forecasting's addition to a unit. It runs a simulation, so one request may ask only a few of them.</summary>
    [ExtendObjectType("Unit")]
    public class UnitManualForecastField
    {
        /// <summary>Null for an upper unit, which finishes no items of its own.</summary>
        [UnitRead]
        [Cost(200)]
        [SafeToCompress]
        public async Task<ManualForecastAnswer?> GetManualForecast(
            [Parent] UnitId unit,
            int? remainingItems,
            DateOnly? targetDate,
            IUnitReader units,
            [Service] ManualForecasts forecasts,
            ForecastFilterChoice filter = ForecastFilterChoice.AsConfigured)
            => units.FindLeafUnit(unit) is { } leafUnit
                ? ManualForecastAnswer.Of(await forecasts.Of(leafUnit, remainingItems, targetDate, filter.ToFilterMode()))
                : null;
    }
}
