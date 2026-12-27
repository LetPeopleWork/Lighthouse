using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// A portfolio run chart holds Features, which know their size and the team that owns them. Those
    /// two are restated here rather than inherited because the Work Item dialog only draws its "Owned
    /// by" column when the payload actually carries owningTeam, and a chart whose items were written
    /// as the plainer base type loses the column with no error anywhere to explain it.
    /// </summary>
    public class PortfolioRunChartWorkItemDto : RunChartWorkItemDto
    {
        public PortfolioRunChartWorkItemDto(FlowItem row)
            : base(row)
        {
            Size = row.Size ?? 0;
            OwningTeam = row.OwningUnitName ?? string.Empty;
        }

        public int Size { get; }

        public string OwningTeam { get; }
    }
}
