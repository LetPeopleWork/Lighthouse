using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>The stored structure read for a change, over a database of the test's own.</summary>
    [TestFixture]
    public class OrganisationStructureStoreTest
    {
        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public async Task Before_the_first_upgrade_there_is_no_structure_to_change()
        {
            using var scope = harness.NewScope();

            var read = await new OrganisationStructureStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>()).LoadForChange(CancellationToken.None);

            Assert.That(read, Is.Null);
        }
    }
}
