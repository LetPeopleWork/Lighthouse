using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Modules.Refinement.Application
{
    /// <summary>Which of the given Work Items each of a Team's stage rules matches, judged by the rule engine every other rule uses.</summary>
    public sealed class StageRuleMatcher(
        IRuleEvaluator<WorkItem> ruleEvaluator,
        IRuleFieldProvider<WorkItem> fieldProvider,
        IForecastFilterRuleService forecastFilterRuleService,
        IRefinementSettingsStore refinementSettings)
    {
        /// <summary>
        /// The Team's own stage rules, judged against the fields its tracker still offers: a field that went away
        /// reads as empty on every Work Item, so a rule still naming it would match at random.
        /// </summary>
        public StageMatches MatchFor(Team team, WorkTrackingSystemConnection? connection, List<WorkItem> workItems)
            => Match(StageRuleHealing.HealedStageRulesOf(refinementSettings.Of(team.Id)?.StageRules, connection, forecastFilterRuleService), workItems);

        public StageMatches Match(StageRules? rules, List<WorkItem> workItems)
        {
            var ready = StageRules.RuleWithConditionsOrNull(rules?.Ready);
            var beingRefined = StageRules.RuleWithConditionsOrNull(rules?.BeingRefined);
            if (ready is null && beingRefined is null)
            {
                return StageMatches.NoStages;
            }

            return new StageMatches(true, MatchedBy(ready, workItems), MatchedBy(beingRefined, workItems));
        }

        private HashSet<WorkItem> MatchedBy(WorkItemRuleSet? rule, List<WorkItem> workItems)
            => rule is null
                ? new HashSet<WorkItem>(ReferenceEqualityComparer.Instance)
                : new HashSet<WorkItem>(ruleEvaluator.Match(rule, workItems, fieldProvider), ReferenceEqualityComparer.Instance);
    }
}
