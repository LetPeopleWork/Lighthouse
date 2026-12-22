using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using BackendModels = Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.LevelDefaults
{
    [TestFixture]
    public class SharedSettingCatalogueTest
    {
        [Test]
        public void A_level_on_a_tracker_that_offers_no_default_keeps_none_of_the_values()
        {
            var everySettingSet = new BackendModels.LevelDefaults(ParentSources.FromTheLegacyField(101), new EstimationBundle(102, "points", false, []), 103, 104, 105);

            var kept = SharedSettingCatalogue.KeptOn(LevelPosition.RightAboveTheLeaf, WorkTrackingSystems.Linear, everySettingSet);

            Assert.That(kept, Is.EqualTo(BackendModels.LevelDefaults.Empty));
        }
    }
}
