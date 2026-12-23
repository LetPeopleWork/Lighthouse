using System.Net;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Lighthouse.Backend.Tests.Contracts.Authorization
{
    /// <summary>
    /// What a script sees when it sends an API key in the X-Api-Key header to a host that requires sign-in: 200 with a
    /// key that signs in, and one and the same 401, headers included, for every wrong one. Which keys sign in is asserted at the port.
    /// </summary>
    public class ApiKeySignInWireContractTest : WireContractTest
    {
        private const string Owner = "oidc|alex-chen";

        private const string ARouteThatNeedsSignIn = "/api/latest/apikeys";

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
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<ILicenseService>();
                    services.AddScoped(_ => Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                });
            });

        [Test]
        public async Task A_new_key_in_the_header_signs_its_owner_in()
        {
            var key = await AKeyOfTheOwner();

            var (status, _, body) = await AskWith(key.PlainTextKey);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status, Is.EqualTo(HttpStatusCode.OK), $"WHAT: a request with a valid key answered {(int)status}. WHY: scripts, the command-line client and MCP clients sign in with this header. HOW: hand the X-Api-Key header to the key service and sign in the owner it answers.");
                Assert.That(body, Does.Contain($"\"id\":{key.Id},"), $"WHAT: the caller was answered {body}, not their own key. WHY: the key acts for its owner. HOW: build the caller from the owner of the key.");
            }
        }

        [Test]
        public async Task Every_wrong_key_in_the_header_gets_the_same_401()
        {
            var key = (await AKeyOfTheOwner()).PlainTextKey;

            var unknownId = await AskWith($"lh_{new string('0', 16)}_{key[^43..]}");
            var wrongSecret = await AskWith(key[..^1] + (key[^1] == 'A' ? 'B' : 'A'));
            var brokenForm = await AskWith(key[..^1]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unknownId.Status, Is.EqualTo(HttpStatusCode.Unauthorized), $"WHAT: a key with an unknown ID answered {(int)unknownId.Status}. WHY: a caller who is not signed in gets 401, never a redirect or a server error. HOW: refuse the sign-in and let the key scheme answer.");
                Assert.That(wrongSecret, Is.EqualTo(unknownId), "WHAT: a wrong secret is answered differently from an unknown ID. WHY: the answer must not tell which IDs exist. HOW: answer every refusal alike.");
                Assert.That(brokenForm, Is.EqualTo(unknownId), "WHAT: a broken key is answered differently from an unknown ID. WHY: a caller learns only that the key is not valid. HOW: answer every refusal alike.");
            }
        }

        private async Task<ApiKeyCreationResult> AKeyOfTheOwner()
        {
            using var scope = NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.UserProfiles.Add(new UserProfile { Subject = Owner, SubjectClaimType = "sub", DisplayName = "Alex Chen" });
            await context.SaveChangesAsync();
            return await scope.ServiceProvider.GetRequiredService<IApiKeyService>().CreateApiKeyAsync("CI", string.Empty, "Alex Chen", Owner);
        }

        private async Task<(HttpStatusCode Status, string Headers, string Body)> AskWith(string plainTextKey)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, ARouteThatNeedsSignIn);
            request.Headers.Add("X-Api-Key", plainTextKey);
            using var response = await Client.SendAsync(request);
            return (response.StatusCode, HeadersOf(response), await response.Content.ReadAsStringAsync());
        }

        private static string HeadersOf(HttpResponseMessage response)
            => string.Join('\n', response.Headers.Concat(response.Content.Headers)
                .Where(header => header.Key != "Date")
                .Select(header => $"{header.Key}: {string.Join(", ", header.Value)}")
                .Order(StringComparer.Ordinal));
    }
}
