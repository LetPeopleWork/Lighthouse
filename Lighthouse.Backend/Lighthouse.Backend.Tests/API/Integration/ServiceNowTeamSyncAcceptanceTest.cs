using System.Net;
using System.Net.Http.Json;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ServiceNow;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.API.Integration
{
    /// <summary>What an admin is told over HTTP when a unit's ServiceNow query is checked, asked of a ServiceNow that runs in the test.</summary>
    [Category("epic-5513-servicenow")]
    public class ServiceNowTeamSyncAcceptanceTest : IntegrationTestBase
    {
        private const string TeamsOwnQuery = "assignment_group.name=Service Desk^active=true";

        private LocalServiceNowInstance instance;

        [SetUp]
        public void StartInstance()
        {
            instance = LocalServiceNowInstance.Start();
        }

        [TearDown]
        public void StopInstance()
        {
            instance?.Dispose();
        }

        // The walking skeleton, driven the way the flow coach drives it: paste a query into the team
        // settings page, press Validate, and be told the settings are good.
        [Test]
        public async Task AFlowCoachPointingATeamAtTheirOwnServiceNowQuery_IsToldTheirSettingsAreGood()
        {
            instance.MatchesForAQuery = 2;
            var connectionId = await GivenAServiceNowConnection();

            var response = await Client.PostAsJsonAsync("/api/latest/teams/validate", TeamSettings(connectionId, TeamsOwnQuery));
            var verdict = await ReadVerdict(response);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), verdict.Message);
                Assert.That(verdict.IsValid, Is.True);
            }
        }

        // ServiceNow drops
        // a query term naming a field the table does not have and answers with the whole table. The
        // flow coach finds out on the settings page instead of by trusting a Throughput chart drawn
        // over every incident in the instance.
        [Test]
        public async Task AFlowCoachWhoseQueryTheInstanceSilentlyIgnored_IsStoppedOnTheSettingsPage()
        {
            // The two settings are independent: this query would legitimately select two of the
            // five records, and the instance drops the term and answers with all five anyway. Both
            // have to be set, or the scenario passes because nothing filtered rather than because
            // Lighthouse noticed.
            instance.MatchesForAQuery = 2;
            instance.IgnoresTheQuery = true;
            var connectionId = await GivenAServiceNowConnection();

            var response = await Client.PostAsJsonAsync(
                "/api/latest/teams/validate", TeamSettings(connectionId, "not_a_real_field=whatever"));
            var verdict = await ReadVerdict(response);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(verdict.Code, Is.EqualTo("query_matches_whole_table"));
                Assert.That(verdict.Message, Does.Contain(ServiceNowReadScope.RootTable));
            }
        }

        private async Task<int> GivenAServiceNowConnection()
        {
            var connectionRepository = ServiceProvider.GetRequiredService<IRepository<WorkTrackingSystemConnection>>();
            var connection = instance.AConnection();

            connectionRepository.Add(connection);
            await connectionRepository.Save();

            return connection.Id;
        }

        private static TeamSettingDto TeamSettings(int connectionId, string query)
        {
            return new TeamSettingDto
            {
                Name = "Service Desk",
                DataRetrievalValue = query,
                WorkItemTypes = ["incident"],
                WorkTrackingSystemConnectionId = connectionId,
                ToDoStates = ["New"],
                DoingStates = ["In Progress"],
                DoneStates = ["Resolved", "Closed"],
                ThroughputHistory = 30,
                DoneItemsCutoffDays = 365,
            };
        }

        private static async Task<ConnectionValidationResult> ReadVerdict(HttpResponseMessage response)
        {
            return await response.Content.ReadFromJsonAsync<ConnectionValidationResult>()
                   ?? new ConnectionValidationResult();
        }
    }
}
