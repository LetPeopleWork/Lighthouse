using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Startup
{
    [TestFixture]
    public class LevelDefaultsSeederTest
    {
        private static readonly string[] TheWarning =
        [
            "The defaults of connection Jira Cloud could not be stored per level; its following units read no default until the next start or a save of the connection",
        ];

        [Test]
        public async Task The_warning_names_the_connection_whose_defaults_could_not_be_stored()
        {
            var connection = new WorkTrackingSystemConnection { Id = 7, Name = "Jira Cloud", WorkTrackingSystem = WorkTrackingSystems.Jira };
            var structure = OrganisationStructure.Seed(new TermPair("Team", "Teams"), new TermPair("Work Item", "Work Items"), new TermPair("Portfolio", "Portfolios"), new TermPair("Feature", "Features"));
            var structureStore = new Mock<IOrganisationStructureStore>();
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync(structure);
            var connections = new Mock<IConnectionReader>();
            connections.Setup(reader => reader.All()).Returns([connection]);
            var connectionStore = new Mock<IConnectionStore>();
            connectionStore.Setup(store => store.SaveChanges()).ThrowsAsync(new DbUpdateException("the database refused the row"));
            var logger = new RecordingLogger<LevelDefaultsSeeder>();

            await new LevelDefaultsSeeder(connections.Object, connectionStore.Object, structureStore.Object, logger).Seed();

            Assert.That(logger.Warnings, Is.EqualTo(TheWarning));
        }
    }
}
