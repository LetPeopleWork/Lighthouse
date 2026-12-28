using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>
    /// The range asked about and the named Cycle Time to measure, or none for the Cycle Time every unit has. Like the
    /// range, it holds nothing loaded.
    /// </summary>
    public sealed record CycleTimesOfDefinition
    {
        private CycleTimesOfDefinition(FlowMetricsOfRange range, int? definitionId)
        {
            Range = range;
            DefinitionId = definitionId;
        }

        public FlowMetricsOfRange Range { get; }

        public int? DefinitionId { get; }

        /// <param name="range">The unit and the days asked about.</param>
        /// <param name="definitionId">The number of a named Cycle Time, or none.</param>
        public static CycleTimesOfDefinition Of(FlowMetricsOfRange range, int? definitionId) => new(range, CycleTimeDefinition.NumberAskedFor(definitionId));
    }
}
