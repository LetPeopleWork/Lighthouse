using Lighthouse.Backend.Data;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>The freshness value stored for one level, read over a database of the test's own.</summary>
    [TestFixture]
    public class AppSettingStoreTest
    {
        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public async Task The_freshness_minutes_of_a_level_are_its_own()
        {
            await StoredFreshness(teamMinutes: 30, portfolioMinutes: 90);

            using var scope = harness.NewScope();
            var subject = new AppSettingStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.FindFreshnessMinutes(LevelId.Team), Is.EqualTo(30));
                Assert.That(subject.FindFreshnessMinutes(LevelId.Portfolio), Is.EqualTo(90));
                Assert.That(subject.FindFreshnessMinutes(new LevelId(3)), Is.Null);
            }
        }

        private async Task StoredFreshness(int teamMinutes, int portfolioMinutes)
        {
            using var scope = harness.NewScope();
            var store = new OrganisationStructureStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
            var structure = await store.Load(CancellationToken.None)
                ?? OrganisationStructure.Seed(new TermPair("Team", "Teams"), new TermPair("Work Item", "Work Items"), new TermPair("Portfolio", "Portfolios"), new TermPair("Feature", "Features"));
            _ = structure.SetFreshness(LevelId.Team, Minutes(teamMinutes));
            _ = structure.SetFreshness(LevelId.Portfolio, Minutes(portfolioMinutes));
            await store.Save(structure, CancellationToken.None);
        }

        private static DataFreshness Minutes(int minutes) => ((FreshnessCreation.Created)DataFreshness.Create(minutes)).Freshness;
    }
}
