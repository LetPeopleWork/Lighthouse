using System.Reflection;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class ConnectionHealthControllerTest
    {
        // The health names every connection of the instance. The general access rule only asks that some right is declared.
        [Test]
        public void Both_health_routes_are_for_a_System_Admin()
        {
            var guards = typeof(ConnectionHealthController).GetCustomAttributes<RbacGuardAttribute>().Select(guard => (guard.Requirement, guard.Check));

            Assert.That(guards, Is.EqualTo(new[] { (RbacGuardRequirement.SystemAdmin, true) }));
        }

        [Test]
        public async Task Testing_a_connection_that_is_not_there_is_not_found()
        {
            var controller = new ConnectionHealthController(Mock.Of<IConnectionHealthQuery>(), Mock.Of<IConnectionHealthCheck>());

            var answer = await controller.TestConnection(999);

            Assert.That(answer.Result, Is.InstanceOf<NotFoundResult>());
        }
    }
}
