using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Contracts.Forecasting
{
    /// <summary>
    /// What a caller sees on the wire for a Team's Feature WIP: a save or a create asking for a Feature WIP of 0 is
    /// answered 400 with a code naming why, and nothing is saved; the old auto-adjust field is still accepted, may be
    /// left out, and always reads false.
    /// </summary>
    public class FeatureWipWireContractTest : WireContractTest
    {
        private const string RefusedCode = "team-feature-wip-refused";

        private static readonly string[] OnlyPayments = ["Payments"];

        private int payments;

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => unchanged.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<ILicenseService>();
                services.AddScoped(_ => PortDoubles.PremiumLicence());
                services.RemoveAll<IWorkTrackingConnectorFactory>();
                services.AddSingleton(ATrackerThatAcceptsEverySetting());
            }));

        [SetUp]
        public async Task TeamPaymentsTakesOnTwoFeaturesAtOnce()
        {
            using var scope = NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            dbContext.WorkTrackingSystemConnections.Add(connection);
            await dbContext.SaveChangesAsync();

            var team = new Team
            {
                Name = "Payments",
                WorkTrackingSystemConnectionId = connection.Id,
                DataRetrievalValue = "project = PAY",
                WorkItemTypes = ["User Story", "Bug"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
                FeatureWIP = 2,
            };
            dbContext.Teams.Add(team);
            await dbContext.SaveChangesAsync();
            payments = team.Id;
        }

        [Test]
        public async Task Saving_a_Feature_WIP_of_0_is_answered_400_with_its_code_and_saves_nothing()
        {
            var settings = await SettingsOfPayments();
            settings["featureWIP"] = 0;

            using var response = await Put(settings);
            var problem = await ProblemIn(response);
            var after = await SettingsOfPayments();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                    $"WHAT: the save answered {(int)response.StatusCode}. WHY: a Feature WIP is a whole number of at least 1. HOW: answer 400 before saving.");
                Assert.That(problem?["code"]?.GetValue<string>(), Is.EqualTo(RefusedCode),
                    $"WHAT: the refusal carries code {problem?["code"]?.ToJsonString() ?? "none"}. WHY: the settings page and the clients tell this refusal from others by its code. HOW: set code {RefusedCode}.");
                Assert.That(after["featureWIP"]?.GetValue<int>(), Is.EqualTo(2),
                    $"WHAT: after the refused save Payments reads featureWIP {after["featureWIP"]?.ToJsonString()}. WHY: a refused save saves nothing. HOW: refuse before saving.");
            }
        }

        [Test]
        public async Task Creating_a_Team_with_a_Feature_WIP_of_0_is_answered_400_with_its_code_and_creates_no_Team()
        {
            var settings = await SettingsOfPayments();
            settings["id"] = 0;
            settings["name"] = "Onboarding";
            settings["featureWIP"] = 0;

            using var response = await Client.PostAsync("/api/latest/teams", Json(settings));
            var problem = await ProblemIn(response);
            var teams = await Client.GetFromJsonAsync<JsonArray>("/api/latest/teams");
            var names = teams!.Select(team => team?["name"]?.GetValue<string>()).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                    $"WHAT: the create answered {(int)response.StatusCode}. WHY: a Feature WIP is a whole number of at least 1. HOW: answer 400 before creating.");
                Assert.That(problem?["code"]?.GetValue<string>(), Is.EqualTo(RefusedCode),
                    $"WHAT: the refusal carries code {problem?["code"]?.ToJsonString() ?? "none"}. WHY: the wizard and the clients tell this refusal from others by its code. HOW: set code {RefusedCode}.");
                Assert.That(names, Is.EqualTo(OnlyPayments),
                    $"WHAT: after the refused create the Teams are [{string.Join(", ", names)}]. WHY: a refused create creates no Team. HOW: refuse before creating.");
            }
        }

        [Test]
        public async Task A_save_still_sending_the_old_auto_adjust_field_as_true_is_saved_and_reads_it_as_false()
        {
            var settings = await SettingsOfPayments();
            settings["automaticallyAdjustFeatureWIP"] = true;

            using var response = await Put(settings);
            var after = await SettingsOfPayments();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                    $"WHAT: the save answered {(int)response.StatusCode}. WHY: clients that still send the old field keep saving. HOW: accept the field and ignore it.");
                Assert.That(after["automaticallyAdjustFeatureWIP"]?.GetValue<bool>(), Is.False,
                    $"WHAT: the settings read automaticallyAdjustFeatureWIP {after["automaticallyAdjustFeatureWIP"]?.ToJsonString() ?? "absent"}. WHY: no Team adjusts its Feature WIP any more, and the field stays for the clients that read it. HOW: answer false.");
            }
        }

        [Test]
        public async Task A_save_leaving_out_the_old_auto_adjust_field_is_saved()
        {
            var settings = await SettingsOfPayments();
            settings.Remove("automaticallyAdjustFeatureWIP");
            settings["featureWIP"] = 3;

            using var response = await Put(settings);
            var after = await SettingsOfPayments();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                    $"WHAT: the save without automaticallyAdjustFeatureWIP answered {(int)response.StatusCode}. WHY: new clients no longer send the old field. HOW: do not require it.");
                Assert.That(after["featureWIP"]?.GetValue<int>(), Is.EqualTo(3),
                    $"WHAT: after the save Payments reads featureWIP {after["featureWIP"]?.ToJsonString()}. WHY: a save with a Feature WIP of 3 keeps 3. HOW: save the Feature WIP that was sent.");
            }
        }

        private async Task<JsonObject> SettingsOfPayments()
            => (await Client.GetFromJsonAsync<JsonObject>($"/api/latest/teams/{payments}/settings"))!;

        private Task<HttpResponseMessage> Put(JsonObject settings) => Client.PutAsync($"/api/latest/teams/{payments}", Json(settings));

        private static StringContent Json(JsonObject settings) => new(settings.ToJsonString(), Encoding.UTF8, "application/json");

        private static async Task<JsonNode?> ProblemIn(HttpResponseMessage response)
        {
            var body = await response.Content.ReadAsStringAsync();
            try
            {
                return string.IsNullOrWhiteSpace(body) ? null : JsonNode.Parse(body);
            }
            catch (System.Text.Json.JsonException)
            {
                return null;
            }
        }

        private static IWorkTrackingConnectorFactory ATrackerThatAcceptsEverySetting()
        {
            var tracker = new Mock<IWorkTrackingConnector>();
            tracker.Setup(each => each.ValidateTeamSettings(It.IsAny<TeamOnItsConnection>())).ReturnsAsync(new ConnectionValidationResult { IsValid = true });
            var trackers = new Mock<IWorkTrackingConnectorFactory>();
            trackers.Setup(each => each.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(tracker.Object);
            return trackers.Object;
        }
    }
}
