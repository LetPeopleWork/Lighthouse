using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Reports.Application
{
    [TestFixture]
    public class ReportOwnerLookupTest
    {
        private const int SharedId = 7;

        private ReportOwnerLookup subject = null!;

        [SetUp]
        public void SetUp()
        {
            var team = new Team { Id = SharedId, Name = "Team Lightspeed", DoneItemsCutoffDays = 180 };
            var portfolio = new Portfolio { Id = SharedId, Name = "Project Apollo", DoneItemsCutoffDays = 365 };

            var units = new Mock<IUnitReader>();
            units.Setup(reader => reader.FindTeam(SharedId)).Returns(team);
            units.Setup(reader => reader.FindUpperUnit(SharedId)).Returns(portfolio);
            units.Setup(reader => reader.AllUnitNamesAndCutoffs()).Returns([
                new UnitNameAndCutoff(UnitId.ForTeam(SharedId), "Team Lightspeed", 180),
                new UnitNameAndCutoff(UnitId.ForPortfolio(SharedId), "Project Apollo", 365),
            ]);

            subject = new ReportOwnerLookup(units.Object);
        }

        [Test]
        public void A_Team_is_found_among_the_Teams()
        {
            Assert.That(subject.Find(new ReportOwner(UnitId.ForTeam(SharedId))), Is.EqualTo(new ReportOwnerFacts("Team Lightspeed", 180)));
        }

        [Test]
        public void A_Portfolio_is_found_among_the_Portfolios_never_as_the_Team_sharing_its_id()
        {
            Assert.That(subject.Find(new ReportOwner(UnitId.ForPortfolio(SharedId))), Is.EqualTo(new ReportOwnerFacts("Project Apollo", 365)));
        }

        [Test]
        public void Every_owner_is_listed_with_its_kind_id_name_and_cutoff_from_the_units_names_and_cutoffs()
        {
            Assert.That(subject.All(), Is.EqualTo(new[]
            {
                new ReportOwnerRow(new ReportOwner(UnitId.ForTeam(SharedId)), "Team Lightspeed", 180),
                new ReportOwnerRow(new ReportOwner(UnitId.ForPortfolio(SharedId)), "Project Apollo", 365),
            }));
        }

        [Test]
        public void An_owner_that_does_not_exist_is_not_found()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.Find(new ReportOwner(UnitId.ForTeam(SharedId + 1))), Is.Null);
                Assert.That(subject.Find(new ReportOwner(UnitId.ForPortfolio(SharedId + 1))), Is.Null);
            }
        }

        [Test]
        public void A_unit_on_the_named_level_owns_the_reports_of_that_level_and_number()
        {
            var levelThree = LevelId.FromNumber(3);
            var units = new Mock<IUnitReader>();
            units.Setup(reader => reader.Exists(new UnitId(levelThree, SharedId))).Returns(true);

            Assert.That(new ReportOwnerLookup(units.Object).OnLevel(levelThree, SharedId), Is.EqualTo(new ReportOwner(new UnitId(levelThree, SharedId))));
        }

        [Test]
        public void A_number_no_unit_of_the_named_level_has_owns_no_reports()
        {
            var units = new Mock<IUnitReader>();
            units.Setup(reader => reader.Exists(It.IsAny<UnitId>())).Returns(false);

            Assert.That(new ReportOwnerLookup(units.Object).OnLevel(LevelId.FromNumber(3), SharedId), Is.Null);
        }
    }
}
