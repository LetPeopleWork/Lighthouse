using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The unit and the day whose metrics are asked for. Like the range, it holds no loaded unit.</summary>
    public sealed record FlowMetricsOfDay(UnitId Unit, DateOnly Day)
    {
        public DateTime Start => Day.ToDateTime(TimeOnly.MinValue);

        public UnitOnItsConnection UnitAmong(MeasuredUnits units) => FlowMetricsRefusals.Found(units, Unit);
    }
}
