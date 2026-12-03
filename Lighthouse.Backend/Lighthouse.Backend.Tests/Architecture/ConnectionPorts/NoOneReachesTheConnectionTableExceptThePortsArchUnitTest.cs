using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.Architecture.SmallTablePorts;
using Lighthouse.Backend.Tests.TestHelpers;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture.ConnectionPorts
{
    /// <summary>
    /// Over the whole production assembly, only the start-up code and the persistence adapters hold the generic
    /// repository of work tracking connections. Every other type reads connections through the connection reader and
    /// writes them through the connection store, so nothing can reach the connection table with a query of its own.
    /// The allow-list beyond those two homes is empty.
    /// </summary>
    [TestFixture]
    public class NoOneReachesTheConnectionTableExceptThePortsArchUnitTest
    {
        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(NoOneReachesTheConnectionTableExceptThePortsArchUnitTest).Assembly));

        [OneTimeTearDown]
        public void DisposeModules()
        {
            foreach (var module in new[] { ProductionModule, TestModule }.Where(module => module.IsValueCreated))
            {
                module.Value.Dispose();
            }
        }

        [Test]
        public void No_production_type_outside_start_up_and_the_persistence_adapters_reaches_connections_through_a_repository()
        {
            var dependents = SmallTablePortsRule.TypesDependingOnRepository(ProductionModule.Value, typeof(WorkTrackingSystemConnection));

            Assert.That(
                dependents,
                Is.Empty,
                $"WHAT: these production types still read or write connections through the generic repository: {string.Join(", ", dependents)}. " +
                "WHY: a repository hands every caller every member of the connection table and a query to build on, so a new caller can reach the table in a way no one chose. " +
                "HOW: take the connection reader to read and the connection store to add, update, remove and save instead; only start-up and the persistence adapters keep the repository.");
        }

        [Test]
        public void The_scan_over_every_namespace_names_each_way_of_depending_and_leaves_other_tables_alone()
        {
            var named = SmallTablePortsRule.TypesDependingOnRepository(TestModule.Value, typeof(WorkTrackingSystemConnection));
            var viaConstructor = typeof(SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest.ConstructorParameterDependent).FullName!;
            var viaField = typeof(SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest.FieldDependent).FullName!;
            var viaMethodBody = typeof(SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest.MethodBodyDependent).FullName!;
            var bystander = typeof(SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest.BystanderOfAnotherTable).FullName!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    named,
                    Is.SupersetOf(new[] { viaConstructor, viaField, viaMethodBody }),
                    $"WHAT: the scan without a namespace limit missed one way of depending (it named {named.Count} types). WHY: a guard that sees only some namespaces lets a type in another namespace keep reading connections through the repository. HOW: scan every namespace of the assembly, and every kind of reference.");
                Assert.That(
                    named,
                    Does.Not.Contain(bystander),
                    "WHAT: the scan named a type that only holds another table's repository. WHY: it would force a move that is not owed. HOW: pair the repository with the connection table.");
            }
        }
    }
}
