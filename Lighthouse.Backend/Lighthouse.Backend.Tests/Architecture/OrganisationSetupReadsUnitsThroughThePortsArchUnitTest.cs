using System.Linq.Expressions;
using System.Reflection;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Models;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// Organisation set-up and the connection delete read and write Teams and Portfolios through the unit reader
    /// and the unit store, never through a repository. Both ports hand out answers only: nothing that can be
    /// composed into a query, and no delegate, crosses their public members.
    /// </summary>
    [TestFixture]
    public class OrganisationSetupReadsUnitsThroughThePortsArchUnitTest
    {
        private const string ApiNamespace = @"^Lighthouse\.Backend\.API$";

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(UnitRepositoryRecognition).Assembly));

        [OneTimeTearDown]
        public void DisposeModules()
        {
            foreach (var module in new[] { ProductionModule, TestModule }.Where(module => module.IsValueCreated))
            {
                module.Value.Dispose();
            }
        }

        [Test]
        public void No_set_up_service_and_not_the_connection_controller_reads_or_writes_a_team_or_portfolio_through_a_repository()
        {
            var dependents = UnitRepositoryRecognition.DependentsIn(ProductionModule.Value, SetUpApplicationNamespace())
                .Concat(UnitRepositoryRecognition.DependentsIn(ProductionModule.Value, ApiNamespace).Where(type => type.EndsWith(".WorkTrackingSystemConnectionController", StringComparison.Ordinal)))
                .ToList();

            Assert.That(
                dependents,
                Is.Empty,
                $"These types still read or write Teams or Portfolios through a repository: {string.Join(", ", dependents)}. " +
                "A repository hands every caller every member of the Team and Portfolio tables, and a query to build on. " +
                "Make each type take the unit reader to read and the unit store to add, remove and save instead.");
        }

        [TestCase("IUnitReader")]
        [TestCase("IUnitStore")]
        public void A_unit_port_hands_out_answers_and_no_query_or_delegate(string portName)
        {
            var port = typeof(Team).Assembly.GetTypes().SingleOrDefault(type => type.Name == portName && type.Namespace?.EndsWith(".OrganisationSetup.Contracts", StringComparison.Ordinal) == true);

            Assert.That(
                port,
                Is.Not.Null.And.Property(nameof(Type.IsInterface)).True,
                $"There is no interface {portName} in the Organisation set-up contracts. Organisation set-up and every later reader of Teams and Portfolios need one narrow port to take instead of a repository: add it to the Organisation set-up contracts.");

            var leaks = port!.GetMethods()
                .SelectMany(method => TypesOnTheSignature(method).Where(IsQueryOrDelegate).Select(type => $"{method.Name} mentions {type.Name}"))
                .ToList();

            Assert.That(
                leaks,
                Is.Empty,
                $"{portName} leaks what a caller could compose a query from or hand logic to: {string.Join(", ", leaks)}. " +
                "A port with a condition or a query in its signature reopens every repository question, and a named member cannot. " +
                "Replace each by a named member that returns the answer.");
        }

        [Test]
        public void The_rule_names_every_way_of_depending_on_a_unit_repository_and_leaves_the_narrowed_reads_and_other_tables_alone()
        {
            var named = UnitRepositoryRecognition.DependentsIn(TestModule.Value, UnitRepositoryRecognition.ControlsNamespacePattern);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    named,
                    Is.SupersetOf(UnitRepositoryRecognition.Controls.ThatDepend),
                    $"The rule named only {string.Join(", ", named)}. It must name a constructor parameter, a generic argument, the concrete repository and a call to a member the portfolio repository inherits, or a type could keep reading Portfolios through the repository unseen.");
                Assert.That(
                    named.Intersect(UnitRepositoryRecognition.Controls.ThatDoNot),
                    Is.Empty,
                    $"The rule named {string.Join(", ", named.Intersect(UnitRepositoryRecognition.Controls.ThatDoNot))}. A caller of only the portfolio repository's own named reads, or of another table's repository, is not a unit reader, and naming it would force a move that is not owed.");
            }
        }

        private static string SetUpApplicationNamespace() => $"^{Regex.Escape("Lighthouse.Backend.Modules.OrganisationSetup.Application")}(\\.|$)";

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
    }
}
