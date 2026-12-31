using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Policies;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.Modules.WorkItems.Adapters.Persistence;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application.Policies
{
    /// <summary>
    /// Deleting a Portfolio cleans up its Features at once, with the same rule the refresh and the start use:
    /// a Feature it leaves in no unit is gone from the Team's Features tab without waiting for another refresh or a
    /// restart.
    /// </summary>
    [TestFixture]
    public class PortfolioDeletedOrphanedFeatureCleanupHandlerTest
    {
        private FeatureStore store = null!;

        [SetUp]
        public void SetUp()
        {
            store = new FeatureStore();
        }

        [TearDown]
        public void TearDown()
        {
            store.Dispose();
        }

        [Test]
        public async Task DeletingAPortfolio_RemovesTheFeaturesOnlyItReadFromTheTeamsFeaturesTabAtOnce()
        {
            var team = await store.ATeam("Team");
            var deleted = await store.APortfolio("Deleted Portfolio");
            var other = await store.APortfolio("Other Portfolio");
            await store.AFeature(team, "GONE-1", remainingWork: 4, inPortfolios: [deleted]);
            await store.AFeature(team, "SHARED-1", remainingWork: 2, inPortfolios: [deleted, other]);
            await store.AFeature(team, "OTHER-1", remainingWork: 3, inPortfolios: [other], parent: "GONE-1");

            await ThePortfolioIsDeleted(deleted);

            await TheStoredFeaturesAre("SHARED-1", "OTHER-1");
            TheTeamsFeaturesTabShows(team, "SHARED-1", "OTHER-1");
        }

        private async Task ThePortfolioIsDeleted(Portfolio portfolio)
        {
            using (var context = store.NewContext())
            {
                var portfolios = new PortfolioRepository(context, Mock.Of<ILogger<PortfolioRepository>>());
                portfolios.Remove(portfolio.Id);
                await portfolios.Save();
            }

            await new PortfolioDeletedOrphanedFeatureCleanupHandler(store.TheCleanup()).HandleAsync(new UnitDeleted(UnitId.ForPortfolio(portfolio.Id), []), CancellationToken.None);
        }

        private async Task TheStoredFeaturesAre(params string[] references)
        {
            Assert.That(await store.StoredFeatures(), Is.EquivalentTo(references),
                "The Features stored right after the Portfolio deletion are not the ones expected. " +
                "A Feature is kept only while it is in a unit, and a deletion must apply that at once, not at the next refresh or start; " +
                "a Feature another unit also reads must survive the deletion. " +
                "Stop the Portfolio removal from deleting Features itself, publish the deletion event after the save, and let the Work Items reaction run the clean-up.");
        }

        private void TheTeamsFeaturesTabShows(Team team, params string[] references)
        {
            Assert.That(store.TheTeamsFeaturesTab(team), Is.EquivalentTo(references),
                "The Team's Features tab right after the Portfolio deletion does not show exactly the Features expected. " +
                "A Feature the deletion leaves in no Portfolio must leave the tab at once. " +
                "Let the Work Items reaction to the deletion run the clean-up.");
        }
    }
}
