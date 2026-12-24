using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.LevelDefaults
{
    /// <summary>
    /// An older client may save a connection with the defaults per kind it read, which are the Teams' and the
    /// Portfolios' level defaults. A level-defaults save therefore moves the connection's version, so a client that
    /// sends the version it read before is refused instead of writing its old defaults back over the level.
    /// </summary>
    [TestFixture]
    public class LevelDefaultsSaveMovesTheConnectionVersionTest
    {
        private const int EpicLink = 101;

        private const int StoryPoints = 102;

        private ServicePortHarness harness = null!;

        private int connectionId;

        [SetUp]
        public async Task AJiraConnectionWhoseTeamsEstimateInStoryPoints()
        {
            var queue = new QueueThatRunsAtOnce();
            var licence = new Mock<ILicenseService>();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(true);
            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddScoped(_ => licence.Object);
                services.AddScoped(_ => Mock.Of<IPredefinedAdditionalFields>(fields => fields.For(It.IsAny<WorkTrackingSystemConnection>()) == Array.Empty<AdditionalFieldDefinition>()));
            });
            queue.RunIn(harness.NewScope);

            using (var scope = harness.NewScope())
            {
                await scope.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            using (var scope = harness.NewScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
                var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
                connection.Name = "Jira";
                connection.AdditionalFieldDefinitions.Clear();
                connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = EpicLink, DisplayName = "Epic Link", Reference = "customfield_1" });
                connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = StoryPoints, DisplayName = "Story Points", Reference = "customfield_2" });
                connection.EstimationForTeams = new EstimationBundle(StoryPoints, "points", false, []);
                context.WorkTrackingSystemConnections.Add(connection);
                await context.SaveChangesAsync();
                connectionId = connection.Id;
            }
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        public async Task A_connection_page_opened_before_a_level_defaults_save_cannot_write_its_old_defaults_back()
        {
            var tokenThePageOpenedWith = ConnectionVersion();

            var outcome = await SetTheTeamsParentSourcesTo(EpicLink);

            Assert.That(outcome, Is.InstanceOf<LevelDefaultsWriteOutcome.Done>(), $"the level-defaults save must be stored first; it answered {outcome}");
            using var _ = Assert.EnterMultipleScope();
            Assert.That(ConnectionVersion(), Is.Not.EqualTo(tokenThePageOpenedWith),
                "WHAT: a level-defaults save left the connection's version as it was. WHY: a connection page opened before it still holds the old Teams' defaults and would write them back over the level. HOW: move the connection's version when a level's defaults are stored.");
            Assert.That(async () => await SaveTheConnectionAsThePageOpenedIt(tokenThePageOpenedWith), Throws.InstanceOf<DbUpdateConcurrencyException>(),
                "WHAT: a connection save made on the version read before the level-defaults save was stored. WHY: it would put the Teams' old parent sources back. HOW: compare the page's version with the moved one and refuse.");
            Assert.That(TheTeamsParentSources(), Is.EqualTo(EpicLink), "the refused connection save must leave the Teams' level default as the level-defaults save stored it");
        }

        private async Task<LevelDefaultsWriteOutcome> SetTheTeamsParentSourcesTo(int field)
        {
            using var scope = harness.NewScope();
            var version = scope.ServiceProvider.GetRequiredService<IConnectionReader>().Find(connectionId)!.VersionOfDefaultsOn(LevelId.Team);
            var edit = new LevelDefaultsEdit(new Dictionary<SharedSetting, LevelDefaultValue>
            {
                [SharedSetting.ParentSources] = new LevelDefaultValue.OfParentSources([ParentSourceEntry.Field(field), ParentSourceEntry.TrackerParent]),
            });
            return await scope.ServiceProvider.GetRequiredService<ILevelDefaultsAdministration>().Set(connectionId, LevelId.Team, edit, version, false, CancellationToken.None);
        }

        // The page sends back the Teams' parent sources it was opened with, which held no list.
        private async Task SaveTheConnectionAsThePageOpenedIt(Guid token)
        {
            using var scope = harness.NewScope();
            var saves = scope.ServiceProvider.GetRequiredService<IConnectionSaveService>();
            var handle = await saves.Open(connectionId, CancellationToken.None) ?? throw new InvalidOperationException("the connection cannot be opened for a save");
            handle.Connection.SetParentSourcesDefaultForTeams(null);
            await saves.Commit(handle, token, false, CancellationToken.None);
        }

        private Guid ConnectionVersion()
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.AsNoTracking().Single(connection => connection.Id == connectionId).ConcurrencyToken;
        }

        private int? TheTeamsParentSources()
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<IConnectionReader>().Find(connectionId)!.DefaultsFor(LevelId.Team).ParentSources?.ToTheLegacyField();
        }
    }
}
