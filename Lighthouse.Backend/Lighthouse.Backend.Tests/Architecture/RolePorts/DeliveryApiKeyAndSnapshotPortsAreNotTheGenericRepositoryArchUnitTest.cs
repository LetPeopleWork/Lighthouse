using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Tests.Architecture.RolePorts
{
    /// <summary>
    /// The Delivery, delivery metric snapshot and API key ports are role ports: each declares the members its
    /// callers use and inherits none of the generic repository contract, so a caller cannot reach a member the
    /// port never named, and the contract can stay private to the persistence layer.
    /// The rule that judges this is checked by its own fixtures elsewhere.
    /// </summary>
    [TestFixture]
    public class DeliveryApiKeyAndSnapshotPortsAreNotTheGenericRepositoryArchUnitTest
    {
        private static readonly Type[] DeliveryApiKeyAndSnapshotPorts =
        [
            typeof(IDeliveryRepository),
            typeof(IDeliveryMetricSnapshotRepository),
            typeof(IApiKeyRepository),
        ];

        [Test]
        public void None_of_the_delivery_snapshot_and_api_key_ports_inherits_the_generic_repository()
        {
            var inheriting = RolePortRule.NamesInheriting(DeliveryApiKeyAndSnapshotPorts);

            Assert.That(
                inheriting,
                Is.Empty,
                $"These ports still inherit the generic repository contract: {string.Join("; ", inheriting)}. " +
                "A port that inherits it offers every member of the contract, whatever its callers use, so the contract cannot be hidden from the code outside persistence. " +
                "Drop the base and declare on the port only the members its callers call, with the same signatures.");
        }

        [Test]
        public void The_delivery_snapshot_and_api_key_ports_take_and_return_no_filter_or_query()
        {
            var exposed = DeliveryApiKeyAndSnapshotPorts.SelectMany(RolePortRule.MembersTakingOrReturningAFilter).ToList();

            Assert.That(
                exposed,
                Is.Empty,
                $"These Delivery, snapshot and API key port members take or return a filter or a query: {string.Join("; ", exposed)}. " +
                "A filter or query in a port signature lets the caller decide how the table is read, so the repository no longer owns its reads. " +
                "Declare reads named for what the caller asks, taking plain values and returning a materialised result.");
        }
    }
}
