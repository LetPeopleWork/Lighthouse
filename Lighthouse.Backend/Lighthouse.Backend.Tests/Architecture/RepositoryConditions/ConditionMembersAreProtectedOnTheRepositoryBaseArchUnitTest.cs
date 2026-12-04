using System.Linq.Expressions;
using System.Reflection;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static Lighthouse.Backend.Tests.Architecture.RepositoryConditions.RepositoryConditionCallRule;

namespace Lighthouse.Backend.Tests.Architecture.RepositoryConditions
{
    /// <summary>
    /// Only a repository may hand its own table a condition to run. The three condition members are protected on the
    /// repository base class, no repository contract or role port declares one, and no repository class exposes one
    /// publicly, so code outside a repository cannot even compile a call to them; it asks a read the repository names,
    /// as the unit reader does for the teams and portfolios stored on a connection.
    /// The members are found by name and by their condition parameter, never through a compiled reference, because
    /// such a reference stops compiling once the members are protected.
    /// </summary>
    [TestFixture]
    public class ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest
    {
        private const BindingFlags DeclaredMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private static readonly HashSet<string> FilterTypes = ["System.Linq.Expressions.Expression`1", "System.Linq.IQueryable`1", "System.Action"];

        private static readonly Assembly ProductionAssembly = typeof(Team).Assembly;

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(ProductionAssembly));

        [OneTimeTearDown]
        public void DisposeModule()
        {
            if (ProductionModule.IsValueCreated)
            {
                ProductionModule.Value.Dispose();
            }
        }

        [Test]
        public void The_repository_base_class_keeps_each_condition_member_protected()
        {
            var conditionMembers = ConditionMembersDeclaredBy(typeof(RepositoryBase<>));

            var found = conditionMembers.Select(method => method.Name).Distinct().Order(StringComparer.Ordinal).ToList();
            var notProtected = conditionMembers.Where(method => !method.IsFamily).Select(Describe).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    found,
                    Is.EquivalentTo(ConditionMembers.OfTheRepositories.MemberNames),
                    $"The repository base class declares these condition members: {string.Join("; ", found)}. " +
                    "Every repository reads its own table through these members, so each must still be declared on the base class; without them this check would see nothing to judge. " +
                    "Keep the members that take a condition on the repository base class and change only who may call them.");

                Assert.That(
                    notProtected,
                    Is.Empty,
                    $"These condition members of the repository base class are not protected: {string.Join("; ", notProtected)}. " +
                    "A condition member anyone can call lets code outside a repository put a query on a table, so the includes, order and tracking of that read get a second owner. " +
                    "Make each of them protected, so only the repository classes can ask, and give callers a read named for what they ask.");
            }
        }

        [Test]
        public void No_repository_contract_or_role_port_declares_a_condition_member()
        {
            var interfaces = ProductionAssembly.GetTypes().Where(type => type.IsInterface).ToList();

            var declared = interfaces
                .SelectMany(ConditionMembersDeclaredBy)
                .Select(Describe)
                .Order(StringComparer.Ordinal)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    interfaces,
                    Does.Contain(typeof(IRepository<>)),
                    "The check did not see the generic repository contract among the interfaces it read, so it cannot tell a clean contract from one it never looked at. " +
                    "It must read every interface of the production assembly.");

                Assert.That(
                    declared,
                    Is.Empty,
                    $"These interfaces still declare a condition member: {string.Join("; ", declared)}. " +
                    "A contract or role port that declares a condition member lets every holder of it hand the table a condition, whatever the repository base class allows. " +
                    "Remove the member from the interface and declare on the role port the named reads its callers use.");
            }
        }

        [Test]
        public void No_repository_class_exposes_a_condition_member_publicly()
        {
            var repositoryClasses = ProductionAssembly.GetTypes().Where(IsARepositoryClass).ToList();

            var exposed = repositoryClasses
                .SelectMany(ConditionMembersDeclaredBy)
                .Where(method => !method.IsFamily)
                .Select(Describe)
                .Order(StringComparer.Ordinal)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    repositoryClasses,
                    Is.Not.Empty,
                    "The check saw no class deriving from the repository base class, so it cannot tell a clean repository from a scope that matches nothing. " +
                    "It must read every class of the production assembly that derives from the repository base class.");

                Assert.That(
                    exposed,
                    Is.Empty,
                    $"These repository classes declare a condition member that is not protected: {string.Join("; ", exposed)}. " +
                    "A public override or a new public member with a condition reopens the door the base class closed, for every caller holding that repository class. " +
                    "Declare the override protected and give callers a read named for what they ask.");
            }
        }

        [Test]
        public void No_production_type_outside_a_repository_asks_a_repository_for_a_condition()
        {
            var calls = CallsIn(ProductionModule.Value, ConditionMembers.OfTheRepositories, _ => true);

            Assert.That(
                calls,
                Is.Empty,
                $"These production types still ask a repository for a condition: {string.Join("; ", calls)}. " +
                "A condition handed to a repository puts a query on its table outside the repository that owns the table, so the includes, order and tracking of that read have two owners. " +
                "Give the repository of the entity a read named for what the caller asks and call that read instead.");
        }

        [Test]
        public void Every_repository_member_the_unit_reader_calls_takes_and_returns_no_filter_or_query_type()
        {
            var membersCalled = RepositoryMembersCalledByTheUnitReader();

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
                    "The check saw no repository member called by the unit reader, so it cannot tell a clean signature from a scope that matches nothing. " +
                    "The scope must hold the unit reader, and a repository member is any member declared on the generic repository contract, a type extending it or a repository class.");

                Assert.That(
                    exposed,
                    Is.Empty,
                    $"These repository members, called by the unit reader, still expose a filter or a query in their signature: {string.Join("; ", exposed)}. " +
                    "A filter or query type on a public member lets the caller decide how the table is read, which is the same ownership split a condition call makes. " +
                    "Give the team and portfolio repositories reads named for what the unit reader asks that take plain values and return a materialised result, a single item, a flag or a scalar.");
            }
        }

        private static List<MethodInfo> ConditionMembersDeclaredBy(Type type)
            => [.. type.GetMethods(DeclaredMembers).Where(IsAConditionMember)];

        private static bool IsAConditionMember(MethodInfo method)
        {
            var parameters = method.GetParameters();

            return ConditionMembers.OfTheRepositories.MemberNames.Contains(method.Name, StringComparer.Ordinal)
                && parameters.Length == 1
                && parameters[0].ParameterType.IsGenericType
                && parameters[0].ParameterType.GetGenericTypeDefinition() == typeof(Expression<>);
        }

        private static bool IsARepositoryClass(Type type)
        {
            for (var current = type.BaseType; current is not null; current = current.BaseType)
            {
                if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(RepositoryBase<>))
                {
                    return true;
                }
            }

            return false;
        }

        private static string Describe(MethodInfo method)
            => $"{method.DeclaringType?.Name}.{method.Name} ({(method.IsPublic ? "public" : method.IsFamily ? "protected" : "neither public nor protected")})";

        private static List<MethodReference> RepositoryMembersCalledByTheUnitReader()
            => [.. ProductionModule.Value.Types
                .Where(type => type.FullName == typeof(UnitReader).FullName)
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
