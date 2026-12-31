using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Domain.Mapping
{
    /// <summary>The item types a new connection of each tracker starts with, level by level.</summary>
    [TestFixture]
    public class ProposedItemTypesTest
    {
        [TestCase(WorkTrackingSystems.ServiceNow, ProposalPlace.Leaf, "Incident")]
        [TestCase(WorkTrackingSystems.ServiceNow, ProposalPlace.RightAboveTheLeaf)]
        [TestCase(WorkTrackingSystems.ServiceNow, ProposalPlace.Higher)]
        [TestCase(WorkTrackingSystems.Jira, ProposalPlace.Leaf, "Story", "Bug")]
        [TestCase(WorkTrackingSystems.Jira, ProposalPlace.RightAboveTheLeaf, "Epic")]
        [TestCase(WorkTrackingSystems.Jira, ProposalPlace.Higher)]
        [TestCase(WorkTrackingSystems.AzureDevOps, ProposalPlace.Leaf, "User Story", "Bug")]
        [TestCase(WorkTrackingSystems.AzureDevOps, ProposalPlace.RightAboveTheLeaf, "Feature")]
        [TestCase(WorkTrackingSystems.AzureDevOps, ProposalPlace.Higher)]
        [TestCase(WorkTrackingSystems.Linear, ProposalPlace.Leaf)]
        [TestCase(WorkTrackingSystems.Csv, ProposalPlace.RightAboveTheLeaf)]
        [TestCase(WorkTrackingSystems.KanbanAsCode, ProposalPlace.Leaf)]
        public void A_tracker_proposes_its_types_for_the_place_of_the_level(WorkTrackingSystems tracker, ProposalPlace place, params string[] expected)
        {
            Assert.That(ProposedItemTypes.For(tracker, place), Is.EqualTo(expected));
        }

        [Test]
        public void A_tracker_without_a_list_is_refused_with_where_to_add_it()
        {
            var unknown = (WorkTrackingSystems)999;

            var refusal = Assert.Throws<ArgumentOutOfRangeException>(() => ProposedItemTypes.For(unknown, ProposalPlace.Leaf));

            Assert.That(refusal.Message, Does.Contain("No item types are proposed for the tracker 999").And.Contain("Add it to ProposedItemTypes.For"));
        }
    }
}
