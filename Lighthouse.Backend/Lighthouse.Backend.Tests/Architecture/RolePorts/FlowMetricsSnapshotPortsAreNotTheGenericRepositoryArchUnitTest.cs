using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.Tests.Architecture.RolePorts
{
    /// <summary>
    /// The four Flow metrics snapshot ports are role ports: each declares the members its callers use and
    /// inherits none of the generic repository contract, so a caller of one cannot reach a member the port
    /// never named, and the contract can stay private to the persistence layer. The rule that judges this is
    /// itself checked against ports that inherit the contract in each possible way and one that does not.
    /// </summary>
    [TestFixture]
    public class FlowMetricsSnapshotPortsAreNotTheGenericRepositoryArchUnitTest
    {
        private static readonly Type[] SnapshotPorts =
        [
            typeof(IBlockedCountSnapshotRepository),
            typeof(IPercentilesOverTimeSnapshotRepository),
            typeof(IProcessBehaviorSnapshotRepository),
            typeof(IWithinSleSnapshotRepository),
        ];

        [Test]
        public void No_flow_metrics_snapshot_port_inherits_the_generic_repository()
        {
            var inheriting = RolePortRule.NamesInheriting(SnapshotPorts);

            Assert.That(
                inheriting,
                Is.Empty,
                $"These Flow metrics snapshot ports still inherit the generic repository contract: {string.Join("; ", inheriting)}. " +
                "A port that inherits it offers every member of the contract, whatever its callers use, so the contract cannot be hidden from the code outside persistence. " +
                "Drop the base and declare on the port only the members its callers call, with the same signatures.");
        }

        [Test]
        public void The_rule_names_every_way_a_port_can_inherit_the_repository_and_leaves_a_clean_port_alone()
        {
            var namedAmongWays = RolePortRule.NamesInheriting(RolePortFixtures.WaysOfInheriting, RolePortFixtures.MirrorContract);
            var namedAmongClean = RolePortRule.NamesInheriting([RolePortFixtures.CleanPort], RolePortFixtures.MirrorContract);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    namedAmongWays,
                    Is.EquivalentTo(RolePortFixtures.WaysOfInheriting.Select(type => type.FullName)),
                    $"The rule named: {string.Join("; ", namedAmongWays)}. " +
                    "Each fixture port inherits the contract in one way (a direct base, a base through another interface, two bases, a generic constraint), so the rule must name all four, or a port could hide the contract the same way. " +
                    "Make the rule follow every interface and base a port has, and the constraints of its type parameters.");

                Assert.That(
                    namedAmongClean,
                    Is.Empty,
                    $"The rule named the clean port: {string.Join("; ", namedAmongClean)}. " +
                    "A port that declares its own members and inherits nothing is what the rule wants to see, so naming it would fail every correct port. " +
                    "Make the rule name a type only when it is assignable to the contract or constrains a parameter to it.");
            }
        }

        [Test]
        public void The_generic_repository_contract_the_rule_looks_for_still_exists_as_a_generic_interface()
        {
            var contract = typeof(IBlockedCountSnapshotRepository).Assembly.GetType(RolePortRule.GenericRepositoryContract);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    contract,
                    Is.Not.Null,
                    $"No type named {RolePortRule.GenericRepositoryContract} exists in the backend assembly. " +
                    "The rule matches the contract by name, so a renamed or moved contract would make every port look clean and the ratchet pass for nothing. " +
                    "Update the contract name in the rule to the contract's new full name.");
                Assert.That(
                    contract?.IsInterface,
                    Is.True,
                    $"{RolePortRule.GenericRepositoryContract} is no longer an interface. " +
                    "The rule recognises the contract as a constructed generic interface, so any other shape would never match a port. " +
                    "Teach the rule the contract's new shape.");
                Assert.That(
                    contract?.IsGenericTypeDefinition,
                    Is.True,
                    $"{RolePortRule.GenericRepositoryContract} is no longer a generic type. " +
                    "The rule recognises the contract as a constructed generic interface, so any other shape would never match a port. " +
                    "Teach the rule the contract's new shape.");
            }
        }

        [Test]
        public void The_rule_names_every_way_a_port_can_take_or_return_a_filter_or_a_query_and_leaves_a_clean_port_alone()
        {
            var namedAmongWays = RolePortFixtures.WaysOfExposingAFilter.SelectMany(RolePortRule.MembersTakingOrReturningAFilter).ToList();
            var namedAmongClean = RolePortRule.MembersTakingOrReturningAFilter(RolePortFixtures.CleanPort);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    namedAmongWays,
                    Is.EquivalentTo(RolePortFixtures.FilterMembers),
                    $"The rule named: {string.Join("; ", namedAmongWays)}. " +
                    "Each fixture port exposes a filter or a query in one way (a generic or plain or lambda expression, a queryable, a function, an action, a member of a base interface), so the rule must name all of them, or a port could hand its callers the filter the same way. " +
                    "Make the rule name every parameter or return type that is an expression, a queryable, a function or an action, however it is wrapped, and the members of every interface a port extends.");

                Assert.That(
                    namedAmongClean,
                    Is.Empty,
                    $"The rule named members of the clean port: {string.Join("; ", namedAmongClean)}. " +
                    "A port that takes and returns plain values is what the rule wants to see, so naming it would fail every correct port. " +
                    "Make the rule name a member only when its signature carries an expression, a queryable, a function or an action.");
            }
        }

        [Test]
        public void The_flow_metrics_snapshot_ports_take_and_return_no_filter_or_query()
        {
            var exposed = SnapshotPorts.SelectMany(RolePortRule.MembersTakingOrReturningAFilter).ToList();

            Assert.That(
                exposed,
                Is.Empty,
                $"These snapshot port members take or return a filter or a query: {string.Join("; ", exposed)}. " +
                "A filter or query in a port signature lets the caller decide how the table is read, so the repository no longer owns its reads. " +
                "Declare reads named for what the caller asks, taking plain values and returning a materialised result.");
        }
    }
}
