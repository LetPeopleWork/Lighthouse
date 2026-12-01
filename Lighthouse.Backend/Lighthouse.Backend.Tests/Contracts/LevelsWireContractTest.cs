using System.Net;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Contracts
{
    /// <summary>
    /// What a browser reads from the levels route: any signed-in user, not only an admin, gets the levels in their
    /// order with the names the Levels box shows, under both API versions; a signed-out caller is turned away; and
    /// before the start-up step has built the levels the route answers 503 with the code levels-not-built, never an
    /// empty list that would read as an organization without levels.
    /// </summary>
    public class LevelsWireContractTest : WireContractTest
    {
        private static readonly int?[] TheOrdinals = [1, 2];

        private static readonly string[] TheLevelKeys = ["Team", "Portfolio"];

        private static readonly string[] TheSeededNames = ["Team · Teams / Work Item · Work Items", "Portfolio · Portfolios / Feature · Features"];

        private static readonly string[] TheNamesOfALevel = ["level", "ordinal", "unitSingular", "unitPlural", "itemSingular", "itemPlural"];

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => TestWebApplicationFactory<Program>.WithTestAuthentication(unchanged);

        [TestCase("/api/latest/levels")]
        [TestCase("/api/v1/levels")]
        public async Task A_signed_in_user_who_is_no_admin_reads_the_two_levels_in_their_order(string route)
        {
            await GivenTheApplicationHasStarted();

            using var response = await Client.AsViewer().GetAsync(route);
            var body = await response.Content.ReadAsStringAsync();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"WHAT: GET {route} answered {(int)response.StatusCode} {body} to a signed-in viewer. WHY: the Levels box shows every signed-in user the structure Lighthouse holds. HOW: add GET levels on the levels controller under both versions, signed-in only.");
            var levels = JsonNode.Parse(body) as JsonArray;
            Assert.That(levels, Is.Not.Null, $"WHAT: GET {route} answered {body}. WHY: the browser parses the levels as a list. HOW: answer the levels as a JSON array.");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(levels!.Select(level => level!["ordinal"]?.GetValue<int>()), Is.EqualTo(TheOrdinals),
                    $"WHAT: the levels came as {body}. WHY: an installation holds two levels and the box lists them by number. HOW: answer them in ordinal order.");
                Assert.That(levels.Select(level => level!["level"]?.GetValue<string>()), Is.EqualTo(TheLevelKeys),
                    $"WHAT: the levels came as {body}. WHY: later writes address a level by the stored key the read gives. HOW: answer each level's key as level.");
                Assert.That(levels.Select(level => level!.AsObject().Select(member => member.Key)), Has.All.SupersetOf(TheNamesOfALevel),
                    $"WHAT: the levels came as {body}. WHY: the browser reads level, ordinal and the four names of each level. HOW: serialise the level views with those names.");
                Assert.That(levels.Select(level => $"{level!["unitSingular"]} · {level["unitPlural"]} / {level["itemSingular"]} · {level["itemPlural"]}"),
                    Is.EqualTo(TheSeededNames),
                    $"WHAT: the levels came as {body}. WHY: a fresh install names its levels with the seeded words, which the box shows. HOW: answer the names the levels hold.");
            }
        }

        [Test]
        public async Task A_signed_out_caller_is_turned_away()
        {
            await GivenTheApplicationHasStarted();

            using var response = await Client.AsAnonymous().GetAsync("/api/latest/levels");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized).Or.EqualTo(HttpStatusCode.Forbidden),
                $"WHAT: GET levels answered {(int)response.StatusCode} to a signed-out caller. WHY: the levels are for signed-in users. HOW: mark the route signed-in only.");
        }

        [Test]
        public async Task Before_the_levels_are_built_the_read_is_answered_503_levels_not_built()
        {
            await GivenTheLevelsAreNotBuilt();

            using var response = await Client.AsViewer().GetAsync("/api/latest/levels");
            var body = await response.Content.ReadAsStringAsync();
            var problem = string.IsNullOrWhiteSpace(body) || !body.TrimStart().StartsWith('{') ? null : JsonNode.Parse(body);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable),
                    $"WHAT: GET levels before the levels are built answered {(int)response.StatusCode} {body}. WHY: the box must show its failure look, not an organization with no levels. HOW: answer the not-built read 503.");
                Assert.That(problem?["code"]?.GetValue<string>(), Is.EqualTo("levels-not-built"),
                    $"WHAT: the refusal carries code {problem?["code"]?.ToJsonString() ?? "none"}. WHY: a caller tells this refusal from others by its code. HOW: set code levels-not-built with a message saying the start-up step builds the levels.");
            }
        }

        private async Task GivenTheApplicationHasStarted()
        {
            using var scope = NewScope();
            foreach (var seeder in scope.ServiceProvider.GetServices<ISeeder>())
            {
                await seeder.Seed();
            }
        }

        private async Task GivenTheLevelsAreNotBuilt()
        {
            using var scope = NewScope();
            var read = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().Structure(CancellationToken.None);
            Assert.That(read, Is.InstanceOf<StructureRead.NotMigrated>(),
                $"Setting up the scenario: the scenario's fresh database already holds levels ({read}), so it cannot show the answer before they are built.");
        }
    }
}
