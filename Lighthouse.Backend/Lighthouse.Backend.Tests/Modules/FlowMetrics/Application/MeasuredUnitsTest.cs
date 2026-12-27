using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    public class MeasuredUnitsTest
    {
        private static readonly LevelId ThirdLevel = LevelId.FromNumber(3);

        private readonly Mock<IUnitReader> units = new();

        private readonly Mock<IConnectionReader> connections = new();

        private MeasuredUnits measuredUnits = null!;

        [SetUp]
        public void StoreAUnitOnTheLowestAndOneOnTheThirdLevel()
        {
            var upperUnit = new Portfolio { Id = 7, WorkTrackingSystemConnectionId = 4 };
            upperUnit.PlaceOnUpperLevel(ThirdLevel);
            units.Setup(reader => reader.FindUpperUnit(7)).Returns(upperUnit);
            units.Setup(reader => reader.FindTeam(7)).Returns(new Team { Id = 7, WorkTrackingSystemConnectionId = 4 });
            connections.Setup(reader => reader.Find(4)).Returns(new WorkTrackingSystemConnection { Id = 4 });
            measuredUnits = new MeasuredUnits(units.Object, connections.Object);
        }

        [TestCase(3, true)]
        [TestCase(2, false)]
        public void An_upper_unit_is_found_only_on_the_level_it_is_on(int level, bool found)
        {
            Assert.That(measuredUnits.Find(new UnitId(LevelId.FromNumber(level), 7)) is not null, Is.EqualTo(found));
        }

        [Test]
        public void An_upper_unit_is_found_by_its_number_alone_on_a_level_above_the_second()
        {
            Assert.That(measuredUnits.FindUpperUnitOnAnyLevel(7)?.Unit.Id, Is.EqualTo(7));
        }

        [TestCase(1)]
        [TestCase(3)]
        public void A_unit_whose_connection_is_gone_is_not_found(int level)
        {
            connections.Setup(reader => reader.Find(4)).Returns((WorkTrackingSystemConnection?)null);

            Assert.That(measuredUnits.Find(new UnitId(LevelId.FromNumber(level), 7)), Is.Null);
        }
    }
}
