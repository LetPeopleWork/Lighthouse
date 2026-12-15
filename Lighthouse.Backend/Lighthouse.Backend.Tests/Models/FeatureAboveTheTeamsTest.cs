using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Moq;
using static Lighthouse.Backend.Tests.Modules.Forecasting.Contracts.ItemsOfTheOutlookTests;

namespace Lighthouse.Backend.Tests.Models
{
    [TestFixture]
    public class FeatureAboveTheTeamsTest
    {
        private static readonly LevelId Three = LevelId.FromNumber(3);

        [Test]
        public void A_Feature_is_above_the_Teams_when_no_unit_that_holds_it_is_the_one_right_above_them()
        {
            var feature = AFeature(1);
            var upper = new Portfolio { Id = 1 };
            upper.PlaceOnUpperLevel(Three);

            var noHolder = feature.IsAboveTheItemsOfLeafUnits(level => level == Three);
            feature.Portfolios.Add(upper);
            var heldRightAbove = feature.IsAboveTheItemsOfLeafUnits(level => level == Three);
            var heldElsewhere = feature.IsAboveTheItemsOfLeafUnits(level => level == LevelId.Portfolio);
            feature.Portfolios.Add(new Portfolio { Id = 2 });
            var oneHolderRightAbove = feature.IsAboveTheItemsOfLeafUnits(level => level == LevelId.Portfolio);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(noHolder, Is.False, "A Feature no unit holds is not placed above anything.");
                Assert.That(heldRightAbove, Is.False, "Held on the level right above the Teams.");
                Assert.That(heldElsewhere, Is.True, "Held on another level.");
                Assert.That(oneHolderRightAbove, Is.False, "One holder on the level right above the Teams is enough to hold their work.");
            }
        }

        [Test]
        public void The_Work_Items_of_a_Feature_are_counted_done_out_of_all_of_them_across_its_Teams()
        {
            var feature = AFeature(1, work: [(1, 2, 5), (2, 1, 3)]);

            Assert.That((feature.WorkItemsDone, feature.WorkItemsTotal), Is.EqualTo((5, 8)));
        }

        [Test]
        public void A_level_is_right_above_the_leaf_units_by_the_structure_it_is_read_from()
        {
            StructureRead.Migrated built = new(new OrganisationStructureView(
            [
                new LevelView(LevelId.Team, 1, "Team", "Teams", "Work Item", "Work Items"),
                new LevelView(Three, 2, "Program", "Programs", "Change", "Changes"),
                new LevelView(LevelId.Portfolio, 3, "Initiative", "Initiatives", "Epic", "Epics"),
            ]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(built.IsRightAboveTheLeaf(Three), Is.True);
                Assert.That(built.IsRightAboveTheLeaf(LevelId.Portfolio), Is.False);
                Assert.That(built.IsRightAboveTheLeaf(LevelId.FromNumber(9)), Is.False, "A level the structure does not hold is not right above the leaf units.");
                Assert.That(new StructureRead.NotMigrated().IsRightAboveTheLeaf(LevelId.Portfolio), Is.True);
                Assert.That(new StructureRead.NotMigrated().IsRightAboveTheLeaf(Three), Is.False);
            }
        }

        [Test]
        public async Task A_structure_query_that_is_missing_or_answers_nothing_reads_as_not_built()
        {
            var silent = new Mock<IOrganisationStructureQuery>();

            var withoutAQuery = await StructureRead.Of(null, CancellationToken.None);
            var withASilentQuery = await StructureRead.Of(silent.Object, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(withoutAQuery, Is.InstanceOf<StructureRead.NotMigrated>());
                Assert.That(withASilentQuery, Is.InstanceOf<StructureRead.NotMigrated>());
            }
        }

        [Test]
        public async Task A_structure_query_that_answers_is_the_structure_read()
        {
            StructureRead.Migrated built = new(new OrganisationStructureView([new LevelView(Three, 2, "Program", "Programs", "Change", "Changes")]));
            var query = new Mock<IOrganisationStructureQuery>();
            query.Setup(q => q.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(built);

            var read = await StructureRead.Of(query.Object, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read, Is.SameAs(built));
                Assert.That(read.LevelRightAboveTheLeafUnits, Is.EqualTo(Three));
                Assert.That(new StructureRead.Migrated(new OrganisationStructureView([])).LevelRightAboveTheLeafUnits, Is.Null, "A structure with no level above the leaf units has none right above them.");
            }
        }

        [Test]
        public void The_level_above_a_level_the_structure_does_not_hold_is_none()
        {
            StructureRead.Migrated built = new(new OrganisationStructureView(
            [
                new LevelView(LevelId.Team, 1, "Team", "Teams", "Work Item", "Work Items"),
                new LevelView(Three, 2, "Program", "Programs", "Change", "Changes"),
                new LevelView(LevelId.Portfolio, 3, "Initiative", "Initiatives", "Epic", "Epics"),
            ]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(built.LevelAbove(LevelId.FromNumber(9)), Is.Null);
                Assert.That(built.LevelAbove(Three), Is.EqualTo(LevelId.Portfolio));
                Assert.That(built.LevelAbove(LevelId.Portfolio), Is.Null);
                Assert.That(new StructureRead.NotMigrated().LevelAbove(LevelId.Portfolio), Is.Null);
            }
        }
    }
}
