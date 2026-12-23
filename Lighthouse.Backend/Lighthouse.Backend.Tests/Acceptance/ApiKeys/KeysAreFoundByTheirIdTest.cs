using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Access.Domain;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ApiKeys
{
    /// <summary>
    /// A new API key names its own ID, so signing in reads that one key and compares one fast hash, however many keys are
    /// stored. The real key service runs over a database of the scenario's own and no web host. A stored key whose salt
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
            new TestCaseData((Func<string, string>)(key => key[..^1] + (key[^1] == 'A' ? 'B' : 'A'))).SetName("A key whose secret is wrong in its last character is refused without a slow check"),
            new TestCaseData((Func<string, string>)(key => key[..^1])).SetName("A key that lost its last character is refused without a slow check"),
            new TestCaseData((Func<string, string>)(key => key + "A")).SetName("A key with one character too many is refused without a slow check"),
        ];

        private ServicePortHarness harness = null!;

        [SetUp]
        public void BuildTheService()
        {
            harness = new ServicePortHarness(services =>
            {
                services.AddSingleton(Options.Create(new AuthorizationConfiguration { Enabled = true }));
                services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
                services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
                services.AddAccess();
            });
        }

        [TearDown]
        public void DisposeTheHarness() => harness.Dispose();

        [Test]
        public async Task A_new_key_names_its_id_and_signs_its_owner_in_without_a_slow_check()
        {
            GivenAPersonWhoAdministers(Alex, UnitOfAlex);
            GivenAnOldKeyWhoseSaltCannotBeRead("old report");
            var created = await WhenAKeyIsCreated("CI", Alex);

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

            var answer = await WhenSomeoneSignsInWith(spoil(created.PlainTextKey));

            using (Assert.EnterMultipleScope())
            {
                ThenNoSlowCheckRan(answer);
                Assert.That(answer.WholeAnswer, Is.EqualTo(JsonSerializer.Serialize(new ApiKeyValidationResult { IsValid = false })), "WHAT: the refusal is not the one plain refusal. WHY: the answer must not tell whether the ID or the secret was wrong. HOW: give the same empty refusal for every wrong key.");
                Assert.That(answer.StoredKeysRead, Is.LessThanOrEqualTo(1), "WHAT: a wrong key made the server read more than one stored key. WHY: anyone can send wrong keys without signing in. HOW: read at most the key with this ID.");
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
                Assert.That(listed.Select(key => (key.Name, key.Start)), Is.EquivalentTo(expected), "WHAT: the list does not show lh_ and the first 8 characters of the ID for the new key, and nothing for the old one. WHY: a person recognises a key by its start, and an old key has no ID to show. HOW: answer KeyStart from the stored ID, and null without one.");
                Assert.That(listed.Select(key => key.WholeEntry), Has.None.Contains(created.PlainTextKey[WhereTheSecretStarts..]), "WHAT: the list carries the secret of a key. WHY: it is shown once, at creation. HOW: list only the start of the ID.");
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

        [Test]
        public async Task A_key_with_an_id_but_no_fast_hash_is_refused()
        {
            var created = await WhenAKeyIsCreated("CI", Alex);
            ThenAStoredKeyHasA("KeyDigest");
            RunOnTheDatabase("UPDATE \"ApiKeys\" SET \"KeyDigest\" = NULL");

            var answer = await WhenSomeoneSignsInWith(created.PlainTextKey);

            Assert.That(answer.IsValid, Is.False, "WHAT: a key without its fast hash signed in. WHY: a key in the new form is never checked the slow way, or wrong keys would be costly again. HOW: refuse a key that has an ID and no fast hash.");
        }

        [TestCase("PublicId", "UPDATE \"ApiKeys\" SET \"PublicId\" = (SELECT MIN(\"PublicId\") FROM \"ApiKeys\")", TestName = "Two stored keys never have the same ID")]
        [TestCase("KeyDigest", "UPDATE \"ApiKeys\" SET \"KeyDigest\" = (SELECT MIN(\"KeyDigest\") FROM \"ApiKeys\")", TestName = "Two stored keys never have the same fast hash")]
        public async Task Two_stored_keys_never_share_what_they_are_found_by(string column, string giveBothKeysTheSame)
        {
            await WhenAKeyIsCreated("CI", Alex);
            await WhenAKeyIsCreated("report", Alex);
            ThenAStoredKeyHasA(column);

            var refusal = Assert.Catch(() => RunOnTheDatabase(giveBothKeysTheSame), $"WHAT: the database stored two keys with the same {column}. WHY: a key is found by it, so it must name one key. HOW: put a unique index on {column}.");

            const int aConstraintWasBroken = 19;
            Assert.That((refusal as SqliteException)?.SqliteErrorCode, Is.EqualTo(aConstraintWasBroken), $"WHAT: the database failed for another reason than the shared value: {refusal}. WHY: only a unique index keeps two requests from storing the same value. HOW: put a unique index on {column}.");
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

        private static void ThenNoSlowCheckRan(SignInAnswer answer)
            => Assert.That(answer.ASlowCheckFailed, Is.False, "WHAT: signing in ran a slow check on a stored old key. WHY: each slow check keeps the server busy, and anyone can send keys. HOW: find a new key by its ID and compare the fast hash, and refuse a text in neither form at once.");

        private void ThenAStoredKeyHasA(string column)
        {
            using var scope = harness.NewScope();
            var columns = Database(scope).Database.SqlQueryRaw<string>("SELECT name AS \"Value\" FROM pragma_table_info('ApiKeys')").ToList();
            Assert.That(columns, Does.Contain(column), $"WHAT: stored keys have no {column}. WHY: a key is found by its ID and checked by its fast hash. HOW: add the column {column} to the stored key.");
        }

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

        private void GivenTheSaltCanNoLongerBeRead(int id)
        {
            using var scope = harness.NewScope();
            var context = Database(scope);
            context.ApiKeys.Single(key => key.Id == id).Salt = ASaltNobodyCanRead;
            context.SaveChanges();
        }

        private void RunOnTheDatabase(string statement)
        {
            using var scope = harness.NewScope();
            Database(scope).Database.ExecuteSqlRaw(statement);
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
                result = await Keys(scope).ValidateApiKeyWithOwnerAsync(plainTextKey);
            }
            catch (FormatException)
            {
                aSlowCheckFailed = true;
            }

            var storedKeysRead = Database(scope).ChangeTracker.Entries<ApiKey>().Count();
            return new SignInAnswer(result.IsValid, result.OwnerSubject, JsonSerializer.Serialize(result), aSlowCheckFailed, storedKeysRead);
        }

        private List<ListedKey> WhenTheKeysAreListedFor(string owner)
        {
            using var scope = harness.NewScope();
            return [.. Keys(scope).GetApiKeysByOwnerSubject(owner).Select(AsTheListAnswersIt)];
        }

        private static ListedKey AsTheListAnswersIt(ApiKeyInfo key)
        {
            var entry = JsonSerializer.SerializeToElement(key);
            var start = entry.TryGetProperty("KeyStart", out var keyStart) ? keyStart.GetString() : "the list has no KeyStart";
            return new ListedKey(key.Name, start, entry.GetRawText());
        }

        private async Task<int[]> UnitsReachedWith(string plainTextKey)
        {
            using var scope = harness.NewScope();
            var caller = ApiKeyPrincipalFactory.Create(await Keys(scope).ValidateApiKeyWithOwnerAsync(plainTextKey), "LighthouseApiKey");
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

        private static string WithAnIdNobodyHas(string key)
        {
            var otherId = key.StartsWith("lh_0000", StringComparison.Ordinal) ? new string('f', 16) : new string('0', 16);
            return $"lh_{otherId}_{key[^43..]}";
        }

        private static ApiKeyScopeDto AdminOf(int unit) => new() { Role = UserRole.TeamAdmin, ScopeType = PermissionScopeType.Team, ScopeId = unit };

        // How every version so far has checked a key.
        private static string SlowHashOf(string plainTextKey, string salt)
            => Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(plainTextKey), Convert.FromBase64String(salt), 100_000, HashAlgorithmName.SHA256, 32));

        private static IApiKeyService Keys(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IApiKeyService>();

        private static LighthouseAppContext Database(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

        private sealed record SignInAnswer(bool IsValid, string? Owner, string WholeAnswer, bool ASlowCheckFailed, int StoredKeysRead);

        private sealed record ListedKey(string Name, string? Start, string WholeEntry);
    }
}
