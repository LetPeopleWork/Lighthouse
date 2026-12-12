using System.Net;
using System.Text;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What a caller without Premium sees on the wire when adding a Team or a Portfolio would go beyond the free tier:
    /// 403 with a message that names the units in the organisation's own word, plural, or singular for a limit of one.
    /// Below the limit, or with Premium, the free tier does not refuse.
    /// </summary>
    public class FreeTierLimitWireContractTest : WireContractTest
    {
        private bool premium;

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => unchanged.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<ILicenseService>();
                services.AddScoped(_ =>
                {
                    var licence = new Mock<ILicenseService>();
                    licence.Setup(service => service.CanUsePremiumFeatures()).Returns(() => premium);
                    return licence.Object;
                });
            }));

        [SetUp]
        public async Task TheTerminologyIsSeededAndNoPremiumIsHeld()
        {
            premium = false;
            using var scope = NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        [Test]
        public async Task Adding_a_fourth_Team_without_Premium_is_refused_naming_three_Teams()
        {
            await TeamsAreStored(3);

            var answer = await Client.PostAsync("/api/latest/teams", EmptyJson());

            await ThenTheFreeTierRefuses(answer, "Free users can use up to 3 Teams.");
        }

        [Test]
        public async Task Adding_a_fourth_Team_where_the_organisation_says_Squads_names_three_Squads()
        {
            await TeamsAreStored(3);
            await TheOrganisationCallsItsTeams("Squad", "Squads");

            var answer = await Client.PostAsync("/api/latest/teams", EmptyJson());

            await ThenTheFreeTierRefuses(answer, "Free users can use up to 3 Squads.");
        }

        [Test]
        public async Task Adding_a_second_Portfolio_without_Premium_is_refused_naming_one_Portfolio()
        {
            await APortfolioIsStored();

            var answer = await Client.PostAsync("/api/latest/portfolios", EmptyJson());

            await ThenTheFreeTierRefuses(answer, "Free users can use up to 1 Portfolio.");
        }

        [Test]
        public async Task Adding_a_third_Team_without_Premium_is_not_refused_by_the_free_tier()
        {
            await TeamsAreStored(2);

            var answer = await Client.PostAsync("/api/latest/teams", EmptyJson());

            Assert.That(answer.StatusCode, Is.Not.EqualTo(HttpStatusCode.Forbidden), "WHAT: adding a third Team without Premium was answered 403. WHY: a free licence holds three Teams. HOW: refuse only when the Teams already stored are above the route's limit.");
        }

        [Test]
        public async Task Adding_a_fifth_Team_with_Premium_is_not_refused_by_the_free_tier()
        {
            premium = true;
            await TeamsAreStored(4);

            var answer = await Client.PostAsync("/api/latest/teams", EmptyJson());

            Assert.That(answer.StatusCode, Is.Not.EqualTo(HttpStatusCode.Forbidden), "WHAT: adding a fifth Team with Premium was answered 403. WHY: Premium lifts the free-tier limits. HOW: check the limits only without Premium.");
        }

        private static StringContent EmptyJson() => new("{}", Encoding.UTF8, "application/json");

        private async Task TeamsAreStored(int howMany)
        {
            using var scope = NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = AJiraConnection();
            dbContext.WorkTrackingSystemConnections.Add(connection);
            await dbContext.SaveChangesAsync();
            dbContext.Teams.AddRange(Enumerable.Range(1, howMany).Select(number => new Team { Name = $"Team {number}", WorkTrackingSystemConnectionId = connection.Id, DataRetrievalValue = "project = PAY" }));
            await dbContext.SaveChangesAsync();
        }

        private async Task APortfolioIsStored()
        {
            using var scope = NewScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = AJiraConnection();
            dbContext.WorkTrackingSystemConnections.Add(connection);
            await dbContext.SaveChangesAsync();
            dbContext.Portfolios.Add(new Portfolio { Name = "Checkout Revamp", WorkTrackingSystemConnectionId = connection.Id, DataRetrievalValue = "project = PAY" });
            await dbContext.SaveChangesAsync();
        }

        private async Task TheOrganisationCallsItsTeams(string word, string plural)
        {
            using var scope = NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>()
                .Rename(LevelId.Team, new LevelNames(word, plural, "Work Item", "Work Items"));

            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), "the Team level must take the organisation's word before the test can read it back");
        }

        private static WorkTrackingSystemConnection AJiraConnection()
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            connection.Name = "letpeoplework.atlassian.net";
            return connection;
        }

        private static async Task ThenTheFreeTierRefuses(HttpResponseMessage answer, string expected)
        {
            var body = await answer.Content.ReadAsStringAsync();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: the create was answered {(int)answer.StatusCode}. WHY: going beyond the free tier is refused with 403, as before. HOW: answer 403 when the count is above the limit without Premium.");
                Assert.That(body, Is.EqualTo(expected), $"WHAT: the refusal reads '{body}'. WHY: the page shows this text, and it names the units in the organisation's own word. HOW: answer '{expected}'.");
            }
        }
    }
}
