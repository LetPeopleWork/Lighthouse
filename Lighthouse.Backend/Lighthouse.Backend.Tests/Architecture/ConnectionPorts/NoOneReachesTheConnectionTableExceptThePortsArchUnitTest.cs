using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture.ConnectionPorts
{
    /// <summary>
    /// Over the whole production assembly, only start-up, the connection adapters of Tracker integration and the one
    /// repository class of the connection table hold the generic repository of work tracking connections. Every other
    /// type, including a persistence adapter of another module, reads connections through the connection reader and
    /// writes them through the connection store, so nothing can reach the connection table with a query of its own.
    /// </summary>
    [TestFixture]
    public class NoOneReachesTheConnectionTableExceptThePortsArchUnitTest
    {
        private const string TheConnectionRepositoryClass = "Lighthouse.Backend.Services.Implementation.Repositories.WorkTrackingSystemConnectionRepository";

        private const string TheConnectionAdapters = "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Persistence";

        private static readonly string RepositoryContract = typeof(IRepository<>).FullName!;

        private static readonly string ConnectionTable = typeof(WorkTrackingSystemConnection).FullName!;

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
        public void No_production_type_outside_start_up_and_the_connection_adapters_reaches_connections_through_a_repository()
        {
            var dependents = TypesHoldingTheConnectionRepository(ProductionModule.Value);

            Assert.That(
                dependents,
                Is.Empty,
                $"WHAT: these production types still read or write connections through the generic repository: {string.Join(", ", dependents)}. " +
                "WHY: a repository hands every caller every member of the connection table and a query to build on, so a new caller can reach the table in a way no one chose. " +
                "HOW: take the connection reader to read and the connection store to add, update, remove and save instead; only start-up, the connection adapters of Tracker integration and the connection repository class keep the repository.");
        }

        [Test]
        public void The_scan_names_each_way_of_depending_in_any_namespace_including_another_modules_adapters_and_spares_the_allowed_homes()
        {
            var named = TypesHoldingTheConnectionRepository(TestModule.Value);

            string[] mustBeNamed =
            [
                typeof(SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest.ConstructorParameterDependent).FullName!,
                typeof(SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest.FieldDependent).FullName!,
                typeof(SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest.MethodBodyDependent).FullName!,
                typeof(global::Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence.HolderInAnotherModulesAdapter).FullName!,
                typeof(global::Lighthouse.Backend.Services.Implementation.Repositories.HolderBesideTheRepositoryClasses).FullName!,
            ];
            string[] mustBeSpared =
            [
                typeof(global::Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Persistence.HolderInTheConnectionAdapters).FullName!,
                typeof(SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest.BystanderOfAnotherTable).FullName!,
            ];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    named,
                    Is.SupersetOf(mustBeNamed),
                    $"WHAT: the scan missed a way or a place of depending (it named {string.Join(", ", named)}). WHY: a guard that lets another module's adapter, or one kind of reference, through lets a type keep reading connections through the repository. HOW: check every namespace and every kind of reference, and allow only start-up, the Tracker integration adapters and the connection repository class.");
                Assert.That(
                    named.Intersect(mustBeSpared),
                    Is.Empty,
                    "WHAT: the scan named an allowed home or a holder of another table's repository. WHY: the Tracker integration adapters must keep the repository, and another table's repository is not owed a move. HOW: allow exactly those homes and pair the repository with the connection table.");
            }
        }

        private static IReadOnlyList<string> TypesHoldingTheConnectionRepository(ModuleDefinition module)
            => [.. module.Types
                .Where(type => !IsAnAllowedHome(type))
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => ReferencedTypes(type).Any(NamesTheRepositoryOfTheConnectionTable))
                .Select(type => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+')))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)];

        private static bool IsAnAllowedHome(TypeDefinition outermost)
            => (outermost.Namespace == "Lighthouse.Backend" && outermost.Name == "Program")
                || outermost.Namespace == TheConnectionAdapters
                || outermost.FullName == TheConnectionRepositoryClass;

        private static bool NamesTheRepositoryOfTheConnectionTable(TypeReference type)
            => type switch
            {
                GenericInstanceType generic => (generic.ElementType.FullName == RepositoryContract
                        && generic.GenericArguments.Any(argument => argument.FullName.Replace('/', '+') == ConnectionTable))
                    || generic.GenericArguments.Any(NamesTheRepositoryOfTheConnectionTable),
                TypeSpecification wrapper => NamesTheRepositoryOfTheConnectionTable(wrapper.ElementType),
                _ => false,
            };

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];

        private static IEnumerable<TypeReference> ReferencedTypes(TypeDefinition type)
            => type.Interfaces.Select(implemented => implemented.InterfaceType)
                .Prepend(type.BaseType)
                .OfType<TypeReference>()
                .Concat(type.Fields.Select(field => field.FieldType))
                .Concat(type.Properties.Select(property => property.PropertyType))
                .Concat(type.Methods.SelectMany(TypesInMethod));

        private static IEnumerable<TypeReference> TypesInMethod(MethodDefinition method)
        {
            var declared = TypesInSignature(method);

            return method.HasBody
                ? declared
                    .Concat(method.Body.Variables.Select(variable => variable.VariableType))
                    .Concat(method.Body.Instructions.SelectMany(TypesInOperand))
                : declared;
        }

        private static IEnumerable<TypeReference> TypesInSignature(MethodReference method)
            => [method.ReturnType, .. method.Parameters.Select(parameter => parameter.ParameterType)];

        private static IEnumerable<TypeReference> TypesInOperand(Instruction instruction)
            => instruction.Operand switch
            {
                TypeReference type => [type],
                GenericInstanceMethod generic => [generic.DeclaringType, .. generic.GenericArguments, .. TypesInSignature(generic)],
                MethodReference method => [method.DeclaringType, .. TypesInSignature(method)],
                FieldReference field => [field.DeclaringType, field.FieldType],
                _ => [],
            };
    }
}

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    internal sealed class HolderInAnotherModulesAdapter(Lighthouse.Backend.Services.Interfaces.Repositories.IRepository<Lighthouse.Backend.Models.WorkTrackingSystemConnection> connections)
    {
        public int Count() => connections.GetAll().Count();
    }
}

namespace Lighthouse.Backend.Services.Implementation.Repositories
{
    internal sealed class HolderBesideTheRepositoryClasses(Lighthouse.Backend.Services.Interfaces.Repositories.IRepository<Lighthouse.Backend.Models.WorkTrackingSystemConnection> connections)
    {
        public int Count() => connections.GetAll().Count();
    }
}

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Persistence
{
    internal sealed class HolderInTheConnectionAdapters(Lighthouse.Backend.Services.Interfaces.Repositories.IRepository<Lighthouse.Backend.Models.WorkTrackingSystemConnection> connections)
    {
        public int Count() => connections.GetAll().Count();
    }
}
