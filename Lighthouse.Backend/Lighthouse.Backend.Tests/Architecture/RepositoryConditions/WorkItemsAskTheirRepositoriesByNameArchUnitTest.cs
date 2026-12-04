using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.Architecture.RepositoryConditions.Controls;
using Mono.Cecil;
using static Lighthouse.Backend.Tests.Architecture.RepositoryConditions.RepositoryConditionCallRule;

namespace Lighthouse.Backend.Tests.Architecture.RepositoryConditions
{
    /// <summary>
    /// The Work Items module reads its work items, features and transitions through reads its repositories name,
    /// such as the work items of a team or the open blocked spell of a work item. None of its application types
    /// hands a repository a condition to run, so each query on a table has one owner: the repository of that table.
    /// </summary>
    [TestFixture]
    public class WorkItemsAskTheirRepositoriesByNameArchUnitTest
    {
        private const string WorkItemsApplication = "Lighthouse.Backend.Modules.WorkItems.Application";

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(WorkItemsAskTheirRepositoriesByNameArchUnitTest).Assembly));

        [OneTimeTearDown]
        public void DisposeModules()
        {
            foreach (var module in new[] { ProductionModule, TestModule }.Where(module => module.IsValueCreated))
            {
                module.Value.Dispose();
            }
        }

        [Test]
        public void No_work_items_application_type_asks_a_repository_for_a_condition()
        {
            var calls = CallsIn(ProductionModule.Value, ConditionMembers.OfTheRepositories, InNamespaceOrBelow(WorkItemsApplication));

            Assert.That(
                calls,
                Is.Empty,
                $"These Work Items application types still ask a repository for a condition: {string.Join("; ", calls)}. " +
                "A condition handed to a repository puts a query on its table outside the repository that owns the table, so the includes, order and tracking of that read have two owners. " +
                "Give the repository of the entity a read named for what the caller asks, declare it on the role port, and call that read instead.");
        }

        [Test]
        public void The_rule_names_every_way_a_caller_can_ask_a_repository_for_a_condition()
        {
            var calls = CallsInTheFixtures();

            Assert.That(
                calls,
                Is.SupersetOf(RepositoryConditionCallFixtures.WaysOfAsking),
                $"The rule missed a way of asking a repository for a condition; it named only: {string.Join("; ", calls)}. " +
                "A way the rule cannot see lets a caller keep asking for a condition while the check stays green. " +
                "It must see a call on a role port, on the generic contract, inside a lambda, inside an async method, on a resolved service, a method group on the contract or on a repository class, and a call on a repository class.");
        }

        [Test]
        public void The_rule_leaves_other_members_look_alikes_and_the_repositories_themselves_alone()
        {
            var namedBystanders = CallsInTheFixtures()
                .Select(call => call.TypeName)
                .Intersect(RepositoryConditionCallFixtures.Bystanders, StringComparer.Ordinal)
                .ToList();

            Assert.That(
                namedBystanders,
                Is.Empty,
                $"The rule named a type that does not ask a repository for a condition: {string.Join("; ", namedBystanders)}. " +
                "Reporting a bystander would push a caller of another member, of a look-alike type, or the repository that owns the table, to change code that keeps the law. " +
                "It must match only the condition members, by name, declaring type and condition parameter, and must let the repository base class and its subclasses ask.");
        }

        private static IReadOnlyList<ConditionCall> CallsInTheFixtures()
            => CallsIn(TestModule.Value, RepositoryConditionCallFixtures.Members, InNamespaceOrBelow(RepositoryConditionCallFixtures.Namespace));
    }
}
