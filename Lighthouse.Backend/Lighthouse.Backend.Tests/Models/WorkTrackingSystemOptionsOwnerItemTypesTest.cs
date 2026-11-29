using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Models
{
    /// <summary>Which item types a unit reads, and whether an older release changed them since this one wrote them.</summary>
    [TestFixture]
    public class WorkTrackingSystemOptionsOwnerItemTypesTest
    {
        private static Team ReadingOnly(params string[] types)
        {
            var team = new Team();
            team.ReadOnly(types, false);
            return team;
        }

        [Test]
        public void A_unit_reads_exactly_the_types_and_the_need_it_was_given()
        {
            var team = ReadingOnly("Story", "Bug");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(team.ReadsExactly(["Story", "Bug"], false), Is.True);
                Assert.That(team.ReadsExactly(["Story", "Bug"], true), Is.False);
                Assert.That(team.ReadsExactly(["Story"], false), Is.False);
                Assert.That(team.ReadsExactly(["story", "Bug"], false), Is.False);
                Assert.That(team.AnOlderReleaseChangedItsTypes(), Is.False);
            }
        }

        [Test]
        public void A_list_an_older_release_changed_no_longer_reads_exactly_and_shows_the_change()
        {
            var team = ReadingOnly("Story");
            team.WorkItemTypes = ["Story", "Task"];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(team.AnOlderReleaseChangedItsTypes(), Is.True);
                Assert.That(team.ReadsExactly(["Story"], false), Is.False);
                Assert.That(team.ReadsExactly(["Story", "Task"], false), Is.False);
            }
        }

        [Test]
        public void A_subset_that_differs_from_both_written_lists_does_not_read_exactly()
        {
            var team = ReadingOnly("Story");
            team.ItemTypeSubset = ["Task"];

            Assert.That(team.ReadsExactly(["Story"], false), Is.False);
        }
    }
}
