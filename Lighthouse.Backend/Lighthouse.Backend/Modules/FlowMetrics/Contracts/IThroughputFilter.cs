using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WorkItemRules;

namespace Lighthouse.Backend.Modules.FlowMetrics.Contracts
{
    /// <summary>
    /// Which of a Team's finished work items count towards the throughput a forecast is built from.
    /// </summary>
    public interface IThroughputFilter
    {
        WorkItemRuleSet? GetEffectiveRuleSet(Team team);

        /// <summary>The rules a stored rule set applies to the forecast, for a caller that owns where the rules are stored.</summary>
        WorkItemRuleSet? GetEffectiveRuleSet(string? storedRuleSetJson);

        IEnumerable<WorkItem> Filter(IEnumerable<WorkItem> items, WorkItemRuleSet ruleSet);
    }
}
