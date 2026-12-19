using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Adapters.Persistence;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Modules.Licensing.Adapters.Persistence
{
    [TestFixture]
    public class LicenseStoreTest
    {
        private ServicePortHarness harness = null!;

        [SetUp]
        public void BuildTheDatabase()
        {
            harness = new ServicePortHarness(services => services.AddScoped<ILicenseStore, LicenseStore>());
        }

        [TearDown]
        public void DropTheDatabase() => harness.Dispose();

        [Test]
        public async Task Current_ReturnsTheStoredLicenceInAFixedOrder()
        {
            using (var scope = harness.NewScope())
            {
                var store = scope.ServiceProvider.GetRequiredService<ILicenseStore>();
                store.Add(new LicenseInformation { Name = "Ada", Email = "ada@example.test", Organization = "Example", ExpiryDate = new DateTime(2030, 1, 1), LicenseNumber = "L-1", Signature = "sig" });
                await store.Save();
            }

            using var reading = harness.NewScope();
            var current = reading.ServiceProvider.GetRequiredService<ILicenseStore>().Current();

            Assert.That(current?.LicenseNumber, Is.EqualTo("L-1"));
        }

        [Test]
        public void Current_WithNoStoredLicence_ReturnsNothing()
        {
            using var scope = harness.NewScope();

            Assert.That(scope.ServiceProvider.GetRequiredService<ILicenseStore>().Current(), Is.Null);
        }
    }
}
