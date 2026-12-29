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
    public class UnitNewItemForecastField
    {
        /// <summary>Null for an upper unit, which gets no items of its own. The first and the last day of the history both count.</summary>
        [UnitRead]
        [Cost(200)]
        [SafeToCompress]
        public NewItemForecastAnswer? GetNewItemForecast(
            [Parent] UnitId unit,
            DateOnly historyFrom,
            DateOnly historyTo,
            DateOnly targetDate,
            string[] itemTypes,
            IUnitReader units,
            [Service] NewItemForecasts forecasts)
        {
            if (units.FindLeafUnit(unit) is not { } leafUnit)
            {
                return null;
            }

            if (historyFrom > historyTo)
            {
                throw new GraphQLException(ErrorBuilder.New()
                    .SetMessage($"The history starts on {historyFrom:yyyy-MM-dd}, after it ends on {historyTo:yyyy-MM-dd}. Ask for a historyFrom that is not after historyTo.")
                    .SetCode("invalid-request")
                    .Build());
            }

            return new NewItemForecastAnswer(ItemCountForecastAnswer.ListOf(forecasts.Of(leafUnit, historyFrom, historyTo, targetDate, itemTypes)));
        }
    }
}
