using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What a System Admin sees on the wire when creating a Portfolio on a stored connection: a size field that belongs
    /// to the connection is kept and answered with the new Portfolio, and a size field the connection does not have is
    /// refused with portfolio-field-not-on-connection and stores nothing.
    /// </summary>
    public class NewPortfolioOnItsConnectionWireContractTest : WireContractTest
    {
        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged).WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<ILicenseService>();
                services.AddScoped(_ =>
                {
                    var licence = new Mock<ILicenseService>();
                    licence.Setup(service => service.CanUsePremiumFeatures()).Returns(false);
                    return licence.Object;
                });
            }));

        [SetUp]
        public async Task TheLevelsAreBuilt()
        {
            using var scope = NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        [Test]
        public async Task A_new_Portfolio_that_names_a_size_field_of_its_connection_is_created_with_that_field()
        {
            var connection = await AJiraConnectionWithOneAdditionalField();

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync("/api/latest/portfolios", ACheckoutRevamp(connection.Id, connection.FieldId));
            var created = JsonNode.Parse(await response.Content.ReadAsStringAsync())!.AsObject();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"WHAT: creating a Portfolio on a stored connection answered {(int)response.StatusCode}. WHY: the connection holds the field the Portfolio names. HOW: read the connection when judging the field, and keep a field it holds.");
                Assert.That((int?)created["sizeEstimateAdditionalFieldDefinitionId"], Is.EqualTo(connection.FieldId), "WHAT: the created Portfolio does not carry the connection's size field. WHY: the admin chose it. HOW: save the field the setting names.");
                Assert.That(await PortfoliosStored(), Is.EqualTo(1), "WHAT: the created Portfolio is not the only stored one. WHY: one create stores one Portfolio. HOW: save the new Portfolio once.");
            }
        }

        [Test]
        public async Task A_new_Portfolio_that_names_a_size_field_its_connection_does_not_have_is_refused_and_stores_nothing()
        {
            var connection = await AJiraConnectionWithOneAdditionalField();

            using var response = await Client.AsSystemAdmin().PostAsJsonAsync("/api/latest/portfolios", ACheckoutRevamp(connection.Id, connection.FieldId + 1000));
            var refusal = JsonNode.Parse(await response.Content.ReadAsStringAsync())!.AsObject();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), $"WHAT: a Portfolio naming a field its connection lacks was answered {(int)response.StatusCode}. WHY: the field is not the connection's. HOW: refuse with 400 after reading the connection's fields.");
                Assert.That((string?)refusal["code"], Is.EqualTo("portfolio-field-not-on-connection"), "WHAT: the refusal carries another code. WHY: a client tells this refusal from others by its code. HOW: set code portfolio-field-not-on-connection.");
                Assert.That(await PortfoliosStored(), Is.Zero, "WHAT: a refused create stored a Portfolio. WHY: a refusal saves nothing. HOW: decide before writing.");
            }
        }

        private static PortfolioSettingDto ACheckoutRevamp(int connectionId, int sizeFieldId) => new()
        {
            Name = "Checkout Revamp",
            WorkTrackingSystemConnectionId = connectionId,
            DataRetrievalValue = "project = PAY",
            WorkItemTypes = ["Epic"],
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
            SizeEstimateSource = SettingSource.Own,
            SizeEstimateAdditionalFieldDefinitionId = sizeFieldId,
        };

        private async Task<(int Id, int FieldId)> AJiraConnectionWithOneAdditionalField()
        {
            using var scope = NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            connection.Name = "letpeoplework.atlassian.net";
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { DisplayName = "Story Points", Reference = "customfield_10016" });
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();

            return (connection.Id, connection.AdditionalFieldDefinitions.Single().Id);
        }

        private async Task<int> PortfoliosStored()
        {
            using var scope = NewScope();
            return await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.CountAsync();
        }
    }
}
