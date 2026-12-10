using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    public sealed class ForecastFilterRuleService(
        IRuleEvaluator<WorkItem> ruleEvaluator,
        IRuleFieldProvider<WorkItem> fieldProvider,
        ILicenseService licenseService)
        : IForecastFilterRuleService, IThroughputFilter
    {
        public WorkItemRuleSchema GetSchema(WorkTrackingSystemConnection connection)
        {
            var fields = fieldProvider.GetFixedFields().ToList();

            foreach (var additionalField in connection.AdditionalFieldDefinitions)
            {
                fields.Add(new WorkItemRuleFieldDefinition
                {
                    FieldKey = $"additionalField.{additionalField.Id}",
                    DisplayName = additionalField.DisplayName,
                    IsMultiValue = false
                });
            }

            return new WorkItemRuleSchema
            {
                Fields = fields,
                Operators = [.. RuleOperators.All],
                MaxRules = WorkItemRuleSet.MaxRules,
                MaxValueLength = WorkItemRuleSet.MaxValueLength
            };
        }

        public WorkItemRuleSet? GetEffectiveRuleSet(Team team) => GetEffectiveRuleSet(team.ForecastFilterRuleSetJson);

        public WorkItemRuleSet? GetEffectiveRuleSet(string? storedRuleSetJson)
        {
            if (!licenseService.CanUsePremiumFeatures())
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(storedRuleSetJson))
            {
                return null;
            }

            var ruleSet = WorkItemRuleSetJson.Deserialize(storedRuleSetJson);

            return ruleSet == null || ruleSet.Conditions.Count == 0 ? null : ruleSet;
        }

        public string? GetStoredRuleSetJsonForEditing(Team team, WorkTrackingSystemConnection? connection)
        {
            // Deliberately not routed through GetEffectiveRuleSet: that one answers "does this
            // filter apply", which is false on a free licence, and a downgraded tenant must still
            // see the rules it configured rather than an empty editor.
            var stored = WorkItemRuleSetJson.Deserialize(team.ForecastFilterRuleSetJson);
            if (stored == null)
            {
                return null;
            }

            var healed = connection == null
                ? stored
                : AdditionalFieldRuleHealing.WithoutFieldsMissingFrom(stored, GetSchema(connection));

            return healed.Conditions.Count == 0 ? null : WorkItemRuleSetJson.Serialize(healed);
        }

        public IEnumerable<WorkItem> Filter(IEnumerable<WorkItem> items, WorkItemRuleSet ruleSet)
        {
            var materialised = items.ToList();
            var matched = ruleEvaluator.Match(ruleSet, materialised, fieldProvider);
            return materialised.Except(matched, WorkItemReferenceIdComparer.Instance).ToList();
        }

        public bool ValidateRuleSet(WorkItemRuleSet ruleSet, WorkTrackingSystemConnection connection)
        {
            return ruleEvaluator.IsValid(ruleSet, GetSchema(connection));
        }

        private sealed class WorkItemReferenceIdComparer : IEqualityComparer<WorkItem>
        {
            internal static readonly WorkItemReferenceIdComparer Instance = new();

            public bool Equals(WorkItem? x, WorkItem? y)
            {
                if (ReferenceEquals(x, y))
                {
                    return true;
                }

                if (x is null || y is null)
                {
                    return false;
                }

                return string.Equals(x.ReferenceId, y.ReferenceId, StringComparison.Ordinal);
            }

            public int GetHashCode(WorkItem obj)
            {
                return obj.ReferenceId.GetHashCode(StringComparison.Ordinal);
            }
        }
    }
}
