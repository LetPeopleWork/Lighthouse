using Lighthouse.Backend.Models.WorkItemRules;

namespace Lighthouse.Backend.Models
{
    /// <summary>The rules of a rule-based Delivery: always at least one condition, in the order given.</summary>
    public sealed class DeliveryRuleSet
    {
        private readonly string mode;
        private readonly List<WorkItemRuleCondition> conditions;

        private DeliveryRuleSet(string mode, List<WorkItemRuleCondition> conditions)
        {
            this.mode = mode;
            this.conditions = conditions;
        }

        /// <exception cref="InvalidValueException">There is no condition.</exception>
        public static DeliveryRuleSet Of(string? mode, IEnumerable<WorkItemRuleCondition>? conditions)
        {
            var kept = conditions?.ToList() ?? [];

            if (kept.Count == 0)
            {
                throw new InvalidValueException("At least one rule condition is required for rule-based selection");
            }

            return new DeliveryRuleSet(ModeFor(mode), kept);
        }

        /// <summary>Any letter case of "or" reads as or; everything else, including nothing, reads as and.</summary>
        public static string ModeFor(string? mode)
        {
            return string.Equals(mode, WorkItemRuleSet.ModeOr, StringComparison.OrdinalIgnoreCase)
                ? WorkItemRuleSet.ModeOr
                : WorkItemRuleSet.ModeAnd;
        }

        public WorkItemRuleSet ToWorkItemRuleSet()
        {
            return new WorkItemRuleSet
            {
                Version = WorkItemRuleSet.SchemaVersion,
                Mode = mode,
                Conditions = [.. conditions],
            };
        }
    }
}
