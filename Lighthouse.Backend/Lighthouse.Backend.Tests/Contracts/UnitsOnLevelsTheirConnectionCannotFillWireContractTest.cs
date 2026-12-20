using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What a System Admin sees on the wire when an upper unit on the third level is given a connection whose tracker
    /// cannot fill that level: creating the unit and changing its connection are both answered 409 with the code
    /// level-not-filled-by-connection, and nothing is saved.
    /// </summary>
    public class UnitsOnLevelsTheirConnectionCannotFillWireContractTest : WireContractTest
    {
        private const string Refusal = "level-not-filled-by-connection";

        private const string UnitsOfTheThirdLevel = "/api/latest/levels/3/units";

        private int jira;

        private int linear;

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged).WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<ILicenseService>();
                services.AddScoped(_ => PortDoubles.PremiumLicence());
            }));

        [SetUp]
        public async Task TheInstanceHoldsThreeLevelsAndAJiraAndALinearConnection()
        {
            using var scope = NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var factory = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance);
            var jiraConnection = factory.CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            jiraConnection.Name = "letpeoplework.atlassian.net";
            var linearConnection = factory.CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Linear);
            linearConnection.Name = "linear.app/letpeoplework";
            dbContext.WorkTrackingSystemConnections.AddRange(jiraConnection, linearConnection);
            await dbContext.SaveChangesAsync();
            (jira, linear) = (jiraConnection.Id, linearConnection.Id);

            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }

            var added = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(new LevelNames("Layer", "Layers", "Goal", "Goals"));
            Assert.That(added.GetType().Name, Is.EqualTo(nameof(LevelWriteOutcome.Done)), $"Setting up the scenario: adding the third level answered {added}.");
        }

        [Test]
        public async Task Creating_an_upper_unit_on_a_level_its_connection_cannot_fill_is_answered_409_and_stores_nothing()
        {
            using var response = await Client.AsSystemAdmin().PostAsJsonAsync(UnitsOfTheThirdLevel, ACheckoutOn(linear));

            using var _ = Assert.EnterMultipleScope();
            await ThenTheRefusalIsAnswered(response, "creating an upper unit on the third level with a Linear connection");
            Assert.That(await UpperUnitsStored(), Is.Zero,
                "WHAT: a refused create stored an upper unit. WHY: a refusal saves nothing. HOW: decide before writing.");
        }

        [Test]
        public async Task Changing_an_upper_units_connection_to_one_that_cannot_fill_its_level_is_answered_409_and_keeps_its_connection()
        {
            using var created = await Client.AsSystemAdmin().PostAsJsonAsync(UnitsOfTheThirdLevel, ACheckoutOn(jira));
            Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"Setting up the scenario: creating the unit on a Jira connection answered {(int)created.StatusCode}.");
            var unit = JsonNode.Parse(await created.Content.ReadAsStringAsync())!.AsObject();
            unit["workTrackingSystemConnectionId"] = linear;

            using var response = await Client.AsSystemAdmin().PutAsync($"{UnitsOfTheThirdLevel}/{(int)unit["id"]!}", new StringContent(unit.ToJsonString(), Encoding.UTF8, "application/json"));

            using var _ = Assert.EnterMultipleScope();
            await ThenTheRefusalIsAnswered(response, "changing a third-level unit to a Linear connection");
            Assert.That(await ConnectionOfTheStoredUnit(), Is.EqualTo(jira),
                "WHAT: a refused change moved the unit to another connection. WHY: a refusal saves nothing. HOW: decide before writing.");
        }

        private static async Task ThenTheRefusalIsAnswered(HttpResponseMessage response, string what)
        {
            var body = await response.Content.ReadAsStringAsync();
            var problem = string.IsNullOrWhiteSpace(body) ? null : JsonNode.Parse(body) as JsonObject;
            using var _ = Assert.EnterMultipleScope();
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict),
                $"WHAT: {what} answered {(int)response.StatusCode} {body}. WHY: the state of the instance, not the request, forbids it, like the other refusals of a write. HOW: answer 409 Conflict.");
            Assert.That(problem?["code"]?.GetValue<string>(), Is.EqualTo(Refusal),
                $"WHAT: the refusal reads {body}. WHY: the form and the clients tell this refusal apart by its code. HOW: set code {Refusal}.");
        }

        private static PortfolioSettingDto ACheckoutOn(int connection) => new()
        {
            Name = "Checkout Revamp",
            WorkTrackingSystemConnectionId = connection,
            DataRetrievalValue = "project = PAY",
            WorkItemTypes = [],
            ToDoStates = ["To Do"],
            DoingStates = ["In Progress"],
            DoneStates = ["Done"],
        };

        private async Task<int> UpperUnitsStored()
        {
            using var scope = NewScope();
            return await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.CountAsync();
        }

        private async Task<int> ConnectionOfTheStoredUnit()
        {
            using var scope = NewScope();
            return await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Select(each => each.WorkTrackingSystemConnectionId).SingleAsync();
        }
    }
}
