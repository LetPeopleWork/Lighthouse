using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Lighthouse.Backend.Configuration;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ApiKeys
{
    /// <summary>
    /// Keys as an earlier version stored them, on a clock the scenario moves and with a limit on slow checks the
    /// scenario chooses. The real key service runs over a database of its own and no web host. Every sign-in is a
    /// request of its own.
    /// </summary>
    internal sealed class SlowKeyCheckScenario : IDisposable
    {
        public const string Alex = "oidc|alex-chen";

        private const string ASaltNobodyCanRead = "!no salt!";

        private readonly FakeTimeProvider clock = new(TestToday.FrozenNow);

        private readonly ServicePortHarness harness;

        public SlowKeyCheckScenario(int slowChecksPerMinute)
        {
            harness = new ServicePortHarness(services =>
            {
                services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = true }));
                services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                services.AddSingleton<TimeProvider>(clock);
                services.Configure<RateLimitingConfiguration>(limits => limits.Policies["SlowApiKeyChecks"] =
                    new FixedWindowPolicyConfiguration { PermitLimit = slowChecksPerMinute, WindowSeconds = 60 });
                services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
                services.AddAccess();
            });

            using var scope = harness.NewScope();
            var context = Database(scope);
            context.UserProfiles.Add(new UserProfile { Subject = Alex, SubjectClaimType = "sub", DisplayName = Alex });
            context.SaveChanges();
        }

        public void GivenAnOldKey(string name, string text)
        {
            using var scope = harness.NewScope();
            var context = Database(scope);
            var salt = RandomNumberGenerator.GetBytes(16);
            var slowHash = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(text), salt, 100_000, HashAlgorithmName.SHA256, 32);
            context.ApiKeys.Add(new ApiKey
            {
                Name = name,
                OwnerSubject = Alex,
                CreatedByUser = Alex,
                Salt = Convert.ToBase64String(salt),
                KeyHash = Convert.ToBase64String(slowHash),
            });
            context.SaveChanges();
        }

        public async Task<string> GivenANewKey()
        {
            using var scope = harness.NewScope();
            var keys = scope.ServiceProvider.GetRequiredService<IApiKeyService>();
            return (await keys.CreateApiKeyAsync("new", string.Empty, Alex, Alex)).PlainTextKey;
        }

        // Only a slow check reads a salt, so from here on any slow check, on whichever key, fails.
        public void GivenAnySlowCheckFails()
        {
            using var scope = harness.NewScope();
            var context = Database(scope);
            foreach (var key in context.ApiKeys.ToList())
            {
                key.Salt = ASaltNobodyCanRead;
            }

            context.SaveChanges();
        }

        public void WhenTimePasses(TimeSpan time) => clock.Advance(time);

        public async Task<Answer> WhenSomeoneSignsInWith(string text)
        {
            using var scope = harness.NewScope();
            var keys = scope.ServiceProvider.GetRequiredService<IApiKeyService>();
            try
            {
                var answer = await keys.ValidateApiKeyWithOwnerAsync(text);
                var wait = JsonSerializer.SerializeToElement(answer).TryGetProperty("RetryAfter", out var value) && value.ValueKind == JsonValueKind.String
                    ? TimeSpan.Parse(value.GetString()!, CultureInfo.InvariantCulture)
                    : (TimeSpan?)null;
                return new Answer(answer.IsValid, answer.OwnerSubject, wait, ASlowCheckFailed: false);
            }
            catch (FormatException)
            {
                return new Answer(SignedIn: false, Owner: null, Wait: null, ASlowCheckFailed: true);
            }
        }

        public void Dispose() => harness.Dispose();

        private static LighthouseAppContext Database(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
    }

    /// <summary>What a request got back. A wait is only given when the request is told there were too many attempts.</summary>
    internal sealed record Answer(bool SignedIn, string? Owner, TimeSpan? Wait, bool ASlowCheckFailed);
}
