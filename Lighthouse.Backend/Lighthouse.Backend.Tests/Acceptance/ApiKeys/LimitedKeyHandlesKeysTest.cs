using System.Security.Claims;
using System.Text.Json;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Domain;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ApiKeys
{
    /// <summary>
    /// Alex owns API keys with different limits and one without limits. A script signed in with a limited key lists and
    /// deletes only the keys it could have created itself; for any other key it gets the answer for a key that does not
    /// exist. Alex's own sign-in and a key without limits list and delete all of Alex's keys.
    /// </summary>
    [TestFixture]
    public class LimitedKeyHandlesKeysTest
    {
        private const string Alex = "oidc|alex-chen";

        private const string TheCallingKey = "the key the script is signed in with";

        private const string AnEqualKey = "a key with the same limits";

        private const string ANarrowerKey = "a narrower key";

        private const string AKeyWithoutLimits = "a key without limits";

        private const string AKeyOnAnotherTeam = "a key on another Team";

        private const string AKeyWithMoreAccess = "a key with more access to the same Team";

        private const string ASystemAdminKey = "a key limited to System Admin";

        private const string AKeyThatPartlyReachesFurther = "a key with several limits of which one reaches further";

        private const string Deleted = "204";

        private const string DoesNotExist = "404";

        private const int IdNoKeyHas = 987654;

        private Dictionary<string, ApiKeyCreationResult> keysByName = null!;

        private bool rbacIsOn;

        private ServicePortHarness harness = null!;

        private Team zenith = null!;

        private Team apollo = null!;

        private Portfolio ocean = null!;

        private Portfolio desert = null!;

        [SetUp]
        public void TwoTeamsAndTwoPortfoliosExist()
        {
            keysByName = [];
            rbacIsOn = true;
            harness = new ServicePortHarness(services =>
            {
                services.AddSingleton(_ => Options.Create(new AuthorizationConfiguration { Enabled = rbacIsOn }));
                services.AddSingleton(Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
                services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
                services.AddAccess();
            });

            var connection = new WorkTrackingSystemConnection { Name = "Tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
            zenith = new Team { Name = "Team Zenith", StoredOn = connection, DataRetrievalValue = "project = ZENITH" };
            apollo = new Team { Name = "Team Apollo", StoredOn = connection, DataRetrievalValue = "project = APOLLO" };
            ocean = new Portfolio { Name = "Portfolio Ocean", StoredOn = connection, DataRetrievalValue = "project = OCEAN" };
            desert = new Portfolio { Name = "Portfolio Desert", StoredOn = connection, DataRetrievalValue = "project = DESERT" };
            Store(context =>
            {
                context.Teams.AddRange(zenith, apollo);
                context.Portfolios.AddRange(ocean, desert);
            });
        }

        [TearDown]
        public void DisposeTheHarness() => harness.Dispose();

        [TestCase(TestName = "A script with a key limited to viewing one Team and changing one Portfolio lists that key itself, an equal key and a narrower key, and lists no key without limits, on another Team, with more access, with System Admin, or with several limits of which one reaches further")]
        public async Task A_limited_key_lists_only_the_keys_it_could_have_created()
        {
            AlexIsStoredAs(UserRole.SystemAdmin, PermissionScopeType.System, null);
            await AlexOwnsKeysWithinTheRightsOfTheCallingKey();
            await AlexOwnsKeysOutsideTheRightsOfTheCallingKey();

            var listed = await KeysListedFor(await SignedInWith(TheCallingKey));

            Assert.That(listed, Is.EquivalentTo(new[] { TheCallingKey, AnEqualKey, ANarrowerKey }), "WHAT: a limited key does not list exactly the owner's keys it could have created itself. WHY: a key's limits also hold for the API keys it handles, and a hidden key is not to be learned about. HOW: list a key only when it has limits and the calling key could give out each of them.");
        }

        [TestCase(TestName = "A script with a key limited to viewing one Team and changing one Portfolio deletes a narrower key, an equal key and then its own key, and none of them signs in any more")]
        public async Task A_limited_key_deletes_the_keys_it_could_have_created()
        {
            AlexIsStoredAs(UserRole.SystemAdmin, PermissionScopeType.System, null);
            await AlexOwnsKeysWithinTheRightsOfTheCallingKey();
            var script = await SignedInWith(TheCallingKey);
            string[] withinItsRights = [ANarrowerKey, AnEqualKey, TheCallingKey];

            var answers = await AnswersToDeleting(withinItsRights, script);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answers, Is.EqualTo(withinItsRights.Select(key => $"{key}: {Deleted}")), "WHAT: a limited key was refused deleting a key it could have created itself. WHY: a key may handle what is within its own limits, itself included. HOW: delete a key when the calling key could give out each of its limits.");
                Assert.That(await KeysThatSignIn(withinItsRights), Is.Empty, "WHAT: a deleted key still signs in. WHY: deleting a key ends its access. HOW: remove the stored key.");
            }
        }

        [TestCase(TestName = "A script with a key limited to viewing one Team and changing one Portfolio that deletes a key without limits, on another Team, with more access, with System Admin, or with several limits of which one reaches further gets the same answer as for a key that does not exist, and that key stays, keeps its limits and still signs in")]
        public async Task A_limited_key_does_not_delete_a_key_it_could_not_have_created()
        {
            AlexIsStoredAs(UserRole.SystemAdmin, PermissionScopeType.System, null);
            await AlexOwnsKeysOutsideTheRightsOfTheCallingKey();
            await AlexOwnsTheCallingKey();
            var script = await SignedInWith(TheCallingKey);
            string[] outsideItsRights = [AKeyWithoutLimits, AKeyOnAnotherTeam, AKeyWithMoreAccess, ASystemAdminKey, AKeyThatPartlyReachesFurther];
            var storedBefore = StoredKeysOfAlexWithTheirLimits();

            var answerForAMissingKey = await AnswerToDeleting(IdNoKeyHas, script);
            var answers = await AnswersToDeleting(outsideItsRights, script);

            using (Assert.EnterMultipleScope())
            {
                AssertAnsweredAsMissing(outsideItsRights, answers, answerForAMissingKey);
                Assert.That(StoredKeysOfAlexWithTheirLimits(), Is.EqualTo(storedBefore), "WHAT: the owner's keys or their limits changed after a refused delete. WHY: a refusal changes nothing. HOW: decide before removing the key or its limits.");
                Assert.That(await KeysThatSignIn(outsideItsRights), Is.EqualTo(outsideItsRights), "WHAT: a key no longer signs in after a refused delete. WHY: a refusal changes nothing, and whoever uses that key depends on it. HOW: decide before removing or altering the key.");
            }
        }

        [TestCase(UserRole.SystemAdmin, true, TestName = "A script with a key limited to System Admin lists and deletes every key that has limits, but a key without limits is not listed, answers as a key that does not exist when deleted, and still signs in")]
        [TestCase(UserRole.Viewer, false, TestName = "While RBAC is off, a script with a key limited to viewing one Team lists and deletes every key that has limits, but a key without limits is not listed, answers as a key that does not exist when deleted, and still signs in")]
        public async Task A_limited_key_that_could_give_out_every_limit_still_does_not_handle_a_key_without_limits(UserRole limit, bool withRbacOn)
        {
            rbacIsOn = withRbacOn;
            AlexIsStoredAs(UserRole.SystemAdmin, PermissionScopeType.System, null);
            await AlexOwnsKeysOutsideTheRightsOfTheCallingKey();
            await AlexOwns(TheCallingKey, limit == UserRole.SystemAdmin ? SystemAdmin() : On(zenith, limit));
            var script = await SignedInWith(TheCallingKey);
            string[] withLimits = [AKeyOnAnotherTeam, AKeyWithMoreAccess, ASystemAdminKey, AKeyThatPartlyReachesFurther, TheCallingKey];

            var listed = await KeysListedFor(script);
            var answerForAMissingKey = await AnswerToDeleting(IdNoKeyHas, script);
            var answerForTheKeyWithoutLimits = await AnswersToDeleting([AKeyWithoutLimits], script);
            var answersForKeysWithLimits = await AnswersToDeleting(withLimits, script);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(listed, Is.EquivalentTo(withLimits), "WHAT: the list is not exactly the owner's keys that have limits. WHY: this key could create a key with any limit, but never one without limits. HOW: leave a key without limits out of every limited key's list, whatever that key's limits are and whether or not RBAC is on.");
                AssertAnsweredAsMissing([AKeyWithoutLimits], answerForTheKeyWithoutLimits, answerForAMissingKey);
                Assert.That(await KeysThatSignIn([AKeyWithoutLimits]), Is.EqualTo(new[] { AKeyWithoutLimits }), "WHAT: the key without limits no longer signs in after a refused delete. WHY: a refusal changes nothing. HOW: decide before removing the key.");
                Assert.That(answersForKeysWithLimits, Is.EqualTo(withLimits.Select(key => $"{key}: {Deleted}")), "WHAT: a key with limits was not deleted. WHY: the calling key could have created it. HOW: delete a key when the calling key could give out each of its limits.");
            }
        }

        [TestCase(false, TestName = "A person signed in themselves, who may now only view one Team, still lists and deletes every key they own, with and without limits, also those with more rights than they have")]
        [TestCase(true, TestName = "A script with a key without limits, whose owner may now only view one Team, still lists and deletes every key of that owner, with and without limits, also those with more rights than the owner has")]
        public async Task An_own_sign_in_and_a_key_without_limits_handle_every_key_of_the_owner(bool withAKeyWithoutLimits)
        {
            AlexIsStoredAs(UserRole.Viewer, PermissionScopeType.Team, zenith.Id);
            await AlexOwnsKeysWithinTheRightsOfTheCallingKey();
            await AlexOwnsKeysOutsideTheRightsOfTheCallingKey();
            var caller = withAKeyWithoutLimits ? await SignedInWith(AKeyWithoutLimits) : AlexSignedIn();
            string[] everyKey = [TheCallingKey, AnEqualKey, ANarrowerKey, AKeyOnAnotherTeam, AKeyWithMoreAccess, ASystemAdminKey, AKeyThatPartlyReachesFurther, AKeyWithoutLimits];

            var listed = await KeysListedFor(caller);
            var answers = await AnswersToDeleting(everyKey, caller);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(listed, Is.EquivalentTo(everyKey), "WHAT: the list is not every key of the owner. WHY: only a key's limits narrow which keys a caller handles, never the owner's own role. HOW: apply the check to a caller signed in with a limited key only.");
                Assert.That(answers, Is.EqualTo(everyKey.Select(key => $"{key}: {Deleted}")), "WHAT: the owner was refused deleting a key of their own. WHY: a person must always be able to end a key they own. HOW: apply the check to a caller signed in with a limited key only.");
                Assert.That(StoredKeysOfAlexWithTheirLimits(), Is.Empty, "WHAT: a deleted key is still stored. WHY: it would keep signing in. HOW: remove the stored key.");
            }
        }

        private static void AssertAnsweredAsMissing(string[] keys, string[] answers, string answerForAMissingKey)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answerForAMissingKey, Is.EqualTo(DoesNotExist), "WHAT: deleting an id no key has is not answered with not found. WHY: the scenario compares refusals with this answer. HOW: answer not found for an unknown id.");
                Assert.That(answers, Is.EqualTo(keys.Select(key => $"{key}: {answerForAMissingKey}")), "WHAT: a key outside the calling key's rights is not answered as a key that does not exist. WHY: a limited key may not end a key it could not create, nor learn that it exists. HOW: give the answer of an unknown id, before anything is removed.");
            }
        }

        private async Task AlexOwnsKeysWithinTheRightsOfTheCallingKey()
        {
            await AlexOwnsTheCallingKey();
            await AlexOwns(AnEqualKey, On(zenith, UserRole.Viewer), On(ocean, UserRole.PortfolioAdmin));
            await AlexOwns(ANarrowerKey, On(ocean, UserRole.Viewer));
        }

        private async Task AlexOwnsTheCallingKey() => await AlexOwns(TheCallingKey, On(zenith, UserRole.Viewer), On(ocean, UserRole.PortfolioAdmin));

        private async Task AlexOwnsKeysOutsideTheRightsOfTheCallingKey()
        {
            await AlexOwns(AKeyWithoutLimits);
            await AlexOwns(AKeyOnAnotherTeam, On(apollo, UserRole.Viewer));
            await AlexOwns(AKeyWithMoreAccess, On(zenith, UserRole.TeamAdmin));
            await AlexOwns(ASystemAdminKey, SystemAdmin());
            await AlexOwns(AKeyThatPartlyReachesFurther, On(zenith, UserRole.Viewer), On(desert, UserRole.Viewer));
        }

        private async Task AlexOwns(string name, params ApiKeyScopeDto[] limits)
        {
            using var scope = harness.NewScope();
            keysByName[name] = await Keys(scope).CreateApiKeyAsync(name, string.Empty, "Alex Chen", Alex, limits);
        }

        private static ApiKeyScopeDto On(Team team, UserRole role) => new() { Role = role, ScopeType = PermissionScopeType.Team, ScopeId = team.Id };

        private static ApiKeyScopeDto On(Portfolio portfolio, UserRole role) => new() { Role = role, ScopeType = PermissionScopeType.Portfolio, ScopeId = portfolio.Id };

        private static ApiKeyScopeDto SystemAdmin() => new() { Role = UserRole.SystemAdmin, ScopeType = PermissionScopeType.System };

        private static ClaimsPrincipal AlexSignedIn() => new(new ClaimsIdentity([new Claim("sub", Alex), new Claim("name", "Alex Chen")], "oidc"));

        /// <summary>The caller the key handler builds for a request that carries the key.</summary>
        private async Task<ClaimsPrincipal> SignedInWith(string key)
        {
            using var scope = harness.NewScope();
            var validated = await KeyCheck(scope).ValidateApiKeyWithOwnerAsync(keysByName[key].PlainTextKey);
            Assert.That(validated.IsValid, Is.True, "WHAT: the key just created did not validate. WHY: the scenario signs in with it. HOW: check the key's hash and salt.");
            return ApiKeyPrincipalFactory.Create(validated, "LighthouseApiKey");
        }

        private async Task<string[]> KeysThatSignIn(string[] keys)
        {
            var signIn = new List<string>();
            foreach (var key in keys)
            {
                using var scope = harness.NewScope();
                var validated = await KeyCheck(scope).ValidateApiKeyWithOwnerAsync(keysByName[key].PlainTextKey);
                if (validated.IsValid && validated.OwnerSubject == Alex)
                {
                    signIn.Add(key);
                }
            }

            return [.. signIn];
        }

        private async Task<string[]> KeysListedFor(ClaimsPrincipal caller)
        {
            using var scope = harness.NewScope();
            var answer = await AnswerOf(ControllerFor(caller, scope).GetApiKeys());
            Assert.That(answer, Is.InstanceOf<OkObjectResult>(), "WHAT: listing the keys was refused. WHY: every signed-in caller may ask for the list. HOW: answer with the keys the caller may handle.");
            return [.. ((IEnumerable<ApiKeyInfo>)((OkObjectResult)answer).Value!).Select(key => key.Name)];
        }

        // Listing may answer at once or only after a rights check it has to wait for; the scenarios hold either way.
        private static async Task<IActionResult> AnswerOf(object answer) => answer is Task<IActionResult> pending ? await pending : (IActionResult)answer;

        private async Task<string[]> AnswersToDeleting(string[] keys, ClaimsPrincipal caller)
        {
            var answers = new List<string>();
            foreach (var key in keys)
            {
                answers.Add($"{key}: {await AnswerToDeleting(keysByName[key].Id, caller)}");
            }

            return [.. answers];
        }

        private async Task<string> AnswerToDeleting(int id, ClaimsPrincipal caller)
        {
            using var scope = harness.NewScope();
            return await ControllerFor(caller, scope).DeleteApiKey(id) switch
            {
                ObjectResult withContent => $"{withContent.StatusCode} {JsonSerializer.Serialize(withContent.Value)}",
                StatusCodeResult withoutContent => $"{withoutContent.StatusCode}",
                var other => other.GetType().Name,
            };
        }

        private static ApiKeyController ControllerFor(ClaimsPrincipal caller, IServiceScope scope)
        {
            var controller = ActivatorUtilities.CreateInstance<ApiKeyController>(scope.ServiceProvider);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = caller, RequestServices = scope.ServiceProvider } };
            return controller;
        }

        private string[] StoredKeysOfAlexWithTheirLimits()
        {
            using var scope = harness.NewScope();
            return
            [
                .. Keys(scope).GetApiKeysByOwnerSubject(Alex)
                    .OrderBy(key => key.Id)
                    .Select(key => $"{key.Name}: {string.Join(", ", key.Scopes.Select(limit => $"{limit.Role} on {limit.ScopeType} {limit.ScopeId}"))}"),
            ];
        }

        private void AlexIsStoredAs(UserRole role, PermissionScopeType scopeType, int? unit)
        {
            var alex = new UserProfile { Subject = Alex, SubjectClaimType = "sub", DisplayName = "Alex Chen" };
            Store(context => context.UserProfiles.Add(alex));
            Store(context => context.UserPermissions.Add(new UserPermission { UserProfileId = alex.Id, Role = role, ScopeType = scopeType, ScopeId = unit }));
        }

        private void Store(Action<LighthouseAppContext> add)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            add(context);
            context.SaveChanges();
        }

        private static IApiKeyManagement Keys(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IApiKeyManagement>();

        private static IApiKeyCheck KeyCheck(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IApiKeyCheck>();
    }
}
