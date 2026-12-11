using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    public sealed class ForecastFilterRuleService(
        IRuleEvaluator<WorkItem> ruleEvaluator,
        IRuleFieldProvider<WorkItem> fieldProvider,
        ILicenseService licenseService,
        ILeafCapacityStore leafCapacityStore)
        : IForecastFilterRuleService, IThroughputFilter
    {
        private const string EmptyFilteredSampleWarning = "Filter excluded all throughput; showing unfiltered forecast";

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

        public string? GetStoredRuleSetJsonForEditing(string? storedRuleSetJson, WorkTrackingSystemConnection? connection)
        {
            // Deliberately not routed through GetEffectiveRuleSet: that one answers "does this
            // filter apply", which is false on a free licence, and a downgraded tenant must still
            // see the rules it configured rather than an empty editor.
            var stored = WorkItemRuleSetJson.Deserialize(storedRuleSetJson);
            if (stored == null)
            {
                return null;
            }

            var healed = connection == null
                ? stored
                : AdditionalFieldRuleHealing.WithoutFieldsMissingFrom(stored, GetSchema(connection));

            return healed.Conditions.Count == 0 ? null : WorkItemRuleSetJson.Serialize(healed);
        }

        public FilteredThroughput Filter(Throughput throughput, Team team, ThroughputFilterMode mode)
            => Filter(throughput, leafCapacityStore.ForTeam(UnitId.ForTeam(team.Id)).ForecastFilterRuleSetJson, mode);

        public FilteredThroughput Filter(Throughput throughput, string? storedRuleSetJson, ThroughputFilterMode mode)
        {
            if (mode == ThroughputFilterMode.SkipFilter || GetEffectiveRuleSet(storedRuleSetJson) is not { } ruleSet)
            {
                return new FilteredThroughput(throughput, false, null);
            }

            var finished = throughput.ItemsPerDay.SelectMany(items => items).OfType<WorkItem>().ToList();
            var kept = Filter(finished, ruleSet).ToList();

            return kept.Count == 0 && finished.Count > 0
                ? new FilteredThroughput(throughput, false, EmptyFilteredSampleWarning)
                : new FilteredThroughput(throughput.Keeping(kept), true, ExcludedSummaryOf(finished.Count - kept.Count));
        }

        private static string ExcludedSummaryOf(int excludedCount)
            => $"Excluded {excludedCount} work item{(excludedCount == 1 ? string.Empty : "s")} via team forecast filter";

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
