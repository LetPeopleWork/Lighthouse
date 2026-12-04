using Lighthouse.Backend.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// A repository tested over a database of the test's own, built and connected the way the host's is, with no
    /// host started. Each test gets a fresh database; a second context reads what was stored, not what the first
    /// one still tracks.
    /// </summary>
    [TestFixture]
    public abstract class RepositoryAdapterFixture
    {
        private ServicePortHarness harness = null!;

        protected LighthouseAppContext DatabaseContext { get; private set; } = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase()
        {
            harness = new ServicePortHarness();
            DatabaseContext = AFreshContext();
        }

        [TearDown]
        public void RemoveTheTestsDatabase()
        {
            DatabaseContext.Dispose();
            harness.Dispose();
        }

        protected LighthouseAppContext AFreshContext()
            => harness.NewScope().ServiceProvider.GetRequiredService<LighthouseAppContext>();
    }
}
