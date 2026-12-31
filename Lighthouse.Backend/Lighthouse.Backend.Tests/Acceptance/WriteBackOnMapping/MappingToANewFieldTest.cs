using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.WriteBackOnMapping
{
    /// <summary>
    /// The settings screen gives a field it has not saved yet a negative placeholder id, so a mapping added in the same
    /// edit arrives pointing at that placeholder. The scenarios run on a database that enforces foreign keys, where a
    /// placeholder that reaches it fails the save.
    /// </summary>
    [TestFixture]
    public class MappingToANewFieldTest
    {
        private const int PlaceholderOfTheNewField = -1;

        private const string NewFieldReference = "customfield_1";

        private ServicePortHarness harness = null!;

        [SetUp]
        public void SetUp()
        {
            var tracker = Mock.Of<IWorkTrackingConnector>(connector =>
                connector.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>()) == Array.Empty<AdditionalFieldDefinition>());

            harness = new ServicePortHarness(services =>
            {
                services.AddOrganisationSetup();
                services.AddScoped<IConnectionCredentials, ConnectionCredentials>();
                services.AddScoped<IConnectionAddress, ConnectionAddress>();
                services.AddScoped<IPredefinedAdditionalFields, PredefinedAdditionalFields>();
                services.AddScoped<IWorkTrackingSystemFactory, WorkTrackingSystemFactory>();
                services.AddSingleton<IOfferedTrackers, OfferedTrackers>();
                services.AddScoped<ConnectionInUsePolicy>();
                services.AddScoped<ConnectionList>();
                services.AddScoped<ConnectionRemoval>();
                services.AddScoped(_ => Mock.Of<ICryptoService>());
                services.AddScoped(_ => Mock.Of<IWorkTrackingConnectorFactory>(trackers => trackers.GetWorkTrackingConnector(WorkTrackingSystems.Jira) == tracker));
                services.AddScoped(_ => Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                services.AddScoped(_ => Mock.Of<IConnectionValidationService>());
                services.AddScoped(_ => Mock.Of<IOAuthCredentialReader>());
                services.AddScoped(_ => Mock.Of<IDomainEventDispatcher>());
            });
        }

        [TearDown]
        public void TearDown() => harness.Dispose();

        [Test]
        public async Task A_save_that_adds_a_field_and_a_mapping_to_it_stores_the_mapping_on_the_new_field()
        {
            var connectionId = await GivenAConnection();
            var edited = await Read(connectionId);
            edited.AdditionalFieldDefinitions!.Add(ANewField());
            edited.WriteBackMappingDefinitions!.Add(AMappingToTheNewField());

            var answer = await Save(edited);

            ThenTheOnlyMappingWritesToTheNewField(answer);
        }

        [Test]
        public async Task A_connection_created_with_a_field_and_a_mapping_to_it_stores_the_mapping_on_the_new_field()
        {
            var created = new WorkTrackingSystemConnectionDto
            {
                Name = "New connection",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                AuthenticationMethodKey = AuthenticationMethodKeys.JiraCloud,
                AdditionalFieldDefinitions = [ANewField()],
                WriteBackMappingDefinitions = [AMappingToTheNewField()],
            };

            var answer = await Create(created);

            ThenTheOnlyMappingWritesToTheNewField(answer);
        }

        [Test]
        public async Task A_stored_mapping_moved_to_a_field_added_in_the_same_save_is_stored_on_the_new_field()
        {
            var connectionId = await GivenAConnection(withAMappingToItsField: true);
            var edited = await Read(connectionId);
            edited.AdditionalFieldDefinitions!.Add(ANewField());
            edited.WriteBackMappingDefinitions!.Single().AdditionalFieldDefinitionId = PlaceholderOfTheNewField;

            var answer = await Save(edited);

            ThenTheOnlyMappingWritesToTheNewField(answer);
        }

        private void ThenTheOnlyMappingWritesToTheNewField(WorkTrackingSystemConnectionDto answer)
        {
            using var scope = harness.NewScope();
            var stored = scope.ServiceProvider.GetRequiredService<IConnectionReader>().Find(answer.Id)!;
            var newField = stored.AdditionalFieldDefinitions.Single(field => field.Reference == NewFieldReference);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(newField.Id, Is.Positive, "The new field must get an id of its own, not keep the placeholder of the settings screen.");
                Assert.That(stored.WriteBackMappingDefinitions.Single().AdditionalFieldDefinitionId, Is.EqualTo(newField.Id),
                    "The stored mapping must name the field the admin picked, or its value is written into another field or nowhere.");
                Assert.That(answer.WriteBackMappingDefinitions!.Single().AdditionalFieldDefinitionId, Is.EqualTo(newField.Id),
                    "The answer must name the stored field, because the settings screen sends it back with the next save.");
            }
        }

        private static AdditionalFieldDefinitionDto ANewField()
            => new() { Id = PlaceholderOfTheNewField, DisplayName = "Forecast", Reference = NewFieldReference };

        private static WriteBackMappingDefinitionDto AMappingToTheNewField()
            => new()
            {
                Id = -1,
                ValueSource = WriteBackValueSource.WorkItemAgeCycleTime,
                AppliesTo = WriteBackAppliesTo.Team,
                AdditionalFieldDefinitionId = PlaceholderOfTheNewField,
            };

        private async Task<int> GivenAConnection(bool withAMappingToItsField = false)
        {
            var field = new AdditionalFieldDefinition { DisplayName = "Existing", Reference = "customfield_existing" };
            var connection = new WorkTrackingSystemConnection
            {
                Name = "Existing connection",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                AuthenticationMethodKey = AuthenticationMethodKeys.JiraCloud,
            };
            connection.AdditionalFieldDefinitions.Add(field);

            if (withAMappingToItsField)
            {
                connection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition
                {
                    ValueSource = WriteBackValueSource.WorkItemAgeCycleTime,
                    AppliesTo = WriteBackAppliesTo.Team,
                    AdditionalFieldDefinition = field,
                });
            }

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();
            return connection.Id;
        }

        private async Task<WorkTrackingSystemConnectionDto> Read(int connectionId)
        {
            using var scope = harness.NewScope();
            return Answered(await OneConnection(scope).GetWorkTrackingSystemConnection(connectionId));
        }

        private async Task<WorkTrackingSystemConnectionDto> Save(WorkTrackingSystemConnectionDto edited)
        {
            using var scope = harness.NewScope();
            return Answered(await OneConnection(scope).UpdateWorkTrackingSystemConnectionAsync(edited.Id, edited));
        }

        private async Task<WorkTrackingSystemConnectionDto> Create(WorkTrackingSystemConnectionDto created)
        {
            using var scope = harness.NewScope();
            var connections = ActivatorUtilities.CreateInstance<WorkTrackingSystemConnectionsController>(scope.ServiceProvider);
            return Answered(await connections.CreateNewWorkTrackingSystemConnectionAsync(created));
        }

        private static WorkTrackingSystemConnectionController OneConnection(IServiceScope scope)
            => ActivatorUtilities.CreateInstance<WorkTrackingSystemConnectionController>(scope.ServiceProvider).AnsweringWithProblemDetails();

        private static WorkTrackingSystemConnectionDto Answered(ActionResult<WorkTrackingSystemConnectionDto> result)
        {
            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>(), "The request must be accepted before its mapping can be judged.");
            return (WorkTrackingSystemConnectionDto)((OkObjectResult)result.Result!).Value!;
        }
    }
}
