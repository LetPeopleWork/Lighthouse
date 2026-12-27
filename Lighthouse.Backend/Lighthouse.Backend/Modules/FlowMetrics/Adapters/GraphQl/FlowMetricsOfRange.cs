using HotChocolate;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>
    /// The unit and the days whose metrics are asked for, both days included. It holds no loaded unit: metrics asked together
    /// are read at the same time, each with a database context of its own, and may not share what one of them loaded.
    /// </summary>
    public sealed record FlowMetricsOfRange
    {
        private const string InvalidRequest = "invalid-request";

        private readonly UnitId unit;

        private FlowMetricsOfRange(UnitId unit, DateOnly from, DateOnly to)
        {
            this.unit = unit;
            Start = from.ToDateTime(TimeOnly.MinValue);
            End = to.ToDateTime(TimeOnly.MinValue);
        }

        public DateTime Start { get; }

        public DateTime End { get; }

        public static FlowMetricsOfRange Of(UnitId unit, DateOnly from, DateOnly to)
            => from <= to ? new FlowMetricsOfRange(unit, from, to) : throw Refused("Start date must be before end date.", InvalidRequest);

        /// <summary>The unit was there when the request began, and may have been deleted since.</summary>
        public UnitOnItsConnection UnitAmong(MeasuredUnits units) => units.Find(unit) ?? throw Refused("No such unit.", UnitRefusalCodes.NotFound);

        private static GraphQLException Refused(string message, string code)
            => new(ErrorBuilder.New().SetMessage(message).SetCode(code).Build());
    }
}
