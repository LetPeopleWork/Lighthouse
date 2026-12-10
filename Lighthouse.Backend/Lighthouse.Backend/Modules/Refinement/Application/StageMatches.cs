using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;

namespace Lighthouse.Backend.Modules.Refinement.Application
{
    /// <summary>Whether the Team uses stages at all, and the Work Items its Ready and Being refined rules each match.</summary>
    public sealed record StageMatches(bool StagesConfigured, IReadOnlySet<WorkItem> Ready, IReadOnlySet<WorkItem> BeingRefined)
    {
        public static StageMatches NoStages { get; } = new(false, new HashSet<WorkItem>(), new HashSet<WorkItem>());

        public RefinementStage? StageOf(WorkItem workItem)
            => StagesConfigured ? RefinementResolution.StageOf(Ready.Contains(workItem), BeingRefined.Contains(workItem)) : null;
    }
}
