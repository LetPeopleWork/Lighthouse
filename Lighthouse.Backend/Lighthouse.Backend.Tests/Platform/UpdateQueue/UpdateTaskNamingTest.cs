using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.UpdateQueue;
using Moq;

namespace Lighthouse.Backend.Tests.Platform.UpdateQueue
{
    [TestFixture]
    public class UpdateTaskNamingTest
    {
        private const int UnitId = 4;

        [TestCase("Zenith", "Zenith")]
        [TestCase("  ", "Team 4")]
        public void Describe_UnitThatIsThere_SaysItsNameOrTheKindOfWorkWhenItHasNone(string unitName, string expected)
        {
            var (name, level) = NamingOver(new Team { Id = UnitId, Name = unitName }).Describe(WorkOn(UpdateType.Team));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(name, Is.EqualTo(expected));
                Assert.That(level, Is.EqualTo(1));
            }
        }

        [Test]
        public void NameOf_UnitThatIsGone_SaysTheKindOfWorkAndTheNumber()
        {
            Assert.That(NamingOver(null).NameOf(WorkOn(UpdateType.Features)), Is.EqualTo("Features 4"));
        }

        private static UpdateTaskNaming NamingOver(Team? team)
        {
            var units = new Mock<IUnitReader>();
            units.Setup(reader => reader.FindTeam(UnitId)).Returns(team);
            return new UpdateTaskNaming(units.Object);
        }

        private static UpdateStatus WorkOn(UpdateType updateType) => new() { UpdateType = updateType, Id = UnitId };
    }
}
