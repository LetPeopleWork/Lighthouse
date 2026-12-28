using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;
using Lighthouse.Backend.Modules.Refinement.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static Lighthouse.Backend.Tests.Architecture.RepositoryConditions.RepositoryConditionCallRule;

namespace Lighthouse.Backend.Tests.Architecture.RepositoryConditions
{
    /// <summary>
    /// The refinement list, the write-back trigger, the write-back value calculator, the connection health check and the feature, team metrics and
    /// portfolio metrics controllers read through reads their repositories name, such as the work items of a team
    /// or the health verdict of a connection. None of them hands a repository a condition to run, so each query on
    /// a table has one owner: the repository of that table.
    /// </summary>
    [TestFixture]
    public class ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest
    {
        private static readonly HashSet<string> TypesThatReadByName =
        [
            typeof(RefinementList).FullName!,
            typeof(WriteBackTriggerService).FullName!,
            typeof(WriteBackValueCalculator).FullName!,
            typeof(ConnectionHealthQuery).FullName!,
            typeof(ConnectionHealthCheck).FullName!,
            typeof(StaleConnectionHealthPass).FullName!,
            typeof(FeaturesController).FullName!,
            typeof(TeamMetricsController).FullName!,
            typeof(PortfolioMetricsController).FullName!,
        ];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(FeaturesController).Assembly));

        private static readonly HashSet<string> FilterTypes = ["System.Linq.Expressions.Expression`1", "System.Linq.IQueryable`1", "System.Action"];

        [OneTimeTearDown]
        public void DisposeModule()
        {
            if (ProductionModule.IsValueCreated)
            {
                ProductionModule.Value.Dispose();
            }
        }

        [Test]
        public void No_reader_or_metrics_controller_asks_a_repository_for_a_condition()
        {
            var calls = CallsIn(ProductionModule.Value, ConditionMembers.OfTheRepositories, type => TypesThatReadByName.Contains(type.FullName));

            Assert.That(
                calls,
                Is.Empty,
                $"These types still ask a repository for a condition: {string.Join("; ", calls)}. " +
                "A condition handed to a repository puts a query on its table outside the repository that owns the table, so the includes, order and tracking of that read have two owners. " +
                "Give the repository of the entity a read named for what the caller asks, declare it on the role port, and call that read instead.");
        }

        [Test]
        public void Every_repository_member_these_types_call_takes_and_returns_no_filter_or_query_type()
        {
            var exposed = RepositoryMembersCalledBy(ProductionModule.Value)
                .Where(target => SignatureTypes(target).Any(IsFilterOrQueryType))
                .Select(target => target.FullName)
                .Distinct()
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();

            Assert.That(
                exposed,
                Is.Empty,
                $"These repository members, called by the six types, still expose a filter or a query in their signature: {string.Join("; ", exposed)}. " +
                "A filter or query type on a public member lets the caller decide how the table is read, which is the same ownership split a condition call makes. " +
                "Declare a read named for what the caller asks that takes plain values and returns a materialised result, a single item, a flag or a scalar.");
        }

        private static IEnumerable<MethodReference> RepositoryMembersCalledBy(ModuleDefinition module)
            => module.Types
                .Where(type => TypesThatReadByName.Contains(type.FullName))
                .SelectMany(TypeAndItsNestedTypes)
                .SelectMany(type => type.Methods)
                .Where(method => method.HasBody)
                .SelectMany(method => method.Body.Instructions)
                .Where(instruction => instruction.OpCode.Code is Code.Call or Code.Callvirt or Code.Ldftn or Code.Ldvirtftn)
                .Select(instruction => instruction.Operand)
                .OfType<MethodReference>()
                .Where(target => IsRepositoryType(target.DeclaringType));

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];

        private static bool IsRepositoryType(TypeReference declaringType)
        {
            var type = (declaringType is GenericInstanceType generic ? generic.ElementType : declaringType).Resolve();

            return type is not null && (IsOrDerivesFromTheRepositoryContract(type) || RolePortsOfTheRepositoryClasses.Value.Contains(type.FullName.Replace('/', '+')));
        }

        private static readonly Lazy<HashSet<string>> RolePortsOfTheRepositoryClasses = new(() =>
            [.. ProductionModule.Value.Types
                .SelectMany(TypeAndItsNestedTypes)
                .Where(type => !type.IsInterface && IsOrDerivesFromTheRepositoryContract(type))
                .SelectMany(ContractsOfTheClassAndItsBases)
                .Select(contract => contract.FullName.Replace('/', '+'))]);

        private static IEnumerable<TypeDefinition> ContractsOfTheClassAndItsBases(TypeDefinition type)
        {
            for (var current = type; current is not null; current = current.BaseType?.Resolve())
            {
                foreach (var contract in current.Interfaces.Select(implemented => implemented.InterfaceType.Resolve()).OfType<TypeDefinition>().SelectMany(ContractAndItsParents))
                {
                    yield return contract;
                }
            }
        }

        private static IEnumerable<TypeDefinition> ContractAndItsParents(TypeDefinition contract)
            => [contract, .. contract.Interfaces.Select(parent => parent.InterfaceType.Resolve()).OfType<TypeDefinition>().SelectMany(ContractAndItsParents)];

        private static bool IsOrDerivesFromTheRepositoryContract(TypeDefinition type)
        {
            var members = RepositoryConditionCallRule.ConditionMembers.OfTheRepositories;
            var name = type.FullName.Replace('/', '+');

            if (name == members.RepositoryContract || name == members.RepositoryBase)
            {
                return true;
            }

            var parents = type.Interfaces.Select(contract => contract.InterfaceType).Append(type.BaseType).OfType<TypeReference>();

            return parents.Any(parent => (parent is GenericInstanceType generic ? generic.ElementType : parent).Resolve() is { } resolved && IsOrDerivesFromTheRepositoryContract(resolved));
        }

        private static IEnumerable<TypeReference> SignatureTypes(MethodReference target)
            => target.Parameters.Select(parameter => parameter.ParameterType).Append(target.ReturnType);

        private static bool IsFilterOrQueryType(TypeReference type)
        {
            var element = type is GenericInstanceType generic ? generic.ElementType : type.GetElementType();
            var name = element.FullName;

            if (FilterTypes.Contains(name) || name.StartsWith("System.Func`", StringComparison.Ordinal) || name.StartsWith("System.Action`", StringComparison.Ordinal))
            {
                return true;
            }

            return type is GenericInstanceType instance && instance.GenericArguments.Any(IsFilterOrQueryType)
                || type is TypeSpecification specification && IsFilterOrQueryType(specification.ElementType);
        }
    }
}
