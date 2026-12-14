using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Domain.Structure
{
    /// <summary>A structure always holds the level where the work is done, so one without any level is refused.</summary>
    [TestFixture]
    public class OrganisationStructureWithoutLevelsTest
    {
        [Test]
        public void A_structure_without_any_level_is_refused_saying_which_level_it_must_hold()
        {
            var refusal = Assert.Throws<ArgumentException>(() => _ = new OrganisationStructure([]));

            Assert.That(refusal.Message, Does.StartWith(
                "An organisation holds the level Team, where the work is done, first, and any levels above it, each with a key of its own, but [] were given."));
        }
    }
}
