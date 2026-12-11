using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Modules.Promises.Application;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Promises.Application
{
    [TestFixture]
    public class DeliveryRuleServiceTest
    {
        private static readonly NamedFeatures Features = new();

        private readonly List<Feature> arrangedFeatures = [];

        private void Hold(Portfolio portfolio, Feature feature)
        {
            feature.IsHeldBy(portfolio);
            arrangedFeatures.Add(feature);
        }

        private List<Feature> FeaturesHeldBy(Portfolio portfolio) => [.. arrangedFeatures.Where(feature => feature.Portfolios.Exists(owner => owner.Id == portfolio.Id))];

        private DeliveryRuleService subject;
        private Mock<IFeatureRepository> featureRepository;

        [SetUp]
        public void SetUp()
        {
            arrangedFeatures.Clear();

            featureRepository = new Mock<IFeatureRepository>();
            subject = new DeliveryRuleService(featureRepository.Object);
        }

        [Test]
        public void ValidateAndEvaluate_EmptyRuleSet_ReturnsError()
        {
            var ruleSet = new WorkItemRuleSet { Conditions = [] };
            var features = new List<Feature> { CreateFeature("Feature1") };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);
            
            Assert.That(result, Is.Empty);
        }

        [Test]
        public void ValidateAndEvaluate_TooManyRules_ReturnsError()
        {
            var conditions = Enumerable.Range(1, 21)
                .Select(_ => new WorkItemRuleCondition { FieldKey = "feature.type", Operator = "equals", Value = "Epic" })
                .ToList();
            var ruleSet = new WorkItemRuleSet { Conditions = conditions };
            var features = new List<Feature> { CreateFeature("Feature1") };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);
            
            Assert.That(result, Is.Empty);
        }

        [Test]
        public void ValidateAndEvaluate_ValueTooLong_ReturnsError()
        {
            var longValue = new string('x', 501);
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.type", Operator = "equals", Value = longValue }]
            };
            var features = new List<Feature> { CreateFeature("Feature1") };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void ValidateAndEvaluate_InvalidFieldKey_ReturnsError()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "invalid.field", Operator = "equals", Value = "test" }]
            };
            var features = new List<Feature> { CreateFeature("Feature1") };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void ValidateAndEvaluate_InvalidOperator_ReturnsError()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.type", Operator = "greaterThan", Value = "test" }]
            };
            var features = new List<Feature> { CreateFeature("Feature1") };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void ValidateAndEvaluate_TypeEquals_MatchesFeature()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.type", Operator = "equals", Value = "Epic" }]
            };
            var matchingFeature = CreateFeature("Feature1", type: "Epic");
            var nonMatchingFeature = CreateFeature("Feature2", type: "Story");
            var features = new List<Feature> { matchingFeature, nonMatchingFeature };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_TypeEquals_IsCaseInsensitive()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.type", Operator = "equals", Value = "EPIC" }]
            };
            var matchingFeature = CreateFeature("Feature1", type: "epic");
            var features = new List<Feature> { matchingFeature };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_StateEquals_MatchesFeature()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.state", Operator = "equals", Value = "Active" }]
            };
            var matchingFeature = CreateFeature("Feature1", state: "Active");
            var nonMatchingFeature = CreateFeature("Feature2", state: "Done");
            var features = new List<Feature> { matchingFeature, nonMatchingFeature };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_NameEquals_MatchesFeature()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.name", Operator = "equals", Value = "My Feature" }]
            };
            var matchingFeature = CreateFeature("My Feature");
            var nonMatchingFeature = CreateFeature("Other Feature");
            var features = new List<Feature> { matchingFeature, nonMatchingFeature };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_ReferenceIdEquals_MatchesFeature()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.referenceId", Operator = "equals", Value = "REF-123" }]
            };
            var matchingFeature = CreateFeature("Feature1", referenceId: "REF-123");
            var nonMatchingFeature = CreateFeature("Feature2", referenceId: "REF-456");
            var features = new List<Feature> { matchingFeature, nonMatchingFeature };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_ParentReferenceIdEquals_MatchesFeature()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.parentReferenceid", Operator = "equals", Value = "PARENT-1" }]
            };
            var matchingFeature = CreateFeature("Feature1", parentReferenceId: "PARENT-1");
            var nonMatchingFeature = CreateFeature("Feature2", parentReferenceId: "PARENT-2");
            var features = new List<Feature> { matchingFeature, nonMatchingFeature };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_TagsEquals_MatchesFeatureWithExactTag()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.tags", Operator = "equals", Value = "Priority" }]
            };
            var matchingFeature = CreateFeature("Feature1", tags: ["Priority", "Q1"]);
            var nonMatchingFeature = CreateFeature("Feature2", tags: ["Q2"]);
            var features = new List<Feature> { matchingFeature, nonMatchingFeature };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_TagsEquals_IsCaseInsensitive()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.tags", Operator = "equals", Value = "PRIORITY" }]
            };
            var matchingFeature = CreateFeature("Feature1", tags: ["priority"]);
            var features = new List<Feature> { matchingFeature };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_TagsContains_MatchesAnyTagWithSubstring()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.tags", Operator = "contains", Value = "Pri" }]
            };
            var matchingFeature = CreateFeature("Feature1", tags: ["Priority", "Q1"]);
            var nonMatchingFeature = CreateFeature("Feature2", tags: ["Q2"]);
            var features = new List<Feature> { matchingFeature, nonMatchingFeature };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_TagsNotEquals_MatchesFeatureWithoutTag()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.tags", Operator = "notEquals", Value = "Blocked" }]
            };
            var matchingFeature = CreateFeature("Feature1", tags: ["Priority"]);
            var nonMatchingFeature = CreateFeature("Feature2", tags: ["Blocked"]);
            var features = new List<Feature> { matchingFeature, nonMatchingFeature };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_TypeNotEquals_MatchesFeature()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.type", Operator = "notEquals", Value = "Bug" }]
            };
            var matchingFeature = CreateFeature("Feature1", type: "Epic");
            var nonMatchingFeature = CreateFeature("Feature2", type: "Bug");
            var features = new List<Feature> { matchingFeature, nonMatchingFeature };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_NameContains_MatchesFeature()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.name", Operator = "contains", Value = "Auth" }]
            };
            var matchingFeature = CreateFeature("Authentication Module");
            var nonMatchingFeature = CreateFeature("Payment Module");
            var features = new List<Feature> { matchingFeature, nonMatchingFeature };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_NameContains_IsCaseInsensitive()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.name", Operator = "contains", Value = "AUTH" }]
            };
            var matchingFeature = CreateFeature("authentication module");
            var features = new List<Feature> { matchingFeature };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_AdditionalFieldEquals_MatchesFeature()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "additionalField.42", Operator = "equals", Value = "High" }]
            };
            var matchingFeature = CreateFeature("Feature1", additionalFields: new Dictionary<int, string?> { { 42, "High" } });
            var nonMatchingFeature = CreateFeature("Feature2", additionalFields: new Dictionary<int, string?> { { 42, "Low" } });
            var features = new List<Feature> { matchingFeature, nonMatchingFeature };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_AdditionalFieldNull_TreatedAsEmptyString()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "additionalField.42", Operator = "equals", Value = "" }]
            };
            var matchingFeature = CreateFeature("Feature1", additionalFields: new Dictionary<int, string?> { { 42, null } });
            var nonMatchingFeature = CreateFeature("Feature2", additionalFields: new Dictionary<int, string?> { { 42, "Value" } });
            var features = new List<Feature> { matchingFeature, nonMatchingFeature };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_AdditionalFieldMissing_TreatedAsEmptyString()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "additionalField.42", Operator = "equals", Value = "" }]
            };
            var matchingFeature = CreateFeature("Feature1", additionalFields: new Dictionary<int, string?>());
            var nonMatchingFeature = CreateFeature("Feature2", additionalFields: new Dictionary<int, string?> { { 42, "Value" } });
            var features = new List<Feature> { matchingFeature, nonMatchingFeature };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_MultipleConditions_AppliesAndLogic()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions =
                [
                    new WorkItemRuleCondition { FieldKey = "feature.type", Operator = "equals", Value = "Epic" },
                    new WorkItemRuleCondition { FieldKey = "feature.state", Operator = "equals", Value = "Active" }
                ]
            };
            var matchingFeature = CreateFeature("Feature1", type: "Epic", state: "Active");
            var partialMatch1 = CreateFeature("Feature2", type: "Epic", state: "Done");
            var partialMatch2 = CreateFeature("Feature3", type: "Story", state: "Active");
            var features = new List<Feature> { matchingFeature, partialMatch1, partialMatch2 };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.ToList(), Has.Count.EqualTo(1));
                Assert.That(result, Does.Contain(matchingFeature));
            }
        }

        [Test]
        public void ValidateAndEvaluate_NoMatches_ReturnsValidWithEmptyList()
        {
            var ruleSet = new WorkItemRuleSet
            {
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.type", Operator = "equals", Value = "NonExistent" }]
            };
            var features = new List<Feature> { CreateFeature("Feature1", type: "Epic") };

            var result = subject.GetMatchingFeaturesForRuleset(ruleSet, features);

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void GetRuleSchema_ReturnsFixedFields()
        {
            var portfolio = CreatePortfolio();

            var schema = subject.GetRuleSchema(portfolio.StoredOn);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(schema.Fields, Has.Some.Matches<WorkItemRuleFieldDefinition>(f => f.FieldKey == "feature.type"));
                Assert.That(schema.Fields, Has.Some.Matches<WorkItemRuleFieldDefinition>(f => f.FieldKey == "feature.state"));
                Assert.That(schema.Fields, Has.Some.Matches<WorkItemRuleFieldDefinition>(f => f.FieldKey == "feature.name"));
                Assert.That(schema.Fields, Has.Some.Matches<WorkItemRuleFieldDefinition>(f => f.FieldKey == "feature.referenceid"));
                Assert.That(schema.Fields, Has.Some.Matches<WorkItemRuleFieldDefinition>(f => f.FieldKey == "feature.parentreferenceid"));
                Assert.That(schema.Fields, Has.Some.Matches<WorkItemRuleFieldDefinition>(f => f is { FieldKey: "feature.tags", IsMultiValue: true }));
            }
        }

        [Test]
        public void GetRuleSchema_ReturnsOperators()
        {
            var portfolio = CreatePortfolio();

            var schema = subject.GetRuleSchema(portfolio.StoredOn);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(schema.Operators, Does.Contain("equals"));
                Assert.That(schema.Operators, Does.Contain("notequals"));
                Assert.That(schema.Operators, Does.Contain("contains"));
                Assert.That(schema.Operators, Does.Contain("notcontains"));
                Assert.That(schema.Operators, Does.Contain("isempty"));
                Assert.That(schema.Operators, Does.Contain("isnotempty"));
            }
        }

        [Test]
        public void GetRuleSchema_ReturnsGuardrails()
        {
            var portfolio = CreatePortfolio();

            var schema = subject.GetRuleSchema(portfolio.StoredOn);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(schema.MaxRules, Is.EqualTo(20));
                Assert.That(schema.MaxValueLength, Is.EqualTo(500));
            }
        }

        [Test]
        public void GetRuleSchema_IncludesAdditionalFieldsFromConnection()
        {
            var portfolio = CreatePortfolioWithAdditionalFields(
                new AdditionalFieldDefinition { Id = 1, DisplayName = "Sprint" },
                new AdditionalFieldDefinition { Id = 2, DisplayName = "Priority" }
            );

            var schema = subject.GetRuleSchema(portfolio.StoredOn);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(schema.Fields, Has.Some.Matches<WorkItemRuleFieldDefinition>(f => f is { FieldKey: "additionalField.1", DisplayName: "Sprint" }));
                Assert.That(schema.Fields, Has.Some.Matches<WorkItemRuleFieldDefinition>(f => f is { FieldKey: "additionalField.2", DisplayName: "Priority" }));
            }
        }

        [Test]
        public void GetRuleSchema_AdditionalField_HoldsASingleValue()
        {
            var portfolio = CreatePortfolioWithAdditionalFields(new AdditionalFieldDefinition { Id = 1, DisplayName = "Sprint" });

            var schema = subject.GetRuleSchema(portfolio.StoredOn);

            var sprint = schema.Fields.Single(f => f.FieldKey == "additionalField.1");
            Assert.That(sprint.IsMultiValue, Is.False);
        }

        [TestCase("")]
        [TestCase("null")]
        public void RecomputeRuleBasedDeliveries_StoredRuleThatReadsAsNoRule_LeavesTheFeaturesAsTheyAre(string storedRule)
        {
            var portfolio = CreatePortfolio();
            Hold(portfolio, CreateFeature("Epic1", type: "Epic"));

            var delivery = new Delivery("Rule-Based", DateTime.UtcNow.AddDays(30), 1)
            {
                SelectionMode = DeliverySelectionMode.RuleBased,
                RuleDefinitionJson = storedRule,
                RuleSchemaVersion = 1
            };
            delivery.ReplaceFeatures([Features.IdOf("OriginalFeature")]);

            RecomputeReadingTheFeaturesOf(portfolio, new RecordableDeliveries([delivery]));

            Assert.That(Features.HeldBy(delivery), Is.EquivalentTo(["OriginalFeature"]));
        }

        [Test]
        public void RecomputeRuleBasedDeliveries_RuleNamingOnlyADeletedAdditionalField_LeavesTheFeaturesAsTheyAre()
        {
            var portfolio = CreatePortfolio();
            Hold(portfolio, CreateFeature("Epic1", type: "Epic"));
            Hold(portfolio, CreateFeature("Bug1", type: "Bug"));

            // Every Feature reads a deleted field as empty, so this condition alone would match the
            // whole Portfolio and replace the Delivery's Features with all of them.
            var ruleSet = new WorkItemRuleSet
            {
                Version = 1,
                Conditions = [new WorkItemRuleCondition { FieldKey = "additionalField.7", Operator = "notEquals", Value = "Sprint 3" }]
            };

            var delivery = new Delivery("Rule-Based", DateTime.UtcNow.AddDays(30), 1)
            {
                SelectionMode = DeliverySelectionMode.RuleBased,
                RuleDefinitionJson = System.Text.Json.JsonSerializer.Serialize(ruleSet),
                RuleSchemaVersion = 1
            };
            delivery.ReplaceFeatures([Features.IdOf("OriginalFeature")]);

            RecomputeReadingTheFeaturesOf(portfolio, new RecordableDeliveries([delivery]));

            Assert.That(Features.HeldBy(delivery), Is.EquivalentTo(["OriginalFeature"]));
        }

        private static Feature CreateFeature(
            string name,
            string type = "Feature",
            string state = "New",
            string referenceId = "",
            string parentReferenceId = "",
            List<string>? tags = null,
            Dictionary<int, string?>? additionalFields = null)
        {
            var feature = new Feature
            {
                Id = Features.IdOf(name),
                Name = name,
                Type = type,
                State = state,
                ReferenceId = referenceId,
                ParentReferenceId = parentReferenceId,
                Tags = tags ?? []
            };

            if (additionalFields == null)
            {
                return feature;
            }

            foreach (var kvp in additionalFields)
            {
                feature.AdditionalFieldValues[kvp.Key] = kvp.Value;
            }

            return feature;
        }

        private void RecomputeReadingTheFeaturesOf(Portfolio portfolio, RecordableDeliveries deliveries)
        {
            featureRepository.Setup(r => r.EveryFeatureOfPortfolio(portfolio.Id)).Returns(FeaturesHeldBy(portfolio).ToList());

            subject.RecomputeRuleBasedDeliveries(portfolio, portfolio.StoredOn, deliveries);
        }

        private static Portfolio CreatePortfolio()
        {
            var connection = new WorkTrackingSystemConnection();
            return new Portfolio
            {
                Name = "Test Portfolio",
                StoredOn = connection
            };
        }

        private static Portfolio CreatePortfolioWithAdditionalFields(params AdditionalFieldDefinition[] fields)
        {
            var connection = new WorkTrackingSystemConnection();
            foreach (var field in fields)
            {
                connection.AdditionalFieldDefinitions.Add(field);
            }
            return new Portfolio
            {
                Name = "Test Portfolio",
                StoredOn = connection
            };
        }

        [Test]
        public void RecomputeRuleBasedDeliveries_ManualDelivery_NotModified()
        {
            var portfolio = CreatePortfolio();
            Hold(portfolio, CreateFeature("Feature1", type: "Epic"));

            var delivery = new Delivery("Manual", DateTime.UtcNow.AddDays(30), 1)
            {
                SelectionMode = DeliverySelectionMode.Manual
            };
            delivery.ReplaceFeatures([Features.IdOf("OriginalFeature")]);

            RecomputeReadingTheFeaturesOf(portfolio, new RecordableDeliveries([delivery]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery.FeatureIds, Has.Count.EqualTo(1));
                Assert.That(Features.HeldBy(delivery)[0], Is.EqualTo("OriginalFeature"));
            }
        }

        [Test]
        public void RecomputeRuleBasedDeliveries_CamelCaseRuleDefinition_UpdatesFeatures()
        {
            var portfolio = CreatePortfolio();
            Hold(portfolio, CreateFeature("Epic1", type: "Epic"));
            Hold(portfolio, CreateFeature("Bug1", type: "Bug"));

            var delivery = new Delivery("Rule-Based", DateTime.UtcNow.AddDays(30), 1)
            {
                SelectionMode = DeliverySelectionMode.RuleBased,
                RuleDefinitionJson = "{\"version\":1,\"mode\":\"and\",\"conditions\":[{\"fieldKey\":\"feature.type\",\"operator\":\"equals\",\"value\":\"Epic\"}]}",
                RuleSchemaVersion = 1
            };

            RecomputeReadingTheFeaturesOf(portfolio, new RecordableDeliveries([delivery]));

            Assert.That(Features.HeldBy(delivery), Is.EquivalentTo(["Epic1"]));
        }

        [Test]
        public void RecomputeRuleBasedDeliveries_RuleBasedDelivery_UpdatesFeatures()
        {
            var portfolio = CreatePortfolio();
            Hold(portfolio, CreateFeature("Epic1", type: "Epic"));
            Hold(portfolio, CreateFeature("Bug1", type: "Bug"));
            Hold(portfolio, CreateFeature("Epic2", type: "Epic"));

            var ruleSet = new WorkItemRuleSet
            {
                Version = 1,
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.type", Operator = "equals", Value = "Epic" }]
            };

            var delivery = new Delivery("Rule-Based", DateTime.UtcNow.AddDays(30), 1)
            {
                SelectionMode = DeliverySelectionMode.RuleBased,
                RuleDefinitionJson = System.Text.Json.JsonSerializer.Serialize(ruleSet),
                RuleSchemaVersion = 1
            };

            RecomputeReadingTheFeaturesOf(portfolio, new RecordableDeliveries([delivery]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery.FeatureIds, Has.Count.EqualTo(2));
                Assert.That(Features.HeldBy(delivery), Is.EquivalentTo(["Epic1", "Epic2"]));
            }
        }

        [Test]
        public void RecomputeRuleBasedDeliveries_NullRuleDefinitionJson_Skipped()
        {
            var portfolio = CreatePortfolio();
            Hold(portfolio, CreateFeature("Feature1"));

            var delivery = new Delivery("Rule-Based", DateTime.UtcNow.AddDays(30), 1)
            {
                SelectionMode = DeliverySelectionMode.RuleBased,
                RuleDefinitionJson = null
            };

            RecomputeReadingTheFeaturesOf(portfolio, new RecordableDeliveries([delivery]));

            Assert.That(delivery.FeatureIds, Is.Empty);
        }

        [Test]
        public void RecomputeRuleBasedDeliveries_ClearsExistingFeatures()
        {
            var portfolio = CreatePortfolio();
            Hold(portfolio, CreateFeature("NewFeature", type: "Epic"));

            var ruleSet = new WorkItemRuleSet
            {
                Version = 1,
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.type", Operator = "equals", Value = "Epic" }]
            };

            var delivery = new Delivery("Rule-Based", DateTime.UtcNow.AddDays(30), 1)
            {
                SelectionMode = DeliverySelectionMode.RuleBased,
                RuleDefinitionJson = System.Text.Json.JsonSerializer.Serialize(ruleSet),
                RuleSchemaVersion = 1
            };
            delivery.ReplaceFeatures([Features.IdOf("OldFeature")]);

            RecomputeReadingTheFeaturesOf(portfolio, new RecordableDeliveries([delivery]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery.FeatureIds, Has.Count.EqualTo(1));
                Assert.That(Features.HeldBy(delivery)[0], Is.EqualTo("NewFeature"));
            }
        }

        [Test]
        public void RecomputeRuleBasedDeliveries_MultipleDeliveries_AllProcessed()
        {
            var portfolio = CreatePortfolio();
            Hold(portfolio, CreateFeature("Epic1", type: "Epic"));
            Hold(portfolio, CreateFeature("Bug1", type: "Bug"));

            var epicRule = new WorkItemRuleSet
            {
                Version = 1,
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.type", Operator = "equals", Value = "Epic" }]
            };
            var bugRule = new WorkItemRuleSet
            {
                Version = 1,
                Conditions = [new WorkItemRuleCondition { FieldKey = "feature.type", Operator = "equals", Value = "Bug" }]
            };

            var delivery1 = new Delivery("Epic Delivery", DateTime.UtcNow.AddDays(30), 1)
            {
                SelectionMode = DeliverySelectionMode.RuleBased,
                RuleDefinitionJson = System.Text.Json.JsonSerializer.Serialize(epicRule),
                RuleSchemaVersion = 1
            };
            var delivery2 = new Delivery("Bug Delivery", DateTime.UtcNow.AddDays(30), 1)
            {
                SelectionMode = DeliverySelectionMode.RuleBased,
                RuleDefinitionJson = System.Text.Json.JsonSerializer.Serialize(bugRule),
                RuleSchemaVersion = 1
            };

            RecomputeReadingTheFeaturesOf(portfolio, new RecordableDeliveries([delivery1, delivery2]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery1.FeatureIds, Has.Count.EqualTo(1));
                Assert.That(Features.HeldBy(delivery1)[0], Is.EqualTo("Epic1"));
                Assert.That(delivery2.FeatureIds, Has.Count.EqualTo(1));
                Assert.That(Features.HeldBy(delivery2)[0], Is.EqualTo("Bug1"));
            }
        }
    }
}
