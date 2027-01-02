using System.Net;
using Lighthouse.Backend.Configuration;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Moq;

namespace Lighthouse.Backend.Tests.Contracts.Authorization
{
    /// <summary>
    /// What a script sees when it sends an API key in the X-Api-Key header to a host that requires sign-in: 200 with a
    /// key that signs in, and one and the same 401, headers included, for every wrong one. Which keys sign in is asserted at the port.
    /// The same host shows the cookie a browser session gets.
    /// </summary>
    public class ApiKeySignInWireContractTest : WireContractTest
    {
        private const string Owner = "oidc|alex-chen";

        private const string ARouteThatNeedsSignIn = "/api/latest/apikeys";

        private const string ARouteOpenToEveryone = "/api/latest/auth/mode";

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
        public void The_browser_session_cookie_is_not_sent_from_other_sites_and_is_hidden_from_scripts()
        {
            var cookie = Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
                .Get(CookieAuthenticationDefaults.AuthenticationScheme).Cookie.Build(new DefaultHttpContext());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(cookie.SameSite, Is.EqualTo(SameSiteMode.Lax), "WHAT: the session cookie is not SameSite=Lax. WHY: with None another site can act with the session of whoever visits it. HOW: keep Lax on the cookie scheme.");
                Assert.That(cookie.Secure, Is.True, "WHAT: the session cookie may travel over plain HTTP. WHY: whoever reads it is signed in. HOW: keep the secure policy on Always.");
                Assert.That(cookie.HttpOnly, Is.True, "WHAT: scripts can read the session cookie. WHY: an injected script could steal the session. HOW: keep HttpOnly on.");
            }
        }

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

        [Test]
        public async Task A_request_beyond_the_limit_on_slow_checks_gets_429_with_the_wait_on_every_route()
        {
            await AnOldKeyNobodyHasUsed();
            var limits = Services.GetRequiredService<IOptionsMonitor<RateLimitingConfiguration>>().CurrentValue;
            var (wereOn, policy) = (limits.Enabled, limits.Policies.GetValueOrDefault(RateLimitingConfiguration.SlowApiKeyChecksPolicy));
            limits.Enabled = true;
            limits.Policies[RateLimitingConfiguration.SlowApiKeyChecksPolicy] = new FixedWindowPolicyConfiguration { PermitLimit = 1, WindowSeconds = 60 };
            try
            {
                var wrongKey = new string('w', 43);
                await AskWith(wrongKey);

                var onAProtectedRoute = await AskWith(wrongKey);
                var onAnOpenRoute = await AskWith(wrongKey, ARouteOpenToEveryone);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(onAProtectedRoute.Status, Is.EqualTo(HttpStatusCode.TooManyRequests), $"WHAT: a request beyond the limit answered {(int)onAProtectedRoute.Status}. WHY: a script must tell this from a wrong key. HOW: let the key handler write 429 itself.");
                    Assert.That(onAProtectedRoute.Headers, Does.Contain("Retry-After: 60"), "WHAT: the answer does not say how long to wait. WHY: a script would try again at once. HOW: send Retry-After in seconds.");
                    Assert.That(onAnOpenRoute.Status, Is.EqualTo(HttpStatusCode.TooManyRequests), $"WHAT: an open route answered {(int)onAnOpenRoute.Status} to a request beyond the limit. WHY: the answer comes before the route. HOW: end the request in the key handler.");
                    Assert.That(onAnOpenRoute.Headers, Does.Contain("Retry-After: 60"), "WHAT: an open route does not say how long to wait. WHY: a script would try again at once. HOW: send Retry-After in seconds on every route.");
                }
            }
            finally
            {
                limits.Enabled = wereOn;
                if (policy is null)
                {
                    limits.Policies.Remove(RateLimitingConfiguration.SlowApiKeyChecksPolicy);
                }
                else
                {
                    limits.Policies[RateLimitingConfiguration.SlowApiKeyChecksPolicy] = policy;
                }
            }
        }

        private async Task AnOldKeyNobodyHasUsed()
        {
            using var scope = NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.ApiKeys.Add(new ApiKey
            {
                Name = "old",
                OwnerSubject = Owner,
                Salt = Convert.ToBase64String(new byte[16]),
                KeyHash = Convert.ToBase64String(new byte[32]),
            });
            await context.SaveChangesAsync();
        }

        private async Task<ApiKeyCreationResult> AKeyOfTheOwner()
        {
            using var scope = NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.UserProfiles.Add(new UserProfile { Subject = Owner, SubjectClaimType = "sub", DisplayName = "Alex Chen" });
            await context.SaveChangesAsync();
            return await scope.ServiceProvider.GetRequiredService<IApiKeyManagement>().CreateApiKeyAsync("CI", string.Empty, "Alex Chen", Owner);
        }

        private async Task<(HttpStatusCode Status, string Headers, string Body)> AskWith(string plainTextKey, string route = ARouteThatNeedsSignIn)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, route);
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
