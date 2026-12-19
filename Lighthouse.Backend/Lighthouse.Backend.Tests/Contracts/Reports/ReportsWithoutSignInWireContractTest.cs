using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.Seeding;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Contracts.Reports
{
    /// <summary>
    /// A Community instance runs without sign-in. A caller who never signed in is not stopped by the report routes,
    /// so the guard on creating a report must let an anonymous request through. Who may do what once access rules
    /// are on is pinned in the Reports wire contract; that everybody may with them off is pinned at the access port.
    /// </summary>
    public class ReportsWithoutSignInWireContractTest : WireContractTest
    {
        [Test]
        public async Task An_anonymous_caller_creates_a_report_on_a_Team()
        {
            var team = await ATeam();
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/latest/teams/{team}/reports")
            {
                Content = new StringContent(AReport().ToJsonString(), Encoding.UTF8, "application/json"),
            };

            using var created = await Client.SendAsync(request);

            Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created), $"WHAT: an anonymous create was answered {(int)created.StatusCode}: {await created.Content.ReadAsStringAsync()}. WHY: without sign-in whoever reaches the instance makes reports. HOW: guard the POST with write access on the Team, which the access service grants to everybody while the rules are off.");
        }

        private static JsonObject AReport() => new()
        {
            ["templateKey"] = "then-and-now",
            ["name"] = "Engagement start",
            ["shownMetricKeys"] = new JsonArray("cycle-time"),
            ["thenAndNow"] = new JsonObject { ["thenEndDate"] = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-120).ToString("yyyy-MM-dd"), ["thenLengthDays"] = 30 },
        };

        private async Task<int> ATeam()
        {
            using var scope = NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }

            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var team = new Team
            {
                Name = "Lightspeed",
                StoredOn = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira },
                DataRetrievalValue = "project = LIGHTSPEED",
                DoneItemsCutoffDays = 365,
            };
            context.Teams.Add(team);
            await context.SaveChangesAsync();
            return team.Id;
        }
    }
}
