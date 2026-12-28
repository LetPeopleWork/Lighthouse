using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Domain;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ApiKeys
{
    /// <summary>
    /// Keys as an earlier version stored them, and people who sign in with them. The real key classes run over a
    /// database of the scenario's own and no web host. Every sign-in is a request of its own.
    /// </summary>
    internal sealed class OldKeyScenario : IDisposable
    {
        private const string ASaltNobodyCanRead = "!no salt!";

        private readonly CapturedMaterialisations readFromTheDatabase = new();

        private readonly ServicePortHarness harness;

        public OldKeyScenario(params IInterceptor[] watchingTheDatabase)
        {
            harness = new ServicePortHarness(services =>
            {
                services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = true }));
                services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
                services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
                services.AddAccess();
                services.ConfigureDbContext<LighthouseAppContext>(options => options.AddInterceptors(watchingTheDatabase));
                CapturedMaterialisations.CountInto(services, readFromTheDatabase);
            });
        }

        /// <summary>A key of 43 characters, the only form there was. The number tells one key from another.</summary>
        public static string AnOldText(byte number) => Base64Url.EncodeToString(SHA256.HashData([number]));

        /// <summary>An old key that by chance starts exactly as a new one does, with an ID and a second "_".</summary>
        public static string AnOldTextThatStartsLikeANewOne() => $"lh_{new string('a', 16)}_{AnOldText(0)[..23]}";

        public static string FastHashOf(string text) => Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

        public void GivenAPerson(string subject)
        {
            using var scope = harness.NewScope();
            var context = Database(scope);
            context.UserProfiles.Add(new UserProfile { Subject = subject, SubjectClaimType = "sub", DisplayName = subject });
            context.SaveChanges();
        }

        public void GivenAnOldKey(string name, string text, string owner, int? onlyReadsUnit = null)
        {
            using var scope = harness.NewScope();
            var context = Database(scope);
            var salt = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
            var key = new ApiKey { Name = name, OwnerSubject = owner, CreatedByUser = owner, Salt = salt, KeyHash = SlowHashOf(text, salt) };
            context.ApiKeys.Add(key);
            context.SaveChanges();

            if (onlyReadsUnit is { } unit)
            {
                context.ApiKeyPermissions.Add(new ApiKeyPermission { ApiKeyId = key.Id, Role = UserRole.Viewer, ScopeType = PermissionScopeType.Portfolio, ScopeId = unit });
                context.SaveChanges();
            }
        }

        // Only a slow check reads a salt, so from here on any slow check, on whichever key, fails.
        public void GivenNoSaltCanBeReadAnyMore()
        {
            using var scope = harness.NewScope();
            var context = Database(scope);
            foreach (var key in context.ApiKeys.ToList())
            {
                key.Salt = ASaltNobodyCanRead;
            }

            context.SaveChanges();
        }

        public async Task<SignIn> WhenSomeoneSignsInWith(string text)
        {
            using var scope = harness.NewScope();
            var keys = scope.ServiceProvider.GetRequiredService<IApiKeyManagement>();
            var keyCheck = scope.ServiceProvider.GetRequiredService<IApiKeyCheck>();
            var answer = new ApiKeyValidationResult { IsValid = false };
            var aSlowCheckFailed = false;

            readFromTheDatabase.StartListening();
            try
            {
                answer = await keyCheck.ValidateApiKeyWithOwnerAsync(text);
            }
            catch (FormatException)
            {
                aSlowCheckFailed = true;
            }

            readFromTheDatabase.StopListening();
            return new SignIn(answer.OwnerSubject, JsonSerializer.Serialize(answer), LimitsOf(answer, keys), aSlowCheckFailed, readFromTheDatabase.Of<ApiKey>());
        }

        public Task<WritesSeen> WhatIsWrittenDuring(Func<Task> step) => harness.Writes.DuringAsync(step);

        public IReadOnlyList<ApiKey> StoredKeys()
        {
            using var scope = harness.NewScope();
            return [.. Database(scope).ApiKeys.AsNoTracking().OrderBy(key => key.Id)];
        }

        public void Dispose() => harness.Dispose();

        private static string LimitsOf(ApiKeyValidationResult answer, IApiKeyManagement keys)
        {
            var listed = answer.OwnerSubject is { } owner ? keys.GetApiKeysByOwnerSubject(owner) : [];
            return JsonSerializer.Serialize(listed.Where(key => key.Id == answer.ApiKeyId).SelectMany(key => key.Scopes));
        }

        // How every earlier version checks a key.
        private static string SlowHashOf(string text, string salt)
            => Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(text), Convert.FromBase64String(salt), 100_000, HashAlgorithmName.SHA256, 32));

        private static LighthouseAppContext Database(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
    }

    internal sealed record SignIn(string? Owner, string WholeAnswer, string Limits, bool ASlowCheckFailed, int StoredKeysRead);
}
