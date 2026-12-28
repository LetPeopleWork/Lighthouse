using System.Security.Claims;
using Lighthouse.Backend.API;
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
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ApiKeys
{
    /// <summary>
    /// A person creates an API key, sees it in their list and deletes it, with the real key classes over a database of
    /// the scenario's own and no web host. What the list shows of a key's limits is read back from what creating it stored.
    /// How the answers are named on the wire is asserted once, on the wire contract.
    /// </summary>
    [TestFixture]
    public class ApiKeysAtThePortTest
    {
        private const string Owner = "oidc|alex-chen";

        private const int PortfolioNumber = 7;

        private const int UnitTheKeyIsLimitedTo = 42;

        private const int AnotherUnit = 99;

        private const int UnitTheTeamAdminAdministers = 10;

        private const string TeamAdmin = "oidc|robin-lee";

        private const int TeamTheKeyIsLimitedTo = 10;

        private const int AnotherTeam = 11;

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
        public async Task A_key_that_was_created_is_listed_until_it_is_deleted()
        {
            var created = await Create("report key", "for the monthly report", scope: null);

            var listedAfterCreate = ListedFor(Owner);
            var deleted = await Delete(created.Id, Owner);
            var listedAfterDelete = ListedFor(Owner);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(created.Id, Is.GreaterThan(0), "WHAT: the new key has no id. WHY: the list and the delete name a key by it. HOW: return the stored id.");
                Assert.That(created.PlainTextKey, Is.Not.Empty, "WHAT: the new key came back without its secret. WHY: it is shown once, at creation. HOW: return the generated key.");
                Assert.That(listedAfterCreate.Select(key => (key.Id, key.Name, key.Description)), Is.EqualTo(new[] { (created.Id, "report key", "for the monthly report") }), "WHAT: the new key is not the only one listed. WHY: a person sees the keys they own. HOW: list the keys stored for the owner.");
                Assert.That(deleted, Is.True, "WHAT: deleting the person's own key was refused. WHY: an owner may delete a key. HOW: remove a key owned by the caller.");
                Assert.That(listedAfterDelete, Is.Empty, "WHAT: a deleted key is still listed. WHY: it can no longer sign anyone in. HOW: remove the stored key.");
            }
        }

        [Test]
        public async Task A_key_is_listed_to_its_owner_only_and_only_its_owner_deletes_it()
        {
            var created = await Create("report key", string.Empty, scope: null);

            var deletedByAStranger = await Delete(created.Id, "oidc|sam-weber");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ListedFor("oidc|sam-weber"), Is.Empty, "WHAT: a key shows in another person's list. WHY: a person sees only the keys they own. HOW: filter the list by the owner's subject.");
                Assert.That(deletedByAStranger, Is.False, "WHAT: a stranger deleted the key. WHY: any other id answers as if it did not exist. HOW: delete only where the owner's subject matches.");
                Assert.That(ListedFor(Owner), Has.Count.EqualTo(1), "WHAT: the key is gone after a stranger's delete. WHY: the refusal must change nothing. HOW: leave the key stored.");
            }
        }

        [Test]
        public async Task A_key_limited_to_one_role_on_one_unit_lists_that_limit()
        {
            await Create("limited key", string.Empty, [new ApiKeyScopeDto { Role = UserRole.PortfolioAdmin, ScopeType = PermissionScopeType.Portfolio, ScopeId = PortfolioNumber }]);

            var listed = ListedFor(Owner);

            Assert.That(listed, Has.Count.EqualTo(1), "WHAT: the limited key is not listed once. WHY: the list shows each stored key once. HOW: list the key and its rows together.");
            Assert.That(
                listed[0].Scopes.Select(scope => (scope.Role, scope.ScopeType, scope.ScopeId)),
                Is.EqualTo(new[] { (UserRole.UnitAdmin, PermissionScopeType.Portfolio, (int?)PortfolioNumber) }),
                "WHAT: the list does not show the key's limit as it was asked for. WHY: a person checks what a key may do from the list. HOW: read the stored rows back with their role, scope and unit.");
        }

        [TestCase(RbacGuardRequirement.PortfolioRead, UnitTheKeyIsLimitedTo, true, TestName = "A key limited to a viewer of one unit reads that unit")]
        [TestCase(RbacGuardRequirement.PortfolioRead, AnotherUnit, false, TestName = "A key limited to a viewer of one unit does not read another unit")]
        [TestCase(RbacGuardRequirement.PortfolioWrite, UnitTheKeyIsLimitedTo, false, TestName = "A key limited to a viewer of one unit does not write to the unit it reads")]
        public async Task A_key_limited_to_a_viewer_of_one_unit_is_let_through_only_where_its_limit_reaches(RbacGuardRequirement asked, int unit, bool letThrough)
        {
            StoreASystemAdmin(Owner);
            var key = await Create("limited key", string.Empty, [new ApiKeyScopeDto { Role = UserRole.Viewer, ScopeType = PermissionScopeType.Portfolio, ScopeId = UnitTheKeyIsLimitedTo }]);

            var answer = await (await CallerSignedInWith(key.PlainTextKey)).CanSatisfy(asked, unit);

            Assert.That(answer, Is.EqualTo(letThrough), "WHAT: the key's reach differs from its limit. WHY: a limited key holds only the role and unit it was issued for, whatever its owner may do. HOW: cut the owner's access down to the stored rows of the key.");
        }

        [Test]
        public async Task A_key_with_no_limits_is_let_through_wherever_its_owner_is()
        {
            StoreASystemAdmin(Owner);
            var key = await Create("full key", string.Empty, scope: null);

            var caller = await CallerSignedInWith(key.PlainTextKey);
            var onTheUnitWeAsk = await caller.CanSatisfy(RbacGuardRequirement.PortfolioRead, UnitTheKeyIsLimitedTo);
            var onAnotherUnit = await caller.CanSatisfy(RbacGuardRequirement.PortfolioRead, AnotherUnit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(onTheUnitWeAsk, Is.True, "WHAT: a key without limits was refused a unit its owner reads. WHY: with no stored rows it carries all its owner's rights. HOW: cut access down only when the key has rows.");
                Assert.That(onAnotherUnit, Is.True, "WHAT: a key without limits was refused another unit its owner reads. WHY: with no stored rows it carries all its owner's rights. HOW: cut access down only when the key has rows.");
            }
        }

        [Test]
        public async Task A_team_admin_asking_for_a_System_Admin_key_is_refused_and_nothing_is_stored()
        {
            StoreASystemAdmin(Owner);
            StoreATeamAdmin(TeamAdmin);

            var answer = await AsksForAKey(TeamAdmin, new ApiKeyScopeDto { Role = UserRole.SystemAdmin, ScopeType = PermissionScopeType.System });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.EqualTo(StatusCodes.Status403Forbidden), "WHAT: a person who is not System Admin was given a System Admin key. WHY: a key may carry no right its issuer lacks. HOW: refuse an entry the caller cannot satisfy.");
                Assert.That(ListedFor(TeamAdmin), Is.Empty, "WHAT: a refused key is stored. WHY: a refusal changes nothing. HOW: decide before storing.");
            }
        }

        private static readonly ApiKeyScopeDto ViewerOfTheKeysTeam = new() { Role = UserRole.Viewer, ScopeType = PermissionScopeType.Team, ScopeId = TeamTheKeyIsLimitedTo };

        private static readonly ApiKeyScopeDto[] NoEntries = [];

        private static readonly ApiKeyScopeDto[]?[] WaysToNameNoScope = [null, NoEntries];

        private static readonly ApiKeyScopeDto[] BroaderThanTheKey =
        [
            new() { Role = UserRole.Viewer, ScopeType = PermissionScopeType.Team, ScopeId = AnotherTeam },
            new() { Role = UserRole.TeamAdmin, ScopeType = PermissionScopeType.Team, ScopeId = TeamTheKeyIsLimitedTo },
            new() { Role = UserRole.SystemAdmin, ScopeType = PermissionScopeType.System, ScopeId = null },
        ];

        [TestCaseSource(nameof(WaysToNameNoScope))]
        public async Task A_limited_key_asking_for_no_limit_is_refused_and_nothing_is_stored(ApiKeyScopeDto[]? noScope)
        {
            StoreASystemAdmin(Owner);
            var limitedKey = await Create("limited key", string.Empty, [ViewerOfTheKeysTeam]);
            var keysBefore = ListedFor(Owner).Count;

            var answer = await AsksForAKey(await CallerSignedInWith(limitedKey.PlainTextKey), noScope);

            AssertRefusedAsBroader(answer);
            Assert.That(ListedFor(Owner), Has.Count.EqualTo(keysBefore), "WHAT: a refused key is stored. WHY: a refusal changes nothing. HOW: decide before storing.");
        }

        [Test]
        public async Task A_limited_key_asking_for_a_limit_within_its_own_gets_the_key()
        {
            StoreASystemAdmin(Owner);
            var limitedKey = await Create("limited key", string.Empty, [ViewerOfTheKeysTeam]);

            var answer = await AsksForAKey(await CallerSignedInWith(limitedKey.PlainTextKey), [ViewerOfTheKeysTeam]);

            Assert.That(answer.StatusCode, Is.EqualTo(StatusCodes.Status201Created), "WHAT: a limited key was refused a limit it holds. WHY: a key may pass on what it has. HOW: check each asked entry against the key's own rows.");
        }

        [TestCaseSource(nameof(BroaderThanTheKey))]
        public async Task A_limited_key_asking_for_a_broader_limit_is_refused_and_nothing_is_stored(ApiKeyScopeDto broaderScope)
        {
            StoreASystemAdmin(Owner);
            var limitedKey = await Create("limited key", string.Empty, [ViewerOfTheKeysTeam]);
            var keysBefore = ListedFor(Owner).Count;

            var answer = await AsksForAKey(await CallerSignedInWith(limitedKey.PlainTextKey), [broaderScope]);

            AssertRefusedAsBroader(answer);
            Assert.That(ListedFor(Owner), Has.Count.EqualTo(keysBefore), "WHAT: a refused key is stored. WHY: a refusal changes nothing. HOW: decide before storing.");
        }

        [TestCaseSource(nameof(WaysToNameNoScope))]
        public async Task An_unlimited_key_asking_for_no_limit_gets_the_key(ApiKeyScopeDto[]? noScope)
        {
            StoreASystemAdmin(Owner);
            var unlimitedKey = await Create("full key", string.Empty, scope: null);

            var answer = await AsksForAKey(await CallerSignedInWith(unlimitedKey.PlainTextKey), noScope);

            Assert.That(answer.StatusCode, Is.EqualTo(StatusCodes.Status201Created), "WHAT: a key without limits was refused a key without limits. WHY: it carries all its owner's rights. HOW: demand a named scope only of a key with rows.");
        }

        private static void AssertRefusedAsBroader(ObjectResult answer)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden), "WHAT: a limited key was given a key beyond its own limit. WHY: a key may carry no right its issuer lacks. HOW: refuse an entry the caller cannot satisfy.");
                Assert.That(answer.Value, Is.EqualTo("Cannot issue API key with broader scope than your own permissions."), "WHAT: the refusal does not say why. WHY: the caller must learn the limit is the cause. HOW: answer with the broader-scope message.");
            }
        }

        private async Task<int?> AsksForAKey(string person, ApiKeyScopeDto entry)
        {
            var caller = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", person)], "oidc"));
            return (await AsksForAKey(caller, [entry])).StatusCode;
        }

        private async Task<ObjectResult> AsksForAKey(KeyCaller caller, IReadOnlyList<ApiKeyScopeDto>? scope) => await AsksForAKey(caller.Principal, scope);

        private async Task<ObjectResult> AsksForAKey(ClaimsPrincipal caller, IReadOnlyList<ApiKeyScopeDto>? scope)
        {
            using var scopeOfTheStep = harness.NewScope();
            var controller = new ApiKeyController(Keys(scopeOfTheStep), scopeOfTheStep.ServiceProvider.GetRequiredService<IRbacAdministrationService>())
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext { User = caller },
                },
            };

            return (ObjectResult)await controller.CreateApiKey(new CreateApiKeyRequest { Name = "report", Scope = scope });
        }

        private void StoreASystemAdmin(string subject) => Store(subject, UserRole.SystemAdmin, PermissionScopeType.System, null);

        private void StoreATeamAdmin(string subject) => Store(subject, UserRole.TeamAdmin, PermissionScopeType.Team, UnitTheTeamAdminAdministers);

        private void Store(string subject, UserRole role, PermissionScopeType scopeType, int? unit)
        {
            using var scopeOfTheStep = harness.NewScope();
            var context = scopeOfTheStep.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var person = new UserProfile { Subject = subject, SubjectClaimType = "sub", DisplayName = subject };
            context.UserProfiles.Add(person);
            context.SaveChanges();
            context.UserPermissions.Add(new UserPermission { UserProfileId = person.Id, Role = role, ScopeType = scopeType, ScopeId = unit });
            context.SaveChanges();
        }

        /// <summary>The caller the key handler builds for a request carrying the key, asked what the guard of a route asks.</summary>
        private async Task<KeyCaller> CallerSignedInWith(string plainTextKey)
        {
            using var scopeOfTheStep = harness.NewScope();
            var validated = await KeyCheck(scopeOfTheStep).ValidateApiKeyWithOwnerAsync(plainTextKey);
            Assert.That(validated.IsValid, Is.True, "WHAT: the key just created did not validate. WHY: the scenario signs in with it. HOW: check the key's hash and salt.");
            return new KeyCaller(harness, ApiKeyPrincipalFactory.Create(validated, "LighthouseApiKey"));
        }

        private sealed class KeyCaller(ServicePortHarness harness, ClaimsPrincipal principal)
        {
            public ClaimsPrincipal Principal => principal;

            public async Task<bool> CanSatisfy(RbacGuardRequirement requirement, int unit)
            {
                using var scopeOfTheStep = harness.NewScope();
                return await scopeOfTheStep.ServiceProvider.GetRequiredService<IRbacAdministrationService>().CanSatisfyRequirementAsync(principal, requirement, unit);
            }
        }

        private async Task<ApiKeyCreationResult> Create(string name, string description, IReadOnlyList<ApiKeyScopeDto>? scope)
        {
            using var scopeOfTheStep = harness.NewScope();
            return await Keys(scopeOfTheStep).CreateApiKeyAsync(name, description, "Alex Chen", Owner, scope);
        }

        private List<ApiKeyInfo> ListedFor(string owner)
        {
            using var scopeOfTheStep = harness.NewScope();
            return [.. Keys(scopeOfTheStep).GetApiKeysByOwnerSubject(owner)];
        }

        private async Task<bool> Delete(int id, string owner)
        {
            using var scopeOfTheStep = harness.NewScope();
            return await Keys(scopeOfTheStep).DeleteApiKey(id, owner);
        }

        private static IApiKeyManagement Keys(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IApiKeyManagement>();

        private static IApiKeyCheck KeyCheck(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IApiKeyCheck>();
    }
}
