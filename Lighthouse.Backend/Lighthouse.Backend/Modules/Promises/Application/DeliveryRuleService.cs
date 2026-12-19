using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Modules.WorkItems.Application;

namespace Lighthouse.Backend.Modules.Promises.Application
{
    public class DeliveryRuleService : IDeliveryRuleService
    {
        private readonly IRuleEvaluator<Feature> ruleEvaluator;
        private readonly IRuleFieldProvider<Feature> fieldProvider;
        private readonly IFeatureRepository featureRepository;

        public DeliveryRuleService(IFeatureRepository featureRepository)
            : this(featureRepository, new RuleEvaluator<Feature>(), new FeatureFieldProvider())
        {
        }

        public DeliveryRuleService(IFeatureRepository featureRepository, IRuleEvaluator<Feature> ruleEvaluator, IRuleFieldProvider<Feature> fieldProvider)
        {
            this.featureRepository = featureRepository;
            this.ruleEvaluator = ruleEvaluator;
            this.fieldProvider = fieldProvider;
        }

        public WorkItemRuleSchema GetRuleSchema(WorkTrackingSystemConnection connection)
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

        public IEnumerable<Feature> GetMatchingFeaturesForRuleset(WorkItemRuleSet ruleSet, IEnumerable<Feature> features)
        {
            return ruleEvaluator.Match(ruleSet, features, fieldProvider);
        }

        /// <summary>
        /// Takes the narrowed collection rather than any list of Deliveries, so a Delivery that has
        /// been retired cannot reach the re-match loop by being passed to it.
        /// </summary>
        public void RecomputeRuleBasedDeliveries(Portfolio upperUnit, WorkTrackingSystemConnection connection, RecordableDeliveries deliveries)
        {
            var features = featureRepository.EveryFeatureOfPortfolio(upperUnit.Id);

            foreach (var delivery in deliveries.Where(d => d.SelectionMode == DeliverySelectionMode.RuleBased))
            {
                if (string.IsNullOrEmpty(delivery.RuleDefinitionJson))
                {
                    continue;
                }

                var stored = WorkItemRuleSetJson.Deserialize(delivery.RuleDefinitionJson);
                if (stored == null)
                {
                    continue;
                }

                // A condition naming a deleted additional field reads every feature's value as
                // empty, so a negated operator on it would match the whole upper unit.
                var ruleSet = AdditionalFieldRuleHealing.WithoutFieldsMissingFrom(stored, GetRuleSchema(connection));
                if (ruleSet.Conditions.Count == 0)
                {
                    continue;
                }

                var matching = GetMatchingFeaturesForRuleset(ruleSet, features);
                if (matching.Any())
                {
                    delivery.ReplaceFeatures(matching.Select(feature => feature.Id));
                }
            }
        }
    }
}
