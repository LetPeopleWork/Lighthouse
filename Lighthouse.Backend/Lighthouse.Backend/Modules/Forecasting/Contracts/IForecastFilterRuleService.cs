using System.Collections.Generic;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Contracts
{
    public interface IForecastFilterRuleService
    {
        WorkItemRuleSchema GetSchema(WorkTrackingSystemConnection connection);

        /// <summary>The rules that apply to the forecast, from the rules a Team's record holds.</summary>
        WorkItemRuleSet? GetEffectiveRuleSet(string? storedRuleSetJson);

        /// <summary>
        /// The stored filter as the settings screen should see it: conditions naming a field the
        /// connection no longer defines are dropped, so the editor never shows a row that would
        /// fail validation on the way back. Null when the team has no filter left to show.
        /// </summary>
        string? GetStoredRuleSetJsonForEditing(string? storedRuleSetJson, WorkTrackingSystemConnection? connection);

        /// <summary>
        /// The throughput without the Work Items the stored rules leave out. Rules that would leave out every Work Item
        /// are not applied, and the summary says so.
        /// </summary>
        FilteredThroughput Filter(Throughput throughput, string? storedRuleSetJson, ThroughputFilterMode mode);

        IEnumerable<WorkItem> Filter(IEnumerable<WorkItem> items, WorkItemRuleSet ruleSet);

        bool ValidateRuleSet(WorkItemRuleSet ruleSet, WorkTrackingSystemConnection connection);
    }
}
