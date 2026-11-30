using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Platform.DomainEvents;
using Moq;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>Each level's freshness value as the refresh loop and the settings read it, and the refusal of a level the organisation lacks.</summary>
    [TestFixture]
    public class LevelFreshnessServiceTest
    {
        private Mock<IOrganisationStructureStore> store = null!;
        private Mock<IDomainEventDispatcher> domainEvents = null!;

        [SetUp]
        public void SetUp()
        {
            store = new Mock<IOrganisationStructureStore>();
            domainEvents = new Mock<IDomainEventDispatcher>();
        }

        [Test]
        public async Task Saving_a_value_for_a_level_the_organisation_lacks_is_refused_naming_the_level()
        {
            store.Setup(x => x.Load(It.IsAny<CancellationToken>())).ReturnsAsync(AStructure(teamMinutes: 240, portfolioMinutes: 600));

            var refusal = await Subject().Save("Programme", 60, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal, Is.EqualTo("There is no level Programme. Save the value for one of the levels the organisation has, as GET api/latest/appsettings/DataFreshness lists them."));
                store.Verify(x => x.Save(It.IsAny<OrganisationStructure>(), It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        [Test]
        public async Task The_next_check_comes_after_the_shortest_check_period_of_all_levels()
        {
            store.Setup(x => x.Load(It.IsAny<CancellationToken>())).ReturnsAsync(AStructure(teamMinutes: 240, portfolioMinutes: 40));

            var pause = await Subject().UntilTheNextCheck(CancellationToken.None);

            Assert.That(pause, Is.EqualTo(TimeSpan.FromMinutes(10)));
        }

        [Test]
        public async Task Without_a_stored_structure_the_new_install_default_holds()
        {
            store.Setup(x => x.Load(It.IsAny<CancellationToken>())).ReturnsAsync((OrganisationStructure?)null);
            var subject = Subject();

            var pause = await subject.UntilTheNextCheck(CancellationToken.None);
            var teamMinutes = await subject.For(UnitId.ForTeam(1), CancellationToken.None);
            var all = await subject.All(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(pause, Is.EqualTo(TimeSpan.FromMinutes(75)));
                Assert.That(teamMinutes, Is.EqualTo(DataFreshness.NewInstallDefaultMinutes));
                Assert.That(all, Is.Empty);
            }
        }

        [Test]
        public async Task The_structure_is_read_from_the_store_once_for_every_question_that_follows()
        {
            store.Setup(x => x.Load(It.IsAny<CancellationToken>())).ReturnsAsync(AStructure(teamMinutes: 240, portfolioMinutes: 600));
            var subject = Subject();

            var teamMinutes = await subject.For(UnitId.ForTeam(1), CancellationToken.None);
            var portfolioMinutes = await subject.For(UnitId.ForPortfolio(2), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(teamMinutes, Is.EqualTo(240));
                Assert.That(portfolioMinutes, Is.EqualTo(600));
                store.Verify(x => x.Load(It.IsAny<CancellationToken>()), Times.Once);
            }
        }

        private LevelFreshnessService Subject() => new(store.Object, domainEvents.Object);

        private static OrganisationStructure AStructure(int teamMinutes, int portfolioMinutes)
        {
            var structure = OrganisationStructure.Seed(new TermPair("Team", "Teams"), new TermPair("Work Item", "Work Items"), new TermPair("Portfolio", "Portfolios"), new TermPair("Feature", "Features"));
            _ = structure.SetFreshness(LevelId.Team, Minutes(teamMinutes));
            _ = structure.SetFreshness(LevelId.Portfolio, Minutes(portfolioMinutes));
            return structure;
        }

        private static DataFreshness Minutes(int minutes) => ((FreshnessCreation.Created)DataFreshness.Create(minutes)).Freshness;
    }
}
