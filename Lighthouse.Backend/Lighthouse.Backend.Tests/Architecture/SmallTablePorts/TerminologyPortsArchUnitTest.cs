using System.Text.RegularExpressions;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.Architecture.SmallTablePorts.Controls;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture.SmallTablePorts
{
    /// <summary>
    /// Terminology rows are read and written through a named store. Nothing in production outside the composition
    /// root and the persistence adapters may ask for the generic repository of that table, in a constructor, a
    /// field, or a generic argument in a method body, and the list of exceptions is empty.
    /// </summary>
    [TestFixture]
    public class TerminologyPortsArchUnitTest
    {
        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(TerminologyPortsArchUnitTest).Assembly));

        [OneTimeTearDown]
        public void DisposeModules()
        {
            foreach (var module in new[] { ProductionModule, TestModule }.Where(module => module.IsValueCreated))
            {
                module.Value.Dispose();
            }
        }

        [Test]
        public void No_caller_outside_the_composition_root_and_the_persistence_adapters_asks_for_the_terminology_repository()
        {
            var callers = SmallTablePortsRule.TypesDependingOnRepository(ProductionModule.Value, typeof(TerminologyEntry));

            Assert.That(
                callers,
                Is.Empty,
                $"These types still ask for the generic repository of terminology rows: {string.Join(", ", callers)}. " +
                "Terminology rows are read and written through a named store with only the members a caller uses, and a repository held outside the persistence adapters lets a caller read the whole table. " +
                "Make each named type take the terminology store instead, and register the adapter in the module.");
        }

        [Test]
        public void The_rule_asked_about_terminology_leaves_callers_of_other_tables_alone()
        {
            var named = SmallTablePortsRule.TypesDependingOnRepository(
                TestModule.Value,
                $"^{Regex.Escape(SmallTablePortsFixtures.Namespace)}$",
                typeof(TerminologyEntry));

            Assert.That(
                named,
                Is.Empty,
                $"The rule named callers of other tables when asked about terminology: {string.Join(", ", named)}. It must pair the repository with the asked table, so a bystander holding another table's repository is never reported.");
        }
    }
}
