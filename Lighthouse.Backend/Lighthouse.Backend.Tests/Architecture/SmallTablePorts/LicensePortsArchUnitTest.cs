using System.Text.RegularExpressions;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.Architecture.SmallTablePorts.Controls;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture.SmallTablePorts
{
    /// <summary>
    /// The licence is read and written through a named store. Nothing in production outside the composition
    /// root and the persistence adapters may ask for the generic repository of that table, in a constructor, a
    /// field, or a generic argument in a method body, and the list of exceptions is empty.
    /// </summary>
    [TestFixture]
    public class LicensePortsArchUnitTest
    {
        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(LicensePortsArchUnitTest).Assembly));

        [OneTimeTearDown]
        public void DisposeModules()
        {
            foreach (var module in new[] { ProductionModule, TestModule }.Where(module => module.IsValueCreated))
            {
                module.Value.Dispose();
            }
        }

        [Test]
        public void No_caller_outside_the_composition_root_and_the_persistence_adapters_asks_for_the_licence_repository()
        {
            var callers = SmallTablePortsRule.TypesDependingOnRepository(ProductionModule.Value, typeof(LicenseInformation));

            Assert.That(
                callers,
                Is.Empty,
                $"These types still ask for the generic repository of the licence: {string.Join(", ", callers)}. " +
                "The licence is read and written through a named store with only the members a caller uses, and a repository held outside the persistence adapters lets a caller reach every member of the table. " +
                "Make each named type take the licence store instead, and register the adapter in the module.");
        }

        [Test]
        public void The_rule_asked_about_the_licence_leaves_callers_of_other_tables_alone()
        {
            var named = SmallTablePortsRule.TypesDependingOnRepository(
                TestModule.Value,
                $"^{Regex.Escape(SmallTablePortsFixtures.Namespace)}$",
                typeof(LicenseInformation));

            Assert.That(
                named,
                Is.Empty,
                $"The rule named callers of other tables when asked about the licence: {string.Join(", ", named)}. It must pair the repository with the asked table, so a bystander holding another table's repository is never reported.");
        }
    }
}
