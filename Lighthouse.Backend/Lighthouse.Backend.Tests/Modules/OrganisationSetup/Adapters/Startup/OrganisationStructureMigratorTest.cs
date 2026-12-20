using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Startup
{
    /// <summary>
    /// A later start leaves a removed level above removed while there is no Portfolio; only Portfolios a previous
    /// release created bring it back, which the port scenarios pin.
    /// </summary>
    [TestFixture]
    public class OrganisationStructureMigratorTest
    {
        private static readonly LevelId[] TheLevelWhereTheWorkIsDoneAlone = [LevelId.Team];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public async Task A_start_without_Portfolios_leaves_the_removed_level_above_removed()
        {
            using (var scope = harness.NewScope())
            {
                var structure = OrganisationStructure.Seed(new TermPair("Team", "Teams"), new TermPair("Work Item", "Work Items"), new TermPair("Portfolio", "Portfolios"), new TermPair("Feature", "Features"));
                structure.RemoveLevelAbove(0);
                await new OrganisationStructureStore(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>()).Save(structure, CancellationToken.None);
            }

            using (var scope = harness.NewScope())
            {
                await MigratorIn(scope.ServiceProvider).Seed();
            }

            using var reading = harness.NewScope();
            var stored = await new OrganisationStructureStore(reading.ServiceProvider.GetRequiredService<LighthouseAppContext>()).Load(CancellationToken.None);
            Assert.That(stored?.Levels.Select(level => level.Id), Is.EqualTo(TheLevelWhereTheWorkIsDoneAlone),
                "WHAT: a start with no Portfolio added the removed level above back. WHY: only Portfolios a previous release created need that level. "
                + "HOW: add the level back only when the structure lacks it and Portfolios are stored.");
        }

        private static OrganisationStructureMigrator MigratorIn(IServiceProvider services)
        {
            var context = services.GetRequiredService<LighthouseAppContext>();
            var store = new OrganisationStructureStore(context);
            var rows = new Mock<ITerminologyStore>();
            rows.Setup(store => store.AllById()).Returns(
            [
                new TerminologyEntry { Key = "portfolio", DefaultValue = "Portfolio" },
                new TerminologyEntry { Key = "portfolios", DefaultValue = "Portfolios" },
                new TerminologyEntry { Key = "feature", DefaultValue = "Feature" },
                new TerminologyEntry { Key = "features", DefaultValue = "Features" },
            ]);
            return new OrganisationStructureMigrator(
                context,
                store,
                new ConnectionMappingStore(context, store),
                new LevelAddBack(store, new LevelTerminologyRows(rows.Object)),
                new ConnectionMappingSweep(new ConnectionMappingStore(context, store), store, Mock.Of<IConnectionReader>(reader => reader.All() == new List<WorkTrackingSystemConnection>())),
                services.GetRequiredService<ILighthouseClock>(),
                NullLogger<OrganisationStructureMigrator>.Instance);
        }
    }
}
