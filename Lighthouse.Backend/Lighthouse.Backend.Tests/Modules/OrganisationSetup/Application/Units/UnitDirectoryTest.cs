using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Units
{
    /// <summary>The units on a level: the Teams on the Team level, the Portfolios on the one above, each by number.</summary>
    [TestFixture]
    public class UnitDirectoryTest
    {
        private readonly Mock<TeamRepository> teams = UnitRepositoryDoubles.Teams();
        private readonly Mock<PortfolioRepository> portfolios = UnitRepositoryDoubles.Portfolios();

        [SetUp]
        public void SetUp()
        {
            teams.Setup(repository => repository.GetAll()).Returns([new Team { Id = 5, Name = "Later", WorkTrackingSystemConnectionId = 2 }, new Team { Id = 1, Name = "First", WorkTrackingSystemConnectionId = 3 }]);
            portfolios.Setup(repository => repository.GetAll()).Returns([new Portfolio { Id = 9, Name = "Programme", WorkTrackingSystemConnectionId = 4 }]);
        }

        private UnitDirectory Subject() => new(new UnitReader(teams.Object, portfolios.Object, Moq.Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>()));

        [Test]
        public async Task The_Team_level_lists_the_Teams_by_number()
        {
            Assert.That(await Subject().UnitsOn(LevelId.Team, CancellationToken.None), Is.EqualTo(new[]
            {
                new UnitView(UnitId.ForTeam(1), "First", 3),
                new UnitView(UnitId.ForTeam(5), "Later", 2),
            }));
        }

        [Test]
        public async Task The_Portfolio_level_lists_the_Portfolios()
        {
            Assert.That(await Subject().UnitsOn(LevelId.Portfolio, CancellationToken.None), Is.EqualTo(new[] { new UnitView(UnitId.ForPortfolio(9), "Programme", 4) }));
        }

        [Test]
        public async Task A_level_the_organisation_does_not_have_lists_no_units()
        {
            Assert.That(await Subject().UnitsOn(new LevelId(3), CancellationToken.None), Is.Empty);
        }
    }
}
