using System.Text.RegularExpressions;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Tests.Architecture.SmallTablePorts.Controls;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture.SmallTablePorts
{
    /// <summary>
    /// Optional features are read and written through named ports. Nothing in production outside the composition
    /// root and the persistence adapters may ask for the generic repository of that table, in a constructor, a
    /// field, or a generic argument in a method body, and the list of exceptions is empty. The rule is shown to be
    /// able to fail on made-up callers before it is trusted on the real code.
    /// </summary>
    [TestFixture]
    public class OptionalFeaturePortsArchUnitTest
    {
        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(OptionalFeaturePortsArchUnitTest).Assembly));

        [OneTimeTearDown]
        public void DisposeModules()
        {
            foreach (var module in new[] { ProductionModule, TestModule }.Where(module => module.IsValueCreated))
            {
                module.Value.Dispose();
            }
        }

        [Test]
        public void No_caller_outside_the_composition_root_and_the_persistence_adapters_asks_for_the_optional_feature_repository()
        {
            var callers = SmallTablePortsRule.TypesDependingOnRepository(ProductionModule.Value, typeof(OptionalFeature));

            Assert.That(
                callers,
                Is.Empty,
                $"These types still ask for the generic repository of optional features: {string.Join(", ", callers)}. " +
                "Optional features are read and written through named ports with only the members a caller uses, and a repository held outside the persistence adapters lets a caller read the whole table. " +
                "Make each named type take the optional feature reader or store instead, and register the adapters in the module.");
        }

        [Test]
        public void The_rule_names_a_caller_that_takes_the_repository_as_a_constructor_parameter()
        {
            Assert.That(NamedInTheControls(), Does.Contain(ControlName(nameof(SmallTablePortsFixtures.ConstructorParameterDependent))));
        }

        [Test]
        public void The_rule_names_a_caller_that_holds_the_repository_in_a_field()
        {
            Assert.That(NamedInTheControls(), Does.Contain(ControlName(nameof(SmallTablePortsFixtures.FieldDependent))));
        }

        [Test]
        public void The_rule_names_a_caller_that_resolves_the_repository_inside_a_method_body()
        {
            Assert.That(NamedInTheControls(), Does.Contain(ControlName(nameof(SmallTablePortsFixtures.MethodBodyDependent))));
        }

        [Test]
        public void The_rule_leaves_a_caller_of_another_tables_repository_alone()
        {
            Assert.That(NamedInTheControls(), Does.Not.Contain(ControlName(nameof(SmallTablePortsFixtures.OtherTableDependent))));
        }

        [TestCase("Lighthouse.Backend", "Program", true)]
        [TestCase("Lighthouse.Backend.Services.Implementation.Repositories", "OptionalFeatureRepository", true)]
        [TestCase("Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence", "OptionalFeatureReader", true)]
        [TestCase("Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures", "DefaultOptionalFeatureApplier", false)]
        [TestCase("Lighthouse.Backend.API", "OptionalFeaturesController", false)]
        [TestCase("Lighthouse.Backend.Platform.UsageData", "UsageDataGate", false)]
        public void Only_the_composition_root_and_the_persistence_adapters_may_hold_a_repository(string namespaceName, string typeName, bool allowed)
        {
            Assert.That(SmallTablePortsRule.IsAllowedHome(namespaceName, typeName), Is.EqualTo(allowed), $"{namespaceName}.{typeName}");
        }

        private static IReadOnlyList<string> NamedInTheControls()
            => SmallTablePortsRule.TypesDependingOnRepository(
                TestModule.Value,
                $"^{Regex.Escape(SmallTablePortsFixtures.Namespace)}$",
                typeof(SmallTablePortsFixtures.ControlTableRow));

        private static string ControlName(string typeName) => $"{typeof(SmallTablePortsFixtures).FullName}+{typeName}";
    }
}
