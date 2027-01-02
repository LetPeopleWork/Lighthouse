using HotChocolate;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.GraphQl
{
    [TestFixture]
    public class LevelDefaultsEditInputTest
    {
        [Test]
        public void Parent_sources_sent_as_null_ask_for_the_trackers_own_parent_and_an_estimation_left_out_is_not_in_the_edit()
        {
            var input = new LevelDefaultsEditInput(StartUpdates: false, ParentSources: new Optional<IReadOnlyList<ParentSourceInput>?>(null));

            var sent = input.Entered().Sent;

            using (Assert.EnterMultipleScope())
            {
                Assert.That((sent[SharedSetting.ParentSources] as LevelDefaultValue.OfParentSources)?.Entries, Is.EqualTo(new[] { ParentSourceEntry.TrackerParent }));
                Assert.That(sent.Keys, Does.Not.Contain(SharedSetting.Estimation));
            }
        }
    }
}
