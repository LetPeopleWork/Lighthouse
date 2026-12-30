using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The additional fields a unit's items carry values of, by the names that head their columns.</summary>
    [ExtendObjectType("Unit")]
    public class UnitItemFieldsField
    {
        [UnitRead]
        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<ItemFieldAnswer> GetItemFields([Parent] UnitId unit, MeasuredUnits units)
            => [.. FlowMetricsRefusals.Found(units, unit).Connection.AdditionalFieldDefinitions.Select(field => new ItemFieldAnswer(field.Id, field.DisplayName))];
    }
}
