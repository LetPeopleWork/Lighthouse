using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;

namespace Lighthouse.Backend.Modules.Forecasting.Adapters.GraphQl
{
    /// <summary>Asking for new forecasts of one unit.</summary>
    [ExtendObjectType("Mutation")]
    public class UpdateForecastsField
    {
        [UnitWrite]
        public async Task<UpdateForecastsPayload> UpdateForecasts(UnitKey unit, [Service] ForecastRequests requests, CancellationToken cancellationToken)
            => await requests.Ask(unit.ToUnitId(), cancellationToken) is { } requested
                ? new UpdateForecastsPayload(requested)
                : throw new GraphQLException(ErrorBuilder.New().SetMessage("No such unit.").SetCode(UnitRefusalCodes.NotFound).Build());
    }
}
