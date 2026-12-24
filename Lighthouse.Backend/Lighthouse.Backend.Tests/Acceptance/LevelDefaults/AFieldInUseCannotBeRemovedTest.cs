using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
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

namespace Lighthouse.Backend.Tests.Acceptance.LevelDefaults
{
    /// <summary>
    /// An admin removes "Caused by" from the Jira connection in the connection save. A parent list that holds the field
    /// in any place, the Teams' default or a Team's own list, keeps it there: the save is refused, the refusal says who
    /// uses it, and the field stays. The users are looked up when the save is stored, not when it was opened.
    ///
    /// Each scenario's installation: a Jira connection with the fields "Caused by" and "Parent Link", and the Teams
    /// Payments and Ledger on it, both following the Teams' default, which reads the tracker's own parent alone.
    /// </summary>
    [TestFixture]
    public class AFieldInUseCannotBeRemovedTest
    {
        private const string CausedBy = "Caused by";

        private const string ParentLink = "Parent Link";

        private const string Ledger = "Ledger";

        private const string Connection = "Jira DC - Payments";

        private const int CausedById = 501;

        private const int ParentLinkId = 502;

        private ServicePortHarness harness = null!;

        public enum Place
        {
            First,
            Second,
        }

        [SetUp]
        public async Task TheInstallationHoldsTheJiraConnectionWithTwoTeams()
        {
            var licence = new Mock<ILicenseService>();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(true);
            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], new QueueThatRunsAtOnce(), new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddScoped(_ => licence.Object);
                services.AddScoped(_ => Mock.Of<IPredefinedAdditionalFields>(fields => fields.For(It.IsAny<WorkTrackingSystemConnection>()) == Array.Empty<AdditionalFieldDefinition>()));
            });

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
                connection.Name = Connection;
                connection.AdditionalFieldDefinitions.Clear();
                connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = CausedById, DisplayName = CausedBy, Reference = "customfield_causedby" });
                connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = ParentLinkId, DisplayName = ParentLink, Reference = "customfield_parentlink" });
                context.WorkTrackingSystemConnections.Add(connection);
                await context.SaveChangesAsync();

                context.Teams.AddRange(ATeam("Payments", connection.Id), ATeam(Ledger, connection.Id));
                await context.SaveChangesAsync();
            }
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        [TestCase(Place.First)]
        [TestCase(Place.Second)]
        public async Task A_field_a_Team_s_own_parent_list_holds_in_any_place_cannot_be_removed(Place place)
        {
            await GivenTheTeamOwnsTheList(Ledger, ListWithCausedBy(place));

            var outcome = await WhenTheAdminRemoves(CausedBy);

            ThenTheRemovalIsRefusedSaying(outcome, $"\"{CausedBy}\" cannot be removed. {Ledger} uses it as its own. Nothing was saved.");
        }

        [TestCase(Place.First)]
        [TestCase(Place.Second)]
        public async Task A_field_the_Teams_parent_sources_default_holds_in_any_place_cannot_be_removed(Place place)
        {
            await GivenTheTeamsDefaultIs(ListWithCausedBy(place));

            var outcome = await WhenTheAdminRemoves(CausedBy);

            ThenTheRemovalIsRefusedSaying(outcome, $"\"{CausedBy}\" cannot be removed. It is the Teams' Parent sources default. Nothing was saved.");
        }

        [Test]
        public async Task A_Team_that_starts_using_the_field_after_the_save_was_opened_still_blocks_its_removal()
        {
            using var scope = harness.NewScope();
            var saves = scope.ServiceProvider.GetRequiredService<IConnectionSaveService>();
            var handle = await saves.Open(ConnectionId(), CancellationToken.None)
                ?? throw new InvalidOperationException($"The connection {Connection} cannot be opened for a save.");
            handle.Connection.AdditionalFieldDefinitions.RemoveAll(definition => definition.DisplayName == CausedBy);

            await GivenTheTeamOwnsTheList(Ledger, [ParentSourceEntry.Field(CausedById), ParentSourceEntry.TrackerParent]);
            var outcome = await saves.Commit(handle, handle.Connection.ConcurrencyToken, false, CancellationToken.None);

            ThenTheRemovalIsRefusedSaying(outcome, $"\"{CausedBy}\" cannot be removed. {Ledger} uses it as its own. Nothing was saved.");
        }

        private static ParentSourceEntry[] ListWithCausedBy(Place place) => place == Place.First
            ? [ParentSourceEntry.Field(CausedById), ParentSourceEntry.Field(ParentLinkId)]
            : [ParentSourceEntry.Field(ParentLinkId), ParentSourceEntry.Field(CausedById)];

        private async Task GivenTheTeamOwnsTheList(string team, ParentSourceEntry[] entries)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var owner = await context.Teams.SingleAsync(candidate => candidate.Name == team);
            owner.OwnParentSources(ParentSources.Of(entries).List!);
            await context.SaveChangesAsync();
        }

        private async Task GivenTheTeamsDefaultIs(ParentSourceEntry[] entries)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = await context.WorkTrackingSystemConnections.SingleAsync(candidate => candidate.Name == Connection);
            connection.SetParentSourcesDefaultForTeams(ParentSources.Of(entries).List!);
            await context.SaveChangesAsync();
        }

        private async Task<ConnectionSaveOutcome> WhenTheAdminRemoves(string field)
        {
            using var scope = harness.NewScope();
            var saves = scope.ServiceProvider.GetRequiredService<IConnectionSaveService>();
            var handle = await saves.Open(ConnectionId(), CancellationToken.None)
                ?? throw new InvalidOperationException($"The connection {Connection} cannot be opened for a save.");
            handle.Connection.AdditionalFieldDefinitions.RemoveAll(definition => definition.DisplayName == field);
            return await saves.Commit(handle, handle.Connection.ConcurrencyToken, false, CancellationToken.None);
        }

        private void ThenTheRemovalIsRefusedSaying(ConnectionSaveOutcome outcome, string refusal)
        {
            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome.Refused, Is.True,
                $"WHAT: the save removed {CausedBy} although a parent list holds it. WHY: whoever reads that list would follow a field that is not there. HOW: check every place of every list, the defaults' and the Teams' own, before removing a field.");
            Assert.That(AdditionalFieldInUse.Refusal(outcome.FieldsInUse), Is.EqualTo(refusal),
                "WHAT: the refusal names the wrong users. WHY: the admin must learn who still uses the field to change it first. HOW: name each default and each Team that holds the field.");
            Assert.That(FieldNames(), Does.Contain(CausedBy), $"WHAT: the refused save removed {CausedBy}. WHY: a refused save writes nothing. HOW: refuse before storing.");
        }

        private int ConnectionId()
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.AsNoTracking().Single(connection => connection.Name == Connection).Id;
        }

        private List<string> FieldNames()
        {
            using var scope = harness.NewScope();
            return [.. scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Set<AdditionalFieldDefinition>().AsNoTracking().Select(field => field.DisplayName)];
        }

        private static Team ATeam(string name, int connectionId) => new()
        {
            Name = name,
            WorkTrackingSystemConnectionId = connectionId,
            DataRetrievalValue = $"project = {name.ToUpperInvariant()}",
            WorkItemTypes = ["Story", "Bug"],
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
            ThroughputHistory = 30,
        };
    }
}
