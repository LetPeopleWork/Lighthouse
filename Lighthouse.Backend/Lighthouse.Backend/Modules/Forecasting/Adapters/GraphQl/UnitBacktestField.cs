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
    public class UnitBacktestField
    {
        /// <summary>Null for an upper unit, which finishes no items of its own.</summary>
        [UnitRead]
        [Cost(200)]
        [SafeToCompress]
        public BacktestPayload? GetBacktest(
            [Parent] UnitId unit,
            BacktestInput input,
            IUnitReader units,
            [Service] Backtests backtests,
            [Service] ILighthouseClock clock)
        {
            if (units.FindLeafUnit(unit) is not { } leafUnit)
            {
                return null;
            }

            return BacktestPeriods.TryCreate(clock.Today, input.StartDate, input.EndDate, input.HistoricalStartDate, input.HistoricalEndDate, out var periods, out var refusal)
                ? BacktestPayload.Of(backtests.Of(leafUnit, periods, input.Filter.ToFilterMode()))
                : BacktestPayload.Refused(refusal);
        }
    }
}
