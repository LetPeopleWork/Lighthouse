using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Adapters.Http;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Access.Domain;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ApiKeys
{
    /// <summary>
    /// A new API key names its own ID, so signing in reads that one key and compares one fast hash, however many keys are
    /// stored. The real key classes run over a database of the scenario's own and no web host. A stored key whose salt
    /// cannot be read shows whether a slow check ran: any slow check over it fails.
    /// </summary>
    [TestFixture]
    public class KeysAreFoundByTheirIdTest
    {
        private const string Alex = "oidc|alex-chen";

        private const string Sam = "oidc|sam-weber";

        private const string ASaltNobodyCanRead = "!no salt!";

        private const string AnOldTextThatStartsLikeANewOne = "lh_0123456789abcdef_ABCDEFGHIJKLMNOPQRSTUVW";

        private const int UnitOfAlex = 10;

        private const int UnitOfSam = 11;

        private const int WhereTheSecretStarts = 20;

        private static readonly TestCaseData[] WrongKeysInTheNewForm =
        [
            new TestCaseData((Func<string, string>)WithAnIdNobodyHas).SetName("A key with an ID nobody has is refused without a slow check"),
            new TestCaseData((Func<string, string>)WithAWrongSecret).SetName("A key whose secret is wrong in its last character is refused without a slow check"),
            new TestCaseData((Func<string, string>)(key => key[..^1])).SetName("A key that lost its last character is refused without a slow check"),
            new TestCaseData((Func<string, string>)(key => key + "A")).SetName("A key with one character too many is refused without a slow check"),
        ];

        private static readonly TestCaseData[] LimitsAndWhatTheyLeave =
        [
            new TestCaseData(new[] { new ApiKeyScopeDto { Role = UserRole.SystemAdmin, ScopeType = PermissionScopeType.System } }, Array.Empty<int>()).SetName("A key limited to System Admin reaches nothing when its owner is no System Admin"),
            new TestCaseData(null, new[] { UnitOfAlex }).SetName("A key without limits reaches what its owner reaches and nothing else"),
        ];

        private static readonly TestCaseData[] KeysSentToOneWithoutAFastHash =
        [
            new TestCaseData((Func<string, string>)(key => key)).SetName("A key that lost its fast hash is refused without a slow check"),
            new TestCaseData((Func<string, string>)(_ => AnOldTextThatStartsLikeANewOne)).SetName("An old key is not checked against a key that has an ID but lost its fast hash"),
        ];

        private static readonly TestCaseData[] WhatAKeyIsFoundBy =
        [
            new TestCaseData((Action<ApiKey, ApiKey>)((from, to) => to.PublicId = from.PublicId)).SetName("Two stored keys never have the same ID"),
            new TestCaseData((Action<ApiKey, ApiKey>)((from, to) => to.KeyDigest = from.KeyDigest)).SetName("Two stored keys never have the same fast hash"),
        ];

        private ServicePortHarness harness = null!;

        private WhatWasLogged log = null!;

        [SetUp]
        public void BuildTheService()
        {
            log = new WhatWasLogged();
            harness = new ServicePortHarness(services =>
            {
                services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(log));
                services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = true }));
                services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
                services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
                services.AddAccess();
            });
        }

        [TearDown]
        public void DisposeTheHarness()
        {
            harness.Dispose();
            log.Dispose();
        }

        [Test]
        public async Task A_new_key_names_its_id_and_signs_its_owner_in_without_a_slow_check()
        {
            GivenAPersonWhoAdministers(Alex, UnitOfAlex);
            GivenAnOldKeyWhoseSaltCannotBeRead("old report");
            var created = await WhenAKeyIsCreated("CI", Alex);
            GivenTheSaltCanNoLongerBeRead(created.Id);

            var answer = await WhenSomeoneSignsInWith(created.PlainTextKey);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(created.PlainTextKey, Does.Match(@"^lh_[0-9a-f]{16}_[A-Za-z0-9_-]{43}\z"), "WHAT: the new key does not have the form lh_<16 lowercase hex characters>_<43 characters>. WHY: a key is found by the ID it names. HOW: build new keys in that form.");
                ThenNoSlowCheckRan(answer);
                Assert.That(answer.IsValid, Is.True, "WHAT: the key just created was refused. WHY: its owner must be able to use it. HOW: find the key by its ID and compare the fast hash.");
                Assert.That(answer.Owner, Is.EqualTo(Alex), "WHAT: the key did not sign in its owner. WHY: a key acts for the person who created it. HOW: answer the owner of the key that was found.");
                Assert.That(answer.StoredKeysRead, Is.EqualTo(1), "WHAT: signing in did not read exactly the one key it names. WHY: the cost must not grow with the number of stored keys. HOW: ask the database for the key with this ID.");
            }
        }

        [TestCaseSource(nameof(WrongKeysInTheNewForm))]
        public async Task A_wrong_key_in_the_new_form_is_refused_without_a_slow_check(Func<string, string> spoil)
        {
            GivenAPersonWhoAdministers(Alex, UnitOfAlex);
            GivenAnOldKeyWhoseSaltCannotBeRead("old report");
            var created = await WhenAKeyIsCreated("CI", Alex);
            GivenTheSaltCanNoLongerBeRead(created.Id);
            var before = JsonSerializer.Serialize(StoredKey(created.Id));

            var answer = await WhenSomeoneSignsInWith(spoil(created.PlainTextKey));

            using (Assert.EnterMultipleScope())
            {
                ThenNoSlowCheckRan(answer);
                Assert.That(answer.WholeAnswer, Is.EqualTo(JsonSerializer.Serialize(new ApiKeyValidationResult { IsValid = false })), "WHAT: the refusal is not the one plain refusal. WHY: the answer must not tell whether the ID or the secret was wrong. HOW: give the same empty refusal for every wrong key.");
                Assert.That(answer.StoredKeysRead, Is.LessThanOrEqualTo(1), "WHAT: a wrong key made the server read more than one stored key. WHY: anyone can send wrong keys without signing in. HOW: read at most the key with this ID.");
                Assert.That(JsonSerializer.Serialize(StoredKey(created.Id)), Is.EqualTo(before), "WHAT: a wrong key changed the stored key it names. WHY: its owner would see a use that never happened. HOW: note the time of use only once the key has been opened.");
            }
        }

        [Test]
        public async Task The_list_shows_how_a_new_key_starts_and_nothing_for_an_old_one()
        {
            GivenAnOldKeyWhoseSaltCannotBeRead("old report");
            var created = await WhenAKeyIsCreated("CI", Alex);
            (string, string?)[] expected = [("old report", null), ("CI", created.PlainTextKey[..11])];

            var listed = WhenTheKeysAreListedFor(Alex);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(listed.Select(key => (key.Name, key.KeyStart)), Is.EquivalentTo(expected), "WHAT: the list does not show lh_ and the first 8 characters of the ID for the new key, and nothing for the old one. WHY: a person recognises a key by its start, and an old key has no ID to show. HOW: answer KeyStart from the stored ID, and null without one.");
                Assert.That(listed.Select(key => JsonSerializer.Serialize(key)), Has.None.Contains(created.PlainTextKey[WhereTheSecretStarts..]), "WHAT: the list carries the secret of a key. WHY: it is shown once, at creation. HOW: list only the start of the ID.");
            }
        }

        [Test]
        public async Task An_earlier_version_can_check_a_new_key_against_what_is_stored()
        {
            var created = await WhenAKeyIsCreated("CI", Alex);

            var stored = StoredKey(created.Id);

            Assert.That(stored.KeyHash, Is.EqualTo(SlowHashOf(created.PlainTextKey, stored.Salt)), "WHAT: the stored slow hash does not belong to the new key. WHY: after going back to an earlier version, that version checks a key by this hash only. HOW: keep storing the salted slow hash over the whole key.");
        }

        [Test]
        public async Task An_old_key_that_starts_like_a_new_one_signs_in_and_new_keys_are_left_out_of_its_slow_check()
        {
            GivenAPersonWhoAdministers(Alex, UnitOfAlex);
            var created = await WhenAKeyIsCreated("CI", Alex);
            GivenTheSaltCanNoLongerBeRead(created.Id);
            GivenAnOldKey("old report", AnOldTextThatStartsLikeANewOne);

            var answer = await WhenSomeoneSignsInWith(AnOldTextThatStartsLikeANewOne);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.ASlowCheckFailed, Is.False, "WHAT: the slow check of an old key also ran over a new one. WHY: each slow check costs time, and a new key is never checked that way. HOW: check only keys without a fast hash the slow way.");
                Assert.That(answer.Owner, Is.EqualTo(Alex), "WHAT: an old key that starts with lh_ did not sign in its owner. WHY: old keys stay valid, and a random one may start like that. HOW: tell an old key by its 43 characters, not by its start.");
            }
        }

        [TestCaseSource(nameof(KeysSentToOneWithoutAFastHash))]
        public async Task A_key_with_an_id_but_no_fast_hash_is_refused_and_never_checked_the_slow_way(Func<string, string> whatIsSent)
        {
            var created = await WhenAKeyIsCreated("CI", Alex);
            GivenTheSaltCanNoLongerBeRead(created.Id);
            Change(created.Id, key => key.KeyDigest = null);

            var answer = await WhenSomeoneSignsInWith(whatIsSent(created.PlainTextKey));

            using (Assert.EnterMultipleScope())
            {
                ThenNoSlowCheckRan(answer);
                Assert.That(answer.IsValid, Is.False, "WHAT: a key without its fast hash signed in. WHY: a key with an ID is opened by its fast hash only. HOW: refuse a key that has an ID and no fast hash.");
            }
        }

        [TestCaseSource(nameof(WhatAKeyIsFoundBy))]
        public async Task Two_stored_keys_never_share_what_they_are_found_by(Action<ApiKey, ApiKey> giveTheSame)
        {
            var first = StoredKey((await WhenAKeyIsCreated("CI", Alex)).Id);
            var second = await WhenAKeyIsCreated("report", Alex);

            var refusal = Assert.Catch<DbUpdateException>(() => Change(second.Id, key => giveTheSame(first, key)), "WHAT: the database stored two keys that are found by the same value. WHY: that value must name one key. HOW: put a unique index on it.");

            const int aUniqueIndexRefused = 2067;
            Assert.That((refusal?.InnerException as SqliteException)?.SqliteExtendedErrorCode, Is.EqualTo(aUniqueIndexRefused), $"WHAT: the database failed for another reason than the shared value: {refusal}. WHY: only a unique index keeps two requests from storing the same value. HOW: put a unique index on it.");
        }

        [Test]
        public void Any_number_of_old_keys_is_stored_side_by_side()
        {
            GivenAnOldKeyWhoseSaltCannotBeRead("old report");

            Assert.That(() => GivenAnOldKeyWhoseSaltCannotBeRead("older report"), Throws.Nothing, "WHAT: a second key without an ID and a fast hash could not be stored. WHY: every key from before has neither. HOW: leave both empty for an old key, never an empty text.");
        }

        [Test]
        public async Task Each_key_acts_for_its_own_owner_and_never_reaches_further_than_that_owner()
        {
            GivenSomebodyElseIsSystemAdmin();
            GivenAPersonWhoAdministers(Alex, UnitOfAlex);
            GivenAPersonWhoAdministers(Sam, UnitOfSam);
            ApiKeyScopeDto[] bothUnits = [AdminOf(UnitOfAlex), AdminOf(UnitOfSam)];
            var keyOfAlex = await WhenAKeyIsCreated("key of Alex", Alex, bothUnits);
            var keyOfSam = await WhenAKeyIsCreated("key of Sam", Sam, bothUnits);

            var alexReaches = await UnitsReachedWith(keyOfAlex.PlainTextKey);
            var samReaches = await UnitsReachedWith(keyOfSam.PlainTextKey);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(alexReaches, Is.EqualTo(new[] { UnitOfAlex }), "WHAT: Alex's key does not reach exactly the unit Alex administers. WHY: a key acts for its owner, and a limit the owner does not hold gives nothing. HOW: resolve the owner of the key that was found and keep only the limits that owner covers.");
                Assert.That(samReaches, Is.EqualTo(new[] { UnitOfSam }), "WHAT: Sam's key does not reach exactly the unit Sam administers. WHY: two callers with two keys must never be taken for each other. HOW: as above.");
            }
        }

        [TestCaseSource(nameof(LimitsAndWhatTheyLeave))]
        public async Task A_key_reaches_only_what_its_limits_and_its_owner_both_allow(ApiKeyScopeDto[]? limits, int[] expected)
        {
            GivenSomebodyElseIsSystemAdmin();
            GivenAPersonWhoAdministers(Alex, UnitOfAlex);
            var created = await WhenAKeyIsCreated("CI", Alex, limits);

            var reached = await UnitsReachedWith(created.PlainTextKey);

            Assert.That(reached, Is.EqualTo(expected), "WHAT: the key does not reach exactly what its limits and its owner both allow. WHY: a limit the owner does not hold gives nothing, and must not leave a key without any limit; a key made without limits acts with its owner's rights. HOW: keep every asked limit with the key, and judge each against the owner.");
        }

        [Test]
        public async Task Changing_a_unit_beyond_the_reach_of_a_key_is_answered_as_forbidden()
        {
            GivenSomebodyElseIsSystemAdmin();
            GivenAPersonWhoAdministers(Alex, UnitOfAlex);
            var created = await WhenAKeyIsCreated("CI", Alex, [AdminOf(UnitOfAlex)]);

            var ownUnit = await WhenAUnitIsChangedWith(created.PlainTextKey, UnitOfAlex);
            var otherUnit = await WhenAUnitIsChangedWith(created.PlainTextKey, UnitOfSam);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ownUnit, Is.Null, "WHAT: the key was stopped on the unit it may change. WHY: its owner administers that unit and the key is limited to it. HOW: let a caller through who holds the right the route asks for.");
                Assert.That(otherUnit, Is.InstanceOf<ForbidResult>(), "WHAT: changing a unit beyond the key's reach was not answered as forbidden. WHY: a script must learn that its key lacks the right. HOW: refuse a write with 403, and only a read as not found.");
            }
        }

        [Test]
        public async Task Signing_in_never_writes_a_key_or_what_is_stored_for_it_to_the_log()
        {
            GivenAPersonWhoAdministers(Alex, UnitOfAlex);
            GivenAnOldKey("old report", AnOldTextThatStartsLikeANewOne);
            var created = await WhenAKeyIsCreated("CI", Alex);
            var newKey = created.PlainTextKey;
            string[] rightKeys = [newKey, AnOldTextThatStartsLikeANewOne];
            string[] wrongKeys = [WithAWrongSecret(newKey), WithAnIdNobodyHas(newKey), newKey[..^1], new string('n', 43)];

            var rightAnswers = await SignInWithEach(rightKeys);
            var wrongAnswers = await SignInWithEach(wrongKeys);

            string[] sent = [.. rightKeys, .. wrongKeys];
            string[] secrets = [.. sent, .. sent.Select(FastHashOf), newKey[^43..], wrongKeys[0][^43..], .. StoredSlowHashes()];
            using (Assert.EnterMultipleScope())
            {
                Assert.That(rightAnswers, Is.All.True, "WHAT: a right key was refused. WHY: then the log lines of a successful sign-in were never written. HOW: sign in a new key by its ID and an old one by its slow hash.");
                Assert.That(wrongAnswers, Is.All.False, "WHAT: a wrong key signed in. WHY: then the log lines of a refusal were never written. HOW: refuse a key whose ID or secret is wrong.");
                Assert.That(log.Lines, Is.Not.Empty, "WHAT: nothing was logged. WHY: without a log line this scenario proves nothing. HOW: hand the log of this scenario to the services it signs in with.");
                Assert.That(log.Lines.Where(line => secrets.Any(secret => line.Contains(secret, StringComparison.Ordinal))), Is.Empty, "WHAT: a log line carries a key, its secret or its hash. WHY: whoever reads the log could use the key. HOW: log only the number of the stored key.");
            }
        }

        private static void ThenNoSlowCheckRan(SignInAnswer answer)
            => Assert.That(answer.ASlowCheckFailed, Is.False, "WHAT: signing in ran a slow check on a stored key, old or new. WHY: each slow check keeps the server busy, and anyone can send keys. HOW: find a new key by its ID and compare the fast hash, and refuse a text in neither form at once.");

        // Roles count only once an instance has a System Admin.
        private void GivenSomebodyElseIsSystemAdmin() => GivenAPersonWith("oidc|robin-lee", UserRole.SystemAdmin, PermissionScopeType.System, unit: null);

        private void GivenAPersonWhoAdministers(string subject, int unit) => GivenAPersonWith(subject, UserRole.TeamAdmin, PermissionScopeType.Team, unit);

        private void GivenAPersonWith(string subject, UserRole role, PermissionScopeType scopeType, int? unit)
        {
            using var scope = harness.NewScope();
            var context = Database(scope);
            var person = new UserProfile { Subject = subject, SubjectClaimType = "sub", DisplayName = subject };
            context.UserProfiles.Add(person);
            context.SaveChanges();
            context.UserPermissions.Add(new UserPermission { UserProfileId = person.Id, Role = role, ScopeType = scopeType, ScopeId = unit });
            context.SaveChanges();
        }

        private void GivenAnOldKeyWhoseSaltCannotBeRead(string name) => Store(name, "a hash nobody compares", ASaltNobodyCanRead);

        private void GivenAnOldKey(string name, string plainTextKey)
        {
            var salt = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
            Store(name, SlowHashOf(plainTextKey, salt), salt);
        }

        private void Store(string name, string keyHash, string salt)
        {
            using var scope = harness.NewScope();
            var context = Database(scope);
            context.ApiKeys.Add(new ApiKey { Name = name, CreatedByUser = "Alex Chen", OwnerSubject = Alex, KeyHash = keyHash, Salt = salt });
            context.SaveChanges();
        }

        private void GivenTheSaltCanNoLongerBeRead(int id) => Change(id, key => key.Salt = ASaltNobodyCanRead);

        private void Change(int id, Action<ApiKey> change)
        {
            using var scope = harness.NewScope();
            var context = Database(scope);
            change(context.ApiKeys.Single(key => key.Id == id));
            context.SaveChanges();
        }

        private ApiKey StoredKey(int id)
        {
            using var scope = harness.NewScope();
            return Database(scope).ApiKeys.Single(key => key.Id == id);
        }

        private async Task<ApiKeyCreationResult> WhenAKeyIsCreated(string name, string owner, IReadOnlyList<ApiKeyScopeDto>? limits = null)
        {
            using var scope = harness.NewScope();
            return await Keys(scope).CreateApiKeyAsync(name, string.Empty, owner, owner, limits);
        }

        // Only a slow check reads a salt, so one that cannot be read turns a slow check into a format error.
        private async Task<SignInAnswer> WhenSomeoneSignsInWith(string plainTextKey)
        {
            using var scope = harness.NewScope();
            var result = new ApiKeyValidationResult { IsValid = false };
            var aSlowCheckFailed = false;
            try
            {
                result = await KeyCheck(scope).ValidateApiKeyWithOwnerAsync(plainTextKey);
            }
            catch (FormatException)
            {
                aSlowCheckFailed = true;
            }

            var storedKeysRead = Database(scope).ChangeTracker.Entries<ApiKey>().Count();
            return new SignInAnswer(result.IsValid, result.OwnerSubject, JsonSerializer.Serialize(result), aSlowCheckFailed, storedKeysRead);
        }

        private async Task<bool[]> SignInWithEach(string[] plainTextKeys)
        {
            var answers = new List<bool>();
            foreach (var key in plainTextKeys)
            {
                answers.Add((await WhenSomeoneSignsInWith(key)).IsValid);
            }

            return [.. answers];
        }

        private string[] StoredSlowHashes()
        {
            using var scope = harness.NewScope();
            return [.. Database(scope).ApiKeys.Select(key => key.KeyHash)];
        }

        private List<ApiKeyInfo> WhenTheKeysAreListedFor(string owner)
        {
            using var scope = harness.NewScope();
            return [.. Keys(scope).GetApiKeysByOwnerSubject(owner)];
        }

        private async Task<int[]> UnitsReachedWith(string plainTextKey)
        {
            using var scope = harness.NewScope();
            var caller = await CallerSignedInWith(plainTextKey, scope);
            var rights = scope.ServiceProvider.GetRequiredService<IRbacAdministrationService>();
            var reached = new List<int>();
            foreach (var unit in new[] { UnitOfAlex, UnitOfSam })
            {
                if (await rights.CanSatisfyRequirementAsync(caller, RbacGuardRequirement.TeamRead, unit))
                {
                    reached.Add(unit);
                }
            }

            return [.. reached];
        }

        /// <summary>What the guard of a route that changes a unit answers; nothing means the caller is let through.</summary>
        private async Task<IActionResult?> WhenAUnitIsChangedWith(string plainTextKey, int unit)
        {
            using var scope = harness.NewScope();
            var request = new DefaultHttpContext { RequestServices = scope.ServiceProvider, User = await CallerSignedInWith(plainTextKey, scope) };
            var route = new RouteData { Values = { ["unitId"] = unit } };
            var asked = new AuthorizationFilterContext(new ActionContext(request, route, new ActionDescriptor()), []);
            await new RbacGuardAttribute(RbacGuardRequirement.TeamWrite) { ScopeIdRouteKey = "unitId" }.OnAuthorizationAsync(asked);
            return asked.Result;
        }

        private static async Task<ClaimsPrincipal> CallerSignedInWith(string plainTextKey, IServiceScope scope)
        {
            var answer = await KeyCheck(scope).ValidateApiKeyWithOwnerAsync(plainTextKey);
            Assert.That(answer.IsValid, Is.True, "WHAT: the key just created was refused. WHY: the scenario signs in with it. HOW: find the key by its ID and compare the fast hash.");
            return ApiKeyPrincipalFactory.Create(answer, "LighthouseApiKey");
        }

        private static string WithAWrongSecret(string key) => key[..^1] + (key[^1] == 'A' ? 'B' : 'A');

        private static string FastHashOf(string plainTextKey) => Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(plainTextKey)));

        private static string WithAnIdNobodyHas(string key)
        {
            var otherId = key.StartsWith("lh_0000", StringComparison.Ordinal) ? new string('f', 16) : new string('0', 16);
            return $"lh_{otherId}_{key[^43..]}";
        }

        private static ApiKeyScopeDto AdminOf(int unit) => new() { Role = UserRole.TeamAdmin, ScopeType = PermissionScopeType.Team, ScopeId = unit };

        // How every version so far has checked a key.
        private static string SlowHashOf(string plainTextKey, string salt)
            => Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(plainTextKey), Convert.FromBase64String(salt), 100_000, HashAlgorithmName.SHA256, 32));

        private static IApiKeyManagement Keys(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IApiKeyManagement>();

        private static IApiKeyCheck KeyCheck(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IApiKeyCheck>();

        private static LighthouseAppContext Database(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

        private sealed record SignInAnswer(bool IsValid, string? Owner, string WholeAnswer, bool ASlowCheckFailed, int StoredKeysRead);

        private sealed class WhatWasLogged : ILoggerProvider, ILogger
        {
            private readonly List<string> lines = [];

            public IReadOnlyList<string> Lines => lines;

            public ILogger CreateLogger(string categoryName) => this;

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                => lines.Add($"{formatter(state, exception)} {exception}");

            public void Dispose()
            {
                // The lines are only text, so there is nothing to release.
            }
        }
    }
}
