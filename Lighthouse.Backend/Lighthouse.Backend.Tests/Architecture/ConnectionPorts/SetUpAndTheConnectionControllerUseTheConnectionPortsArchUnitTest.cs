using System.Linq.Expressions;
using System.Reflection;
using System.Text.RegularExpressions;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Architecture.SmallTablePorts;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture.ConnectionPorts
{
    /// <summary>
    /// Organisation set-up and the single-connection controller read and write work tracking connections through
    /// the connection reader and the connection store, never through a repository. Both ports hand out answers
    /// only: nothing that can be composed into a query, and no delegate, crosses their public members.
    /// L2: no type of the set-up group depends on the connection repository, and the rule names a constructor
    /// parameter, a field and a generic argument inside a method body. L3: no public member of either port
    /// mentions a query, an expression or a delegate.
    /// </summary>
    [TestFixture]
    public class SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest
    {
        private const string ApiNamespace = @"^Lighthouse\.Backend\.API$";

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest).Assembly));

        [OneTimeTearDown]
        public void DisposeModules()
        {
            foreach (var module in new[] { ProductionModule, TestModule }.Where(module => module.IsValueCreated))
            {
                module.Value.Dispose();
            }
        }

        private static string OwnNamespace => $"^{Regex.Escape(typeof(SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest).Namespace!)}$";

        private static string[] TheThreeKindsOfCaller =>
        [
            FixtureName(nameof(ConstructorParameterDependent)),
            FixtureName(nameof(FieldDependent)),
            FixtureName(nameof(MethodBodyDependent)),
        ];

        /// <summary>L2: the set-up group holds no dependent of the connection repository.</summary>
        [Test]
        public void No_set_up_service_reads_or_writes_a_connection_through_a_repository()
        {
            var dependents = SmallTablePortsRule.TypesDependingOnRepository(ProductionModule.Value, SetUpApplicationNamespace(), typeof(WorkTrackingSystemConnection));

            Assert.That(
                dependents,
                Is.Empty,
                $"These Organisation set-up types still read or write connections through a repository: {string.Join(", ", dependents)}. " +
                "A repository hands every caller every member of the connection table, and a query to build on. " +
                "Make each type take the connection reader to read and the connection store to update, remove and save instead.");
        }

        /// <summary>L2: the single-connection controller holds no dependent of the connection repository.</summary>
        [Test]
        public void The_connection_controller_does_not_read_or_write_a_connection_through_a_repository()
        {
            var dependents = SmallTablePortsRule.TypesDependingOnRepository(ProductionModule.Value, ApiNamespace, typeof(WorkTrackingSystemConnection))
                .Where(type => type == typeof(WorkTrackingSystemConnectionController).FullName)
                .ToList();

            Assert.That(
                dependents,
                Is.Empty,
                $"The connection controller still reads or writes connections through a repository: {string.Join(", ", dependents)}. " +
                "A repository hands the controller every member of the connection table, and a query to build on. " +
                "Make it take the connection reader to look a connection up and the connection store to update, remove and save.");
        }

        /// <summary>L3: every public method of each port, read from metadata.</summary>
        [TestCase(UnitPorts.ConnectionReaderName)]
        [TestCase(UnitPorts.ConnectionStoreName)]
        public void A_connection_port_exists_and_hands_out_answers_and_no_query_or_delegate(string portName)
        {
            var port = UnitPorts.ConnectionPortType(portName);

            Assert.That(
                port,
                Is.Not.Null,
                $"WHAT: the port {portName} does not exist in the production assembly. WHY: set-up and the connection controller need a closed, named surface over connections instead of the repository. HOW: declare the interface in the Tracker integration contracts.");

            var methods = port!.GetMethods();
            var leaks = methods
                .SelectMany(method => TypesOnTheSignature(method).Where(IsQueryOrDelegate).Select(type => $"{method.Name} mentions {type.Name}"))
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(methods, Is.Not.Empty, $"WHAT: {port.Name} has no public member. WHY: a port that offers nothing leaves callers on the repository. HOW: declare the named reads and writes the callers use.");
                Assert.That(
                    leaks,
                    Is.Empty,
                    $"{port.Name} leaks what a caller could compose a query from or hand logic to: {string.Join(", ", leaks)}. " +
                    "A port with a condition or a query in its signature reopens every repository question, and a named member cannot. " +
                    "Replace each by a named member that returns the answer.");
            }
        }

        /// <summary>L2: the rule's own proof that it can name each way of depending, and leaves a bystander alone.</summary>
        [Test]
        public void The_rule_names_every_way_of_depending_on_the_connection_repository_and_leaves_other_tables_alone()
        {
            var named = SmallTablePortsRule.TypesDependingOnRepository(TestModule.Value, OwnNamespace, typeof(WorkTrackingSystemConnection));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    named,
                    Is.SupersetOf(TheThreeKindsOfCaller),
                    $"The rule named only {string.Join(", ", named)}. It must name a constructor parameter, a field and a generic argument inside a method body, or a type could keep reading connections through the repository unseen.");
                Assert.That(
                    named,
                    Does.Not.Contain(FixtureName(nameof(BystanderOfAnotherTable))),
                    "The rule named a caller of another table's repository. It must pair the repository with the connection table, or it would force a move that is not owed.");
            }
        }

        private static string SetUpApplicationNamespace() => $"^{Regex.Escape("Lighthouse.Backend.Modules.OrganisationSetup.Application")}(\\.|$)";

        private static string FixtureName(string typeName) => $"{typeof(SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest).FullName}+{typeName}";

        private static IEnumerable<Type> TypesOnTheSignature(MethodInfo method)
            => method.GetParameters().Select(parameter => parameter.ParameterType)
                .Append(method.ReturnType)
                .SelectMany(Unwrapped);

        private static IEnumerable<Type> Unwrapped(Type type)
        {
            if (type.HasElementType)
            {
                return Unwrapped(type.GetElementType()!);
            }

            return type.IsGenericType
                ? type.GetGenericArguments().SelectMany(Unwrapped).Prepend(type.GetGenericTypeDefinition())
                : [type];
        }

        private static bool IsQueryOrDelegate(Type type)
            => type == typeof(IQueryable)
                || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IQueryable<>))
                || typeof(Expression).IsAssignableFrom(type)
                || typeof(Delegate).IsAssignableFrom(type);

        internal sealed class ConstructorParameterDependent
        {
            public ConstructorParameterDependent(IRepository<WorkTrackingSystemConnection> connections)
            {
                ConnectionCount = connections.GetAll().Count();
            }

            public int ConnectionCount { get; }
        }

        internal sealed class FieldDependent
        {
            internal IRepository<WorkTrackingSystemConnection>? Connections;
        }

        internal sealed class MethodBodyDependent
        {
            public int CountConnections(IServiceProvider services) => services.GetRequiredService<IRepository<WorkTrackingSystemConnection>>().GetAll().Count();
        }

        internal sealed class BystanderOfAnotherTable
        {
            public int CountTeams(IServiceProvider services) => services.GetRequiredService<IRepository<Team>>().GetAll().Count();
        }
    }
}
