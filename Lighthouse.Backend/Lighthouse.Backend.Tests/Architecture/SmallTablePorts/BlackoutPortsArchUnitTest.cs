using System.Text.RegularExpressions;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.Architecture.SmallTablePorts.Controls;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture.SmallTablePorts
{
    /// <summary>
    /// Blackout periods and recurring blackout rules are read and written through named stores. Nothing in
    /// production outside the composition root and the persistence adapters may ask for the generic
    /// repository of either table, in a constructor, a field, or a generic argument in a method body, and
    /// the list of exceptions is empty.
    /// </summary>
    [TestFixture]
    public class BlackoutPortsArchUnitTest
    {
        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(BlackoutPortsArchUnitTest).Assembly));

        [OneTimeTearDown]
        public void DisposeModules()
        {
            foreach (var module in new[] { ProductionModule, TestModule }.Where(module => module.IsValueCreated))
            {
                module.Value.Dispose();
            }
        }

        [Test]
        public void No_caller_outside_the_composition_root_and_the_persistence_adapters_asks_for_a_blackout_repository()
        {
            var callers = SmallTablePortsRule.TypesDependingOnRepository(ProductionModule.Value, typeof(BlackoutPeriod), typeof(RecurringBlackoutRule));

            Assert.That(
                callers,
                Is.Empty,
                $"These types still ask for the generic repositories of blackout periods and recurring blackout rules: {string.Join(", ", callers)}. " +
                "Blackout periods and recurring blackout rules are read and written through named stores with only the members a caller uses, and a repository held outside the persistence adapters lets a caller reach every member of the table. " +
                "Make each named type take the blackout period store or the recurring blackout rule store instead, and register the adapters in the module.");
        }

        [Test]
        public void The_rule_asked_about_blackouts_leaves_callers_of_other_tables_alone()
        {
            var named = SmallTablePortsRule.TypesDependingOnRepository(
                TestModule.Value,
                $"^{Regex.Escape(SmallTablePortsFixtures.Namespace)}$",
                typeof(BlackoutPeriod),
                typeof(RecurringBlackoutRule));

            Assert.That(
                named,
                Is.Empty,
                $"The rule named callers of other tables when asked about blackouts: {string.Join(", ", named)}. It must pair the repository with the asked table, so a bystander holding another table's repository is never reported.");
        }

        [Test]
        public void The_rule_names_a_caller_that_takes_holds_or_resolves_the_repository_of_a_blackout_table()
        {
            var named = SmallTablePortsRule.TypesDependingOnRepository(
                TestModule.Value,
                $"^{Regex.Escape(SmallTablePortsFixtures.Namespace)}$",
                typeof(SmallTablePortsFixtures.ControlTableRow));

            Assert.That(
                named,
                Is.SupersetOf(
                [
                    ControlName(nameof(SmallTablePortsFixtures.ConstructorParameterDependent)),
                    ControlName(nameof(SmallTablePortsFixtures.FieldDependent)),
                    ControlName(nameof(SmallTablePortsFixtures.MethodBodyDependent)),
                ]),
                $"The rule did not name every kind of caller it must see: {string.Join(", ", named)}. A rule that names nothing would let every blackout caller through. It must name a constructor parameter, a field and a generic argument in a method body.");
        }

        private static string ControlName(string typeName) => $"{typeof(SmallTablePortsFixtures).FullName}+{typeName}";
    }
}
