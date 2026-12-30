using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using System.Reflection;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    public class ConnectionInUseRefusalTest
    {
        private const string PolicyTypeName = "Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionInUsePolicy";

        private const string InUseText = "Cannot delete this connection because it is currently used by one or more teams or portfolios.";

        private const int KnownConnectionId = 12;

        private const int UnknownConnectionId = 99;

        private Mock<IConnectionStore> store;
        private Mock<IConnectionReader> reader;
        private Mock<IUnitReader> units;

        [SetUp]
        public void Setup()
        {
            store = new Mock<IConnectionStore>();
            reader = new Mock<IConnectionReader>();
            units = new Mock<IUnitReader>();

            reader.Setup(r => r.Exists(KnownConnectionId)).Returns(true);
            reader.Setup(r => r.Exists(UnknownConnectionId)).Returns(false);
        }

        [Test]
        public async Task Answer_not_found_without_asking_who_uses_it_when_the_connection_does_not_exist()
        {
            units.Setup(u => u.AnyOnConnection(It.IsAny<int>())).Returns(true);

            var result = await DeleteController().DeleteWorkTrackingSystemConnectionAsync(UnknownConnectionId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<NotFoundResult>(), "An unknown connection must be answered with not found, even if units would claim it; check that the connection exists before asking whether it is in use.");
                Assert.That(units.Invocations, Is.Empty, "Nobody may be asked who uses a connection that does not exist.");
                store.Verify(s => s.Remove(It.IsAny<int>()), Times.Never());
                store.Verify(s => s.SaveChanges(), Times.Never());
            }
        }

        [Test]
        public async Task Refuse_with_the_in_use_text_and_remove_nothing_when_a_team_or_portfolio_uses_the_connection()
        {
            units.Setup(u => u.AnyOnConnection(KnownConnectionId)).Returns(true);

            var result = await DeleteController().DeleteWorkTrackingSystemConnectionAsync(KnownConnectionId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<ConflictObjectResult>(), "A connection in use must be refused with a conflict.");
                Assert.That(((ConflictObjectResult)result).Value, Is.EqualTo(InUseText), "The refusal must carry exactly the in-use text, so the settings screen and the clients show the same words.");
                store.Verify(s => s.Remove(It.IsAny<int>()), Times.Never());
                store.Verify(s => s.SaveChanges(), Times.Never());
            }
        }

        [Test]
        public async Task Remove_the_connection_once_and_save_once_when_no_team_or_portfolio_uses_it()
        {
            units.Setup(u => u.AnyOnConnection(KnownConnectionId)).Returns(false);

            var result = await DeleteController().DeleteWorkTrackingSystemConnectionAsync(KnownConnectionId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.InstanceOf<OkResult>(), "A connection nobody uses must be deleted and answered with ok.");
                store.Verify(s => s.Remove(KnownConnectionId), Times.Once());
                store.Verify(s => s.SaveChanges(), Times.Once());
            }
        }

        [TestCase(true, InUseText)]
        [TestCase(false, null)]
        public void Give_the_in_use_text_only_when_units_use_the_connection(bool inUse, string? expectedRefusal)
        {
            units.Setup(u => u.AnyOnConnection(KnownConnectionId)).Returns(inUse);

            var refusal = AskThePolicy(KnownConnectionId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal, Is.EqualTo(expectedRefusal), "The policy must answer the in-use text exactly when a team or portfolio uses the connection, and nothing otherwise.");
                units.Verify(u => u.AnyOnConnection(KnownConnectionId), Times.Once());
            }
        }

        [Test]
        public void Hold_the_policy_in_the_removal_and_the_unit_reader_in_neither_the_removal_nor_the_controller()
        {
            var controllerTakes = ParameterTypesOf(typeof(WorkTrackingSystemConnectionController));
            var removalTakes = ParameterTypesOf(typeof(ConnectionRemoval));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(controllerTakes, Does.Contain(typeof(ConnectionRemoval)), "The delete controller must leave the delete to the removal, so that every way to delete a connection refuses alike.");
                Assert.That(removalTakes.Select(t => t.FullName), Does.Contain(PolicyTypeName), "The removal must take the connection-in-use policy; the delete rule has one owner.");
                Assert.That(controllerTakes.Concat(removalTakes), Does.Not.Contain(typeof(IUnitReader)), "Neither the delete controller nor the removal may read units itself; ask the policy instead.");
            }
        }

        private static List<Type> ParameterTypesOf(Type type)
            => [.. type.GetConstructors().Single().GetParameters().Select(parameter => parameter.ParameterType)];

        private WorkTrackingSystemConnectionController DeleteController()
            => ActivatorUtilities.CreateInstance<WorkTrackingSystemConnectionController>(Provider());

        private ServicesOverMocks Provider()
        {
            var chosen = new Dictionary<Type, object>
            {
                [typeof(IConnectionStore)] = store.Object,
                [typeof(IConnectionReader)] = reader.Object,
                [typeof(IUnitReader)] = units.Object,
                [typeof(ConnectionChanges)] = ConnectionChangesOver.TheseSaves(Mock.Of<IConnectionSaveService>(), Mock.Of<IWorkTrackingConnectorFactory>(), Mock.Of<ILicenseService>()),
            };

            var policyType = PolicyType();
            if (policyType != null)
            {
                chosen[policyType] = Activator.CreateInstance(policyType, units.Object)!;
                chosen[typeof(ConnectionRemoval)] = ActivatorUtilities.CreateInstance<ConnectionRemoval>(new ServicesOverMocks(chosen));
            }

            return new ServicesOverMocks(chosen);
        }

        private static Type? PolicyType()
            => typeof(WorkTrackingSystemConnectionController).Assembly.GetType(PolicyTypeName);

        private string? AskThePolicy(int connectionId)
        {
            var type = PolicyType();
            Assert.That(type, Is.Not.Null, "There is no ConnectionInUsePolicy in Tracker integration's Application; create it to own the rule that a connection in use cannot be deleted.");
            var method = type!.GetMethod("RefusalToDelete", BindingFlags.Public | BindingFlags.Instance, [typeof(int)]);
            Assert.That(method, Is.Not.Null, "The policy has no public RefusalToDelete(int connectionId) method.");
            Assert.That(method!.ReturnType, Is.EqualTo(typeof(string)), "RefusalToDelete must return the refusal text, or null when the connection may be deleted.");
            return (string?)method.Invoke(Activator.CreateInstance(type, units.Object), [connectionId]);
        }

        private sealed class ServicesOverMocks(Dictionary<Type, object> chosen) : IServiceProvider
        {
            public object? GetService(Type serviceType)
            {
                if (chosen.TryGetValue(serviceType, out var held))
                {
                    return held;
                }

                if (!serviceType.IsInterface)
                {
                    return null;
                }

                var mock = (Mock)Activator.CreateInstance(typeof(Mock<>).MakeGenericType(serviceType))!;
                return mock.Object;
            }
        }
    }
}
