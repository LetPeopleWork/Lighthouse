using System.Net;
using System.Text;
using System.Text.Json;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;
using Serilog.Extensions.Logging;

namespace Lighthouse.Backend.Tests.Contracts.Reports
{
    /// <summary>
    /// What a caller of the GraphQL address meets before and around the schema, on a host that requires sign-in: who is let
    /// in, blocked mode, and requests in a form the address does not take. What the schema answers is asserted at the port.
    /// </summary>
    public class GraphQlAddressWireContractTest : WireContractTest
    {
        private const string Address = "/api/graphql";

        private const string Admin = "oidc|alex-chen";

        private const string Reader = "oidc|ines-moreau";

        private const int MostBytesTaken = 100 * 1024;

        private readonly ALicence licence = new();

        private readonly CapturedLogMessages log = new();

        private int unitOfTheReader;

        private int anotherUnit;

        private string keyOfTheReader = string.Empty;

        protected override WebApplicationFactory<Program> AdjustTheHost(TestWebApplicationFactory<Program> unchanged)
            => unchanged.WithWebHostBuilder(builder =>
            {
                builder.UseSetting("Authentication:Enabled", "true");
                builder.UseSetting("Authentication:Authority", "https://idp.example.test");
                builder.UseSetting("Authentication:ClientId", "lighthouse-test");
                builder.UseSetting("Authentication:ClientSecret", "test-secret");
                builder.UseSetting("Authentication:MetadataAddress", "https://idp.example.test/.well-known/openid-configuration");
                builder.UseSetting("Authentication:RequireHttpsMetadata", "false");
                builder.UseSetting("Authentication:AllowedOrigins:0", "https://lighthouse.test");
                builder.UseSetting("Authorization:Enabled", "true");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<ILicenseService>();
                    services.AddSingleton(licence.Service);

                    // Lighthouse logs through Serilog, which passes over an added logger provider.
                    services.RemoveAll<ILoggerFactory>();
                    services.AddSingleton<ILoggerFactory>(_ => new SerilogLoggerFactory(new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(log).CreateLogger(), dispose: true));
                });
            });

        [SetUp]
        public async Task GiveTheReaderOneOfTwoUnitsAndAnApiKey()
        {
            licence.IsPremium = true;
            log.Clear();
            using var scope = NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var admin = new UserProfile { Subject = Admin, SubjectClaimType = "sub", DisplayName = "Alex Chen" };
            var reader = new UserProfile { Subject = Reader, SubjectClaimType = "sub", DisplayName = "Ines Moreau" };
            var connection = new WorkTrackingSystemConnection { Name = "Jira", WorkTrackingSystem = WorkTrackingSystems.Jira };
            var own = new Team { Name = "Checkout", StoredOn = connection, DataRetrievalValue = "project = PAY" };
            var other = new Team { Name = "Payments", StoredOn = connection, DataRetrievalValue = "project = PAY" };
            context.AddRange(admin, reader, own, other);
            await context.SaveChangesAsync();
            (unitOfTheReader, anotherUnit) = (own.Id, other.Id);

            var access = scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>();
            await access.GrantSystemAdminAsync(admin.Id);
            await access.SetTeamMemberRoleAsync(reader.Id, own.Id, UserRole.Viewer);
            keyOfTheReader = (await scope.ServiceProvider.GetRequiredService<IApiKeyService>().CreateApiKeyAsync("CI", string.Empty, "Ines Moreau", Reader)).PlainTextKey;
        }

        [Test]
        public async Task A_key_reads_what_its_owner_may_read_and_a_caller_with_no_key_or_a_wrong_one_is_not_signed_in()
        {
            var own = await Ask(keyOfTheReader, TheReportsOf(unitOfTheReader));
            var other = await Ask(keyOfTheReader, TheReportsOf(anotherUnit));
            var withoutKey = await Ask(null, TheReportsOf(unitOfTheReader));
            var wrongKey = await Ask(keyOfTheReader[..^1], TheReportsOf(unitOfTheReader));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(own, Is.EqualTo(new Answer(HttpStatusCode.OK, "application/json", NoReportsYetOf(unitOfTheReader))), "WHAT: a valid API key does not read the reports of its owner's unit. WHY: scripts sign in with a key. HOW: map the address, run the schema with the signed-in caller, and answer 200 with application/json.");
                Assert.That((other.Status, other.Body.Contains("\"not-allowed\"", StringComparison.Ordinal)), Is.EqualTo((HttpStatusCode.OK, true)), $"WHAT: the key was answered {other} for a unit its owner has no right on. WHY: a key gives what its owner may read and nothing more. HOW: hand the caller of the request to the schema.");
                Assert.That(withoutKey.Status, Is.EqualTo(HttpStatusCode.Unauthorized), $"WHAT: a caller who is not signed in was answered {(int)withoutKey.Status}. WHY: sign-in is on. HOW: leave the address under the rule that every address needs sign-in.");
                Assert.That(wrongKey.Status, Is.EqualTo(HttpStatusCode.Unauthorized), $"WHAT: a wrong key was answered {(int)wrongKey.Status}. WHY: it signs nobody in. HOW: leave the address under the rule that every address needs sign-in.");
            }
        }

        [Test]
        public async Task In_blocked_mode_the_address_refuses_as_the_other_addresses_do()
        {
            licence.IsPremium = false;

            var refused = await Ask(keyOfTheReader, TheReportsOf(unitOfTheReader));
            var refusedElsewhere = await Send(keyOfTheReader, new HttpRequestMessage(HttpMethod.Get, "/api/latest/apikeys"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refused.Status, Is.EqualTo(HttpStatusCode.Forbidden), $"WHAT: in blocked mode the address answered {(int)refused.Status}. WHY: sign-in is on and no premium license covers it, so nothing may be read. HOW: put the blocked-mode check in front of the address.");
                Assert.That(refused.Body, Is.EqualTo("Access denied: Premium license required for authentication feature."), "WHAT: the refusal says something else. WHY: the caller learns why nothing can be read. HOW: answer the one text that blocked mode has.");
                Assert.That((refused.Status, refused.Body), Is.EqualTo((refusedElsewhere.Status, refusedElsewhere.Body)), $"WHAT: an older address, the list of the caller's own keys, refuses with {refusedElsewhere}, this one with {refused}. WHY: a caller must recognise blocked mode on both. HOW: read status and text from the same place.");
            }
        }

        [Test]
        public async Task Only_a_JSON_body_that_is_posted_reaches_the_schema()
        {
            var query = TheReportsOf(unitOfTheReader);

            var read = await Send(keyOfTheReader, new HttpRequestMessage(HttpMethod.Get, $"{Address}?query={Uri.EscapeDataString("{ __typename }")}"));
            var asPlainText = await Ask(keyOfTheReader, query, "text/plain");
            var severalAtOnce = await Ask(keyOfTheReader, $"[{query}]");
            var tooLarge = await Ask(keyOfTheReader, query.PadRight(MostBytesTaken + 1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.Status, Is.EqualTo(HttpStatusCode.MethodNotAllowed), $"WHAT: a GET was answered {(int)read.Status}. WHY: a query in a link could be cached or sent by another site. HOW: take POST only.");
                Assert.That(asPlainText.Status, Is.EqualTo(HttpStatusCode.UnsupportedMediaType), $"WHAT: a plain-text body was answered {(int)asPlainText.Status}. WHY: another site can send plain text and forms with a person's cookie without asking first. HOW: take application/json only.");
                Assert.That((severalAtOnce.Status, severalAtOnce.MediaType), Is.EqualTo((HttpStatusCode.BadRequest, "application/json")), $"WHAT: several requests in one array were answered {severalAtOnce}. WHY: the address takes one request. HOW: refuse the body with 400 before the schema runs.");
                Assert.That(MessagesIn(severalAtOnce.Body), Has.Count.EqualTo(1).And.All.Not.Empty, $"WHAT: the refused body was answered with {severalAtOnce.Body}. WHY: GraphQL clients look for a list of errors with messages. HOW: write the refusal in that shape.");
                Assert.That((tooLarge.Status, tooLarge.MediaType), Is.EqualTo((HttpStatusCode.RequestEntityTooLarge, "application/json")), $"WHAT: a body one byte above the limit was answered {tooLarge}. WHY: the caller must learn that the request is too large, not that it is badly written. HOW: answer with the status the reading of the body gives.");
                Assert.That(MessagesIn(tooLarge.Body), Has.Count.EqualTo(1).And.All.Not.Empty, $"WHAT: the too large body was answered with {tooLarge.Body}. WHY: GraphQL clients look for a list of errors with messages. HOW: write every refusal in that shape.");
                Assert.That(severalAtOnce.Body, Does.Not.Contain("Exception").And.Not.Contain("System."), "WHAT: the refusal shows internals. WHY: they help an attacker and nobody else. HOW: write a text of our own, never the text of an exception.");
            }
        }

        [Test]
        public async Task The_log_names_the_operation_but_never_repeats_a_text_that_is_no_name()
        {
            await Ask(keyOfTheReader, TheReportsOf(unitOfTheReader));
            await Ask(keyOfTheReader, JsonSerializer.Serialize(new { query = "{ __typename }", operationName = "Checkout\nForged entry" }));
            var logged = log.AtOrAbove(LogEventLevel.Verbose);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(logged, Has.Some.Contains("UnitReports"), "WHAT: no log entry names the operation. WHY: every screen asks the same address, so the name is how an operator finds the slow or failing one. HOW: log the name of each request.");
                Assert.That(logged, Has.Some.Contains("unnamed").And.None.Contains("Forged entry"), "WHAT: the log repeats a text the caller made up. WHY: with a line break in it a caller could forge log entries. HOW: log the cleaned name, never the one that was sent.");
            }
        }

        private static string TheReportsOf(int unit)
            => JsonSerializer.Serialize(new { query = "query UnitReports($number: Int!) { unit(level: 1, number: $number) { number reports { reports { name } } } }", operationName = "UnitReports", variables = new { number = unit } });

        private static string NoReportsYetOf(int unit)
            => JsonSerializer.Serialize(new { data = new { unit = new { number = unit, reports = new { reports = Array.Empty<string>() } } } });

        private static List<string?> MessagesIn(string body)
            => body.StartsWith('{') && JsonElement.Parse(body).TryGetProperty("errors", out var errors)
                ? [.. errors.EnumerateArray().Select(error => error.GetProperty("message").GetString())]
                : [];

        private Task<Answer> Ask(string? key, string body, string mediaType = "application/json")
            => Send(key, new HttpRequestMessage(HttpMethod.Post, Address) { Content = new StringContent(body, Encoding.UTF8, mediaType) });

        private async Task<Answer> Send(string? key, HttpRequestMessage request)
        {
            using (request)
            {
                if (key is not null)
                {
                    request.Headers.Add("X-Api-Key", key);
                }

                using var response = await Client.SendAsync(request);
                return new Answer(response.StatusCode, response.Content.Headers.ContentType?.MediaType, await response.Content.ReadAsStringAsync());
            }
        }

        private sealed record Answer(HttpStatusCode Status, string? MediaType, string Body);

        /// <summary>A licence a scenario can take away while the host runs, which is what puts it in blocked mode.</summary>
        private sealed class ALicence
        {
            public ALicence()
            {
                var service = new Moq.Mock<ILicenseService>();
                service.Setup(licence => licence.CanUsePremiumFeatures()).Returns(() => IsPremium);
                Service = service.Object;
            }

            public bool IsPremium { get; set; } = true;

            public ILicenseService Service { get; }
        }
    }
}
