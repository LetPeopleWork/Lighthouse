using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Application.Policies;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static Lighthouse.Backend.Tests.Architecture.RepositoryConditions.RepositoryConditionCallRule;

namespace Lighthouse.Backend.Tests.Architecture.RepositoryConditions
{
    /// <summary>
    /// The two demo backfill handlers, and the class that writes the demo blocked history for one of them, read the existing snapshots, work items and blocked spells through reads
    /// their repositories name, such as whether a team already has a snapshot for a day. Neither hands a
    /// repository a condition to run, so each query on a table has one owner: the repository of that table.
    /// </summary>
    [TestFixture]
    public class DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest
    {
        private static readonly HashSet<string> DemoBackfillHandlers =
        [
            typeof(DemoBlockedHistoryBackfillHandler).FullName!,
            typeof(DemoBlockedHistory).FullName!,
            typeof(DemoPercentilesBackfillHandler).FullName!,
        ];

        private static readonly HashSet<string> FilterTypes = ["System.Linq.Expressions.Expression`1", "System.Linq.IQueryable`1", "System.Action"];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        [OneTimeTearDown]
        public void DisposeModule()
        {
            if (ProductionModule.IsValueCreated)
            {
                ProductionModule.Value.Dispose();
            }
        }

        [Test]
        public void Neither_demo_backfill_handler_asks_a_repository_for_a_condition()
        {
            var calls = CallsIn(ProductionModule.Value, ConditionMembers.OfTheRepositories, IsADemoBackfillHandler);

            Assert.That(
                calls,
                Is.Empty,
                $"These demo backfill handlers still ask a repository for a condition: {string.Join("; ", calls)}. " +
                "A condition handed to a repository puts a query on its table outside the repository that owns the table, so the includes, order and tracking of that read have two owners. " +
                "Give the repository of the entity a read named for what the caller asks, declare it on the role port, and call that read instead; an existence read stays an Any in the database.");
        }

        [Test]
        public void Every_repository_member_the_demo_backfill_handlers_call_takes_and_returns_no_filter_or_query_type()
        {
            var membersCalled = RepositoryMembersCalledByTheScopedTypes();

            var exposed = membersCalled
                .Where(target => SignatureTypes(target).Any(IsFilterOrQueryType))
                .Select(target => target.FullName)
                .Distinct()
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    membersCalled,
                    Is.Not.Empty,
                    "The check saw no repository member called by the demo backfill handlers, so it cannot tell a clean signature from a scope that matches nothing. " +
                    "The scope must hold the two demo backfill handlers and the demo blocked history, and a repository member is any member declared on the generic repository contract, a type extending it or a repository class.");

                Assert.That(
                    exposed,
                    Is.Empty,
                    $"These repository members, called by the demo backfill handlers, still expose a filter or a query in their signature: {string.Join("; ", exposed)}. " +
                    "A filter or query type on a public member lets the caller decide how the table is read, which is the same ownership split a condition call makes. " +
                    "Declare a read named for what the caller asks that takes plain values and returns a materialised result, a single item, a flag or a scalar.");
            }
        }

        private static bool IsADemoBackfillHandler(TypeDefinition type) => DemoBackfillHandlers.Contains(type.FullName);

        private static List<MethodReference> RepositoryMembersCalledByTheScopedTypes()
            => [.. ProductionModule.Value.Types
                .Where(IsADemoBackfillHandler)
                .SelectMany(TypeAndItsNestedTypes)
                .SelectMany(type => type.Methods)
                .Where(method => method.HasBody)
                .SelectMany(method => method.Body.Instructions)
                .Where(instruction => instruction.OpCode.Code is Code.Call or Code.Callvirt or Code.Ldftn or Code.Ldvirtftn)
                .Select(instruction => instruction.Operand)
                .OfType<MethodReference>()
                .Where(target => IsRepositoryType(target.DeclaringType))];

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
            var members = ConditionMembers.OfTheRepositories;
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
