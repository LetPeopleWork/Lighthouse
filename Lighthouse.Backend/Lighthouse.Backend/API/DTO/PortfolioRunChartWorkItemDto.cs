using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.Host;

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
        public PortfolioRunChartWorkItemDto(WorkItemBase workItem, ILighthouseClock clock, bool isBlocked, DateTime? asOf = null)
            : base(workItem, clock, isBlocked, asOf)
        {
            var feature = workItem as Feature;
            Size = feature?.Size ?? 0;
            OwningTeam = feature?.OwningTeam ?? string.Empty;
        }

        public int Size { get; }

        public string OwningTeam { get; }
    }
}
