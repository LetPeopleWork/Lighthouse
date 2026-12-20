using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Mapping
{
    /// <summary>The word a refusal uses for where a tracker's reach ends: the highest level it fills, not the lowest.</summary>
    [TestFixture]
    public class LevelsInReachTest
    {
        private static readonly TerminologyWords Words = new(new TermPair("Squad", "Squads"), new TermPair("Ticket", "Tickets"), new TermPair("Programme", "Programmes"), new TermPair("Outcome", "Outcomes"));

        [Test]
        public void The_highest_level_is_the_word_of_the_highest_level_the_tracker_fills()
        {
            var reach = LevelsInReach.Of(Words.SeedTheStructure(), WorkTrackingSystems.Linear);

            Assert.That(reach.HighestLevel, Is.EqualTo("Programme"));
        }
    }
}
