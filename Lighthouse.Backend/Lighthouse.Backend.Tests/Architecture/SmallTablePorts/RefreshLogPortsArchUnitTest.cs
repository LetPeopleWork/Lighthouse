using System.Text.RegularExpressions;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.Architecture.SmallTablePorts.Controls;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture.SmallTablePorts
{
    /// <summary>
    /// The refresh log is read and written through a named store. Nothing in production outside the composition
    /// root and the persistence adapters may ask for the generic repository of that table, in a constructor, a
    /// field, or a generic argument in a method body, and the list of exceptions is empty. The rule is shown to
    /// name each kind of caller of a made-up table and to leave a caller of another table alone.
    /// </summary>
    [TestFixture]
    public class RefreshLogPortsArchUnitTest
    {
        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(RefreshLogPortsArchUnitTest).Assembly));

        [OneTimeTearDown]
        public void DisposeModules()
        {
            foreach (var module in new[] { ProductionModule, TestModule }.Where(module => module.IsValueCreated))
            {
                module.Value.Dispose();
            }
        }

        private static string ControlNamespace => $"^{Regex.Escape(SmallTablePortsFixtures.Namespace)}$";

        private static string[] TheThreeKindsOfCaller =>
        [
            ControlName(nameof(SmallTablePortsFixtures.ConstructorParameterDependent)),
            ControlName(nameof(SmallTablePortsFixtures.FieldDependent)),
            ControlName(nameof(SmallTablePortsFixtures.MethodBodyDependent)),
        ];

        /// <summary>L7/F175: the production assembly names no dependent type.</summary>
        [Test]
        public void No_caller_outside_the_composition_root_and_the_persistence_adapters_asks_for_the_refresh_log_repository()
        {
            var callers = SmallTablePortsRule.TypesDependingOnRepository(ProductionModule.Value, typeof(RefreshLog));

            Assert.That(
                callers,
                Is.Empty,
                $"These types still ask for the generic repository of the refresh log: {string.Join(", ", callers)}. " +
                "The refresh log is read and written through a named store with only the members a caller uses, and a repository held outside the persistence adapters lets a caller reach every member of the table. " +
                "Make each named type take the refresh log store instead, and register the adapter in the module.");
        }

        /// <summary>L7/F176: asked about the refresh log, the rule leaves a bystander of another table alone.</summary>
        [Test]
        public void The_rule_asked_about_the_refresh_log_leaves_callers_of_other_tables_alone()
        {
            var named = SmallTablePortsRule.TypesDependingOnRepository(TestModule.Value, ControlNamespace, typeof(RefreshLog));

            Assert.That(
                named,
                Is.Empty,
                $"The rule named callers of other tables when asked about the refresh log: {string.Join(", ", named)}. It must pair the repository with the asked table, so a bystander holding another table's repository is never reported.");
        }

        /// <summary>L7/F177: constructor parameter, field and generic argument each name a made-up dependent.</summary>
        [Test]
        public void The_rule_names_a_caller_that_takes_holds_or_resolves_the_repository_of_a_table_it_is_asked_about()
        {
            var named = SmallTablePortsRule.TypesDependingOnRepository(TestModule.Value, ControlNamespace, typeof(SmallTablePortsFixtures.ControlTableRow));

            Assert.That(
                named,
                Is.SupersetOf(TheThreeKindsOfCaller),
                $"The rule did not name every kind of caller it must see: {string.Join(", ", named)}. A rule that names nothing would let every refresh log caller through. It must name a constructor parameter, a field and a generic argument in a method body.");
        }

        private static string ControlName(string typeName) => $"{typeof(SmallTablePortsFixtures).FullName}+{typeName}";
    }
}
