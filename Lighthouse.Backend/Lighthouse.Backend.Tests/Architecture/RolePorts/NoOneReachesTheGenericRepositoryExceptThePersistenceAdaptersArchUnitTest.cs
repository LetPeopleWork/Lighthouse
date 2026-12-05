using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture.RolePorts
{
    /// <summary>
    /// The generic repository contract belongs to the persistence layer. It is not public, so nothing outside the
    /// backend can name it; inside the backend only the composition root, the repository classes and the
    /// persistence adapters of a module hold it, so every other caller reads and writes through a port that names
    /// what it asks. The role ports themselves take and return no filter or query. The scan that judges who holds
    /// the contract reads the whole compiled assembly, so a type added later is judged too, and it is itself
    /// checked against made-up holders, one per way of holding the contract, and against the homes it must leave alone.
    /// </summary>
    [TestFixture]
    public class NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest
    {
        private const string EveryNamespace = "^";

        private static readonly Type[] RolePorts =
        [
            typeof(IWorkItemRepository),
            typeof(IWorkItemStateTransitionRepository),
            typeof(IFeatureStateTransitionRepository),
            typeof(IWorkItemBlockedTransitionRepository),
            typeof(IFeatureBlockedTransitionRepository),
            typeof(IFeatureRepository),
            typeof(IPortfolioRepository),
            typeof(IDeliveryRepository),
            typeof(IDeliveryMetricSnapshotRepository),
            typeof(IApiKeyRepository),
            typeof(IBlockedCountSnapshotRepository),
            typeof(IPercentilesOverTimeSnapshotRepository),
            typeof(IProcessBehaviorSnapshotRepository),
            typeof(IWithinSleSnapshotRepository),
        ];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Team).Assembly));

        private static readonly Lazy<ModuleDefinition> FixtureModule = new(() => IlDependencies.ReadModule(typeof(RolePortFixtures).Assembly));

        [Test]
        public void The_generic_repository_contract_is_not_public()
        {
            var contract = typeof(Team).Assembly.GetType(RolePortRule.GenericRepositoryContract);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    contract,
                    Is.Not.Null,
                    $"No type named {RolePortRule.GenericRepositoryContract} exists in the backend assembly. " +
                    "Every check here finds the contract by that name, so a renamed or moved contract would make them pass for nothing. " +
                    "Update the contract name in the role port rule to the contract's new full name.");
                Assert.That(
                    contract?.IsNotPublic,
                    Is.True,
                    $"{RolePortRule.GenericRepositoryContract} is public. " +
                    "A public contract can be named by any code that references the backend, and every service could ask for it instead of the port that names what it reads. " +
                    "Make the contract internal; the test assembly and the mocking library already see the backend's internals.");
            }
        }

        [Test]
        public void No_type_outside_the_composition_root_the_repository_classes_and_the_persistence_adapters_holds_the_generic_repository()
        {
            var holders = RolePortRule.HoldersOutsideTheHomes(
                ProductionModule.Value,
                EveryNamespace,
                RolePortRule.GenericRepositoryContract,
                RolePortRule.RepositoryBaseClass);

            Assert.That(
                holders,
                Is.Empty,
                $"These members reference the generic repository from outside its homes: {string.Join("; ", holders)}. " +
                "Only the composition root (Program and a module's registration class), the repository classes and a module's persistence adapters may hold the contract; any other holder can reach every member of it, whatever it needs. " +
                "Read and write through the role port or the published reader that names what the member asks for, and resolve that instead of the generic repository.");
        }

        [Test]
        public void No_public_member_of_a_public_type_names_the_generic_repository()
        {
            var members = RolePortRule.PublicMembersNaming(typeof(Team).Assembly, RolePortRule.GenericRepositoryContract);

            Assert.That(
                members,
                Is.Empty,
                $"These public members of public types name the generic repository in their signature: {string.Join("; ", members)}. " +
                "A public member that takes or returns the contract hands it to any caller, so the contract cannot stay inside the persistence layer. " +
                "Delete a member nobody calls, make an adapter that takes the contract internal, or take the role port instead.");
        }

        [Test]
        public void None_of_the_fourteen_role_ports_takes_or_returns_a_filter_or_a_query()
        {
            var exposed = RolePorts.SelectMany(RolePortRule.MembersTakingOrReturningAFilter).ToList();

            Assert.That(
                exposed,
                Is.Empty,
                $"These role port members take or return a filter or a query: {string.Join("; ", exposed)}. " +
                "A filter or query in a port signature lets the caller decide how the table is read, so the repository no longer owns its reads. " +
                "Declare reads named for what the caller asks, taking plain values and returning a materialised result.");
        }

        [Test]
        public void The_scan_names_every_way_a_type_can_hold_the_repository_with_its_member_and_leaves_the_homes_alone()
        {
            var holders = RolePortRule.HoldersOutsideTheHomes(
                FixtureModule.Value,
                RolePortFixtures.HolderFixturesNamespacePattern,
                RolePortFixtures.MirrorContract,
                RolePortFixtures.MirrorRepositoryBase);

            var namedTypes = RolePortFixtures.HoldersOutsideTheHomes.Concat(RolePortFixtures.Homes)
                .Select(type => type.FullName!)
                .Where(typeName => holders.Any(holder => holder.StartsWith($"{typeName}.", StringComparison.Ordinal)))
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    namedTypes,
                    Is.EquivalentTo(RolePortFixtures.HoldersOutsideTheHomes.Select(type => type.FullName)),
                    $"The scan named: {string.Join("; ", holders)}. " +
                    "Each made-up holder outside the homes holds the contract in one way (a field, a constructor parameter, a resolve inside a generic class, a generic helper parameter, a type beside a module registration), and the homes (a module registration, a persistence adapter, the repository base and a repository class) hold it legitimately, so the scan must name exactly the first and none of the second. " +
                    "Make the scan read every member of every type, compiler-made ones included, and exempt only Program, a module's registration class, the repository classes and a module's persistence adapters.");

                Assert.That(
                    holders,
                    Is.SupersetOf(RolePortFixtures.HoldingMembers),
                    $"The scan named: {string.Join("; ", holders)}. " +
                    "A failure that names only a type leaves the reader to search it for the reference; naming the field, constructor or method that holds the contract points at the line to change. " +
                    "Report each holder together with the member that references the contract.");
            }
        }
    }
}
