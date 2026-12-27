using HotChocolate;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    internal static class FlowMetricsRefusals
    {
        /// <summary>The unit was there when the request began, and may have been deleted since.</summary>
        public static UnitOnItsConnection Found(MeasuredUnits units, UnitId unit)
            => units.Find(unit) ?? throw Of("No such unit.", UnitRefusalCodes.NotFound);

        public static GraphQLException Of(string message, string code)
            => new(ErrorBuilder.New().SetMessage(message).SetCode(code).Build());
    }
}
